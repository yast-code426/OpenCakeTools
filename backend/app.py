#!/usr/bin/env python3
"""OpenCakeTools —— Python 后端（前端与 C# 版完全一致，未做任何改动）。

启动：
    python backend/app.py                # 首次运行会生成启动密钥并打印带 #key= 的地址
    python backend/app.py --port 8787    # 固定端口
    python backend/app.py --config servers.json

设计要点：
  * 只用标准库，无第三方依赖；
  * 与 Kestrel 版一致的 Host/Origin 校验、会话 Cookie、CSRF 头（X-Cake-CSRF）；
  * /api/* 路径与 C# 版逐条对齐，前端不需要改一个字；
  * 依赖网易平台鉴权、原生注入、基岩转发的接口返回 501 并附原因。
"""
from __future__ import annotations

import argparse
import asyncio
import base64
import json
import os
import secrets
import shutil
import socket
import sys
import threading
import webbrowser
from http import HTTPStatus
from http.cookies import SimpleCookie
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import unquote, urlparse

# 中文 Windows 的默认代码页可能是 437/936，直接 print 中文会 UnicodeEncodeError 闪退
for _stream in (sys.stdout, sys.stderr):
    try:
        _stream.reconfigure(encoding="utf-8", errors="replace")
    except Exception:  # noqa: BLE001 —— 老版本 Python 或非标准流忽略
        pass

if sys.version_info < (3, 9):
    sys.exit(
        "需要 Python 3.9 或更高版本，当前是 %d.%d。请到 https://www.python.org/downloads/ 安装后重试。"
        % sys.version_info[:2]
    )

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import proxy as proxy_mod  # noqa: E402
import state as state_mod  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))

# 前端沿用 C# 版：直接读 src/ 里从 CakeTools.exe 还原出来的原始资源文件，
# 不再在 backend/ 下另存一份拷贝。布局是 ILSpy 导出的扁平命名
# （CakeTools.WebGui.index.html、CakeTools.WebGui.assets.<name>）。
FRONTEND_MARKER = "CakeTools.WebGui.index.html"
FRONTEND_DIR = os.environ.get("CAKE_FRONTEND_DIR") or os.path.join(os.path.dirname(HERE), "src")

MIME = {
    ".html": "text/html; charset=utf-8",
    ".js": "text/javascript; charset=utf-8",
    ".css": "text/css; charset=utf-8",
    ".svg": "image/svg+xml",
    ".png": "image/png",
    ".ico": "image/x-icon",
    ".json": "application/json; charset=utf-8",
    ".map": "application/json; charset=utf-8",
}


def resolve_asset(rel: str) -> str | None:
    """把请求路径映射到 C# 版前端资源文件，找不到返回 None。

    依次尝试 ILSpy 扁平命名（CakeTools.WebGui.assets.x.js）与常规目录布局
    （assets/x.js），两者都在 FRONTEND_DIR 内，路径逃逸一律拒绝。
    """
    root = os.path.abspath(FRONTEND_DIR)
    if not os.path.isfile(os.path.join(root, FRONTEND_MARKER)):
        return None
    flat = "CakeTools.WebGui." + rel.replace("/", ".")
    for candidate in (flat, rel):
        target = os.path.normpath(os.path.join(root, candidate))
        if not target.startswith(root + os.sep):
            continue
        if os.path.isfile(target):
            return target
    return None

NOT_PORTED = {
    "/api/login": "平台账号登录依赖网易 x19/g79 鉴权链，Python 后端未移植。",
    "/api/auth/begin": "平台账号登录依赖网易鉴权链，Python 后端未移植。",
    "/api/auth/continue": "平台账号登录依赖网易鉴权链，Python 后端未移植。",
    "/api/auth/refresh": "平台账号登录依赖网易鉴权链，Python 后端未移植。",
    "/api/accounts/login": "账号库依赖 DPAPI 与平台登录，Python 后端未移植。",
    "/api/accounts/rename": "账号库未移植。",
    "/api/accounts/delete": "账号库未移植。",
    "/api/accounts/forget": "账号库未移植。",
    "/api/roles/create": "角色创建依赖平台接口，Python 后端未移植。",
    "/api/roles/refresh": "角色列表依赖平台接口，Python 后端未移植。",
    "/api/servers/refresh": "服务器目录依赖平台接口，请直接编辑 servers.json。",
    "/api/forwarding/refresh": "包转发探针依赖原生组件，未移植。",
    "/api/native/dependencies/cloud": "原生依赖下载未移植。",
    "/api/native/dependencies/choose-directory": "原生依赖目录选择未移植。",
    "/api/native/dependencies/reset-directory": "原生依赖目录未移植。",
    "/api/native/mods/add": "模组注入未移植。",
    "/api/native/mods/remove": "模组注入未移植。",
    "/api/process/kill": "进程管理未移植。",
    "/api/update/install": "自更新服务已移除，请重新下载发布包。",
    "/api/pe/servers": "基岩版（RakNet）转发未移植。",
    "/api/pe/servers/detail": "基岩版转发未移植。",
    "/api/pe/roles": "基岩版转发未移植。",
    "/api/pe/roles/create": "基岩版转发未移植。",
    "/api/pe/launch": "基岩版转发未移植。",
    "/api/pe/proxies": "基岩版转发未移植。",
    "/api/pe/proxies/stop": "基岩版转发未移植。",
    "/api/pe/proxies/stop-all": "基岩版转发未移植。",
    "/api/pe/captures": "基岩版抓包未移植。",
    "/api/edition/mode": "版本切换（Java/基岩）未移植。",
}

SIMPLE_ACK = {
    "/api/logout",
    "/api/auth/cancel",
    "/api/saved-login/delete",
    "/api/operation/cancel",
    "/api/instances/stop",
}


class Backend:
    """把 HTTP 层与 asyncio 代理粘在一起。"""

    def __init__(self, servers, version: str, launch_key: str, port: int):
        self.state = state_mod.AppState(servers, version=version)
        self.launch_key = launch_key
        self.csrf = base64.urlsafe_b64encode(secrets.token_bytes(24)).decode()
        self.session_cookie = base64.urlsafe_b64encode(secrets.token_bytes(24)).decode()
        self.port = port
        self.loop = asyncio.new_event_loop()
        self.thread = threading.Thread(target=self._run_loop, daemon=True)
        self.thread.start()
        self.server: ThreadingHTTPServer | None = None

    def _run_loop(self) -> None:
        asyncio.set_event_loop(self.loop)
        self.loop.run_forever()

    # ------------------------------------------------------------------
    def start_proxy(self) -> None:
        if self.state.running:
            self.state.log("info", "代理已在运行，忽略重复启动。")
            return
        server = self.state.find_server(self.state.selected_key)
        if server is None:
            raise ValueError("请先选择服务器。")
        if self.state.proxy_mode != "full-detach":
            self.state.log(
                "warn",
                f"当前是「{self.state.proxy_mode}」模式，需要注入官方客户端才能用；"
                "Python 后端只做端口转发，会按直连处理。",
            )

        async def boot() -> str:
            # 先探一次目标端口，避免「监听成功但怎么连都进不去」的困惑
            try:
                await asyncio.wait_for(
                    asyncio.to_thread(socket.create_connection, (server.host, server.port), 3.0), timeout=5
                )
            except (OSError, asyncio.TimeoutError) as exc:
                self.state.log("warn", f"目标服务器 {server.host}:{server.port} 暂时连不上（{exc}），仍会监听本地端口。")

            relay = proxy_mod.RelayProxy(
                server.host,
                server.port,
                listen_port=25565,
                on_event=lambda level, msg: (self.state.log(level, msg), print(f"[{level}] {msg}")),
            )
            self.state.install_proxy(relay)
            return await relay.start()

        address = asyncio.run_coroutine_threadsafe(boot(), self.loop).result(timeout=15)
        self.state.mark_running(address, server)

    def stop_proxy(self) -> None:
        relay = self.state.proxy
        if relay is None or not relay.running:
            self.state.mark_stopped()
            return
        asyncio.run_coroutine_threadsafe(relay.stop(), self.loop).result(timeout=15)
        self.state.mark_stopped()

    def shutdown(self) -> None:
        self.state.shutting_down = True
        try:
            self.stop_proxy()
        except Exception:  # noqa: BLE001
            pass
        self.loop.call_soon_threadsafe(self.loop.stop)


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"
    server_version = "OpenCakeTools/py"

    backend: Backend  # 由工厂注入

    # ---------------------------------------------------------- 基础工具
    def log_message(self, fmt: str, *args) -> None:  # 静音默认日志
        return

    @property
    def address(self) -> str:
        return f"127.0.0.1:{self.backend.port}"

    def _local_hosts(self) -> set[str]:
        """浏览器可能用 127.0.0.1 / localhost / [::1] 三种写法访问，都算本机。"""
        port = self.backend.port
        return {f"127.0.0.1:{port}", f"localhost:{port}", f"[::1]:{port}"}

    def _local_origins(self) -> set[str]:
        return {f"http://{host}" for host in self._local_hosts()}

    def _send(self, status: int, body: bytes, ctype: str, extra: dict[str, str] | None = None) -> None:
        self.send_response(status)
        self.send_header("Content-Type", ctype)
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("X-Frame-Options", "DENY")
        self.send_header("Referrer-Policy", "no-referrer")
        self.send_header("Permissions-Policy", "camera=(), microphone=(), geolocation=()")
        extra = extra or {}
        if "Content-Security-Policy" not in extra:
            self.send_header(
                "Content-Security-Policy",
                "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self' data:; "
                "font-src 'self'; connect-src 'self'; base-uri 'none'; form-action 'none'; "
                "frame-ancestors 'none'; object-src 'none'",
            )
        for key, value in extra.items():
            self.send_header(key, value)
        self.end_headers()
        if self.command != "HEAD":
            self.wfile.write(body)

    def _json(self, status: int, payload, extra: dict[str, str] | None = None) -> None:
        self._send(
            status,
            json.dumps(payload, ensure_ascii=False).encode(),
            "application/json; charset=utf-8",
            extra,
        )

    def _error(self, status: int, message: str) -> None:
        self._json(status, {"error": message})

    def _body(self) -> dict:
        length = int(self.headers.get("Content-Length") or 0)
        if length <= 0:
            return {}
        raw = self.rfile.read(length)
        if not raw:
            return {}
        try:
            data = json.loads(raw)
        except json.JSONDecodeError:
            raise ValueError("请求包含无效内容或不允许修改的字段。")
        if not isinstance(data, dict):
            raise ValueError("请求内容无效。")
        return data

    def _cookie_ok(self) -> bool:
        raw = self.headers.get("Cookie")
        if not raw:
            return False
        jar = SimpleCookie()
        try:
            jar.load(raw)
        except Exception:  # noqa: BLE001
            return False
        morsel = jar.get("cake_session")
        return bool(morsel) and secrets.compare_digest(morsel.value, self.backend.session_cookie)

    def _csrf_ok(self) -> bool:
        token = self.headers.get("X-Cake-CSRF") or ""
        return secrets.compare_digest(token, self.backend.csrf)

    # ---------------------------------------------------------- 入口
    def do_HEAD(self) -> None:  # noqa: N802
        self.do_GET()

    def do_GET(self) -> None:  # noqa: N802
        self._dispatch("GET")

    def do_POST(self) -> None:  # noqa: N802
        self._dispatch("POST")

    def do_PUT(self) -> None:  # noqa: N802
        self._dispatch("PUT")

    def do_DELETE(self) -> None:  # noqa: N802
        self._dispatch("DELETE")

    def _dispatch(self, method: str) -> None:
        host = (self.headers.get("Host") or "").strip().lower()
        if host not in self._local_hosts():
            self._error(403, "不允许的访问地址。")
            return
        origin = (self.headers.get("Origin") or "").rstrip("/")
        site = self.headers.get("Sec-Fetch-Site") or ""
        if (origin and origin not in self._local_origins()) or (site and site not in ("same-origin", "none")):
            self._error(403, "不允许的请求来源。")
            return

        path = urlparse(self.path).path
        if not path.startswith("/api/"):
            if method not in ("GET", "HEAD"):
                self._error(405, "不支持的请求方式。")
                return
            self._serve_asset("/index.html" if path == "/" else path)
            return

        try:
            self._api(method, path)
        except ValueError as exc:
            self._error(400, str(exc))
        except Exception as exc:  # noqa: BLE001
            self._error(500, f"内部错误：{exc}")

    # ---------------------------------------------------------- 静态资源
    def _serve_asset(self, path: str) -> None:
        rel = unquote(path).lstrip("/") or "index.html"
        target = resolve_asset(rel)
        if not target:
            self._send(404, b"not found", "text/plain; charset=utf-8")
            return
        ext = os.path.splitext(target)[1].lower()
        ctype = MIME.get(ext, "application/octet-stream")
        with open(target, "rb") as fh:
            body = fh.read()
        extra = {}
        if target.endswith("index.html"):
            nonce = base64.b64encode(secrets.token_bytes(18)).decode()
            body = body.replace(b"__CAKE_CSP_NONCE__", nonce.encode())
            extra["Content-Security-Policy"] = (
                "default-src 'none'; script-src 'self'; style-src 'self' 'nonce-" + nonce + "'; "
                "img-src 'self' data:; font-src 'self'; connect-src 'self'; base-uri 'none'; "
                "form-action 'none'; frame-ancestors 'none'; object-src 'none'"
            )
        self._send(200, body, ctype, extra)

    # ---------------------------------------------------------- API
    def _api(self, method: str, path: str) -> None:
        state = self.backend.state

        if path == "/api/session/bootstrap" and method == "POST":
            if (self.headers.get("Origin") or "").rstrip("/") not in self._local_origins():
                self._error(403, "请从工具打开的页面进入。")
                return
            payload = self._body()
            key = str(payload.get("key") or "")
            if not secrets.compare_digest(key, self.backend.launch_key):
                self._error(401, "打开链接已失效，请重新启动工具。")
                return
            cookie = (
                f"cake_session={self.backend.session_cookie}; Path=/api; HttpOnly; SameSite=Strict"
            )
            self._json(200, {"csrf": self.backend.csrf}, {"Set-Cookie": cookie})
            return

        if not self._cookie_ok():
            self._error(401, "页面授权已失效，请重新启动工具。")
            return

        if path == "/api/session" and method == "GET":
            self._json(200, {"csrf": self.backend.csrf})
            return

        if path == "/api/state" and method == "GET":
            self._json(200, state.snapshot())
            return

        if method == "GET" and path.startswith("/api/servers/") and path.endswith("/image"):
            self._error(404, "本地服务器没有封面图。")
            return

        if method != "POST":
            self._error(405, "不支持的请求方式。")
            return

        if not self._csrf_ok():
            self._error(403, "缺少或错误的 CSRF 令牌。")
            return

        if path in NOT_PORTED:
            self._error(501, NOT_PORTED[path])
            return

        if path in SIMPLE_ACK:
            self._json(200, state.snapshot())
            return

        if path == "/api/servers/select":
            state.select_server(str(self._body().get("key") or ""))
        elif path == "/api/roles/select":
            state.select_role(str(self._body().get("key") or ""))
        elif path == "/api/proxy/mode":
            state.set_proxy_mode(str(self._body().get("mode") or ""))
        elif path == "/api/proxy/options":
            state.set_resource_packs(bool(self._body().get("allowServerResourcePacks", True)))
        elif path == "/api/diagnostics/network-logging":
            state.set_network_logging(bool(self._body().get("enabled", False)))
        elif path == "/api/launchers/prepare":
            state.prepare_launcher(str(self._body().get("key") or "local"))
        elif path == "/api/launchers/refresh":
            pass
        elif path == "/api/launchers/disarm":
            state.disarm_launcher()
        elif path == "/api/proxy/start":
            self.backend.start_proxy()
        elif path == "/api/proxy/stop":
            self.backend.stop_proxy()
        elif path == "/api/app/exit":
            state.shutting_down = True
            self._json(200, state.snapshot())
            threading.Timer(0.5, self.backend.shutdown).start()
            return
        else:
            self._error(404, "未找到此操作。")
            return

        self._json(200, state.snapshot())


def free_port() -> int:
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as sock:
        sock.bind(("127.0.0.1", 0))
        return sock.getsockname()[1]


def main() -> None:
    global FRONTEND_DIR
    parser = argparse.ArgumentParser(description="OpenCakeTools Python 后端")
    parser.add_argument("--port", type=int, default=0, help="监听端口，默认随机")
    parser.add_argument("--config", default=os.path.join(HERE, "servers.json"), help="服务器配置文件")
    parser.add_argument("--no-browser", action="store_true", help="不自动打开浏览器")
    parser.add_argument("--frontend-dir", default=FRONTEND_DIR, help="前端资源目录，默认 ../src（C# 版原文件）")
    parser.add_argument("--target", help="临时指定目标服务器，形如 host:port 或 http://host:port，优先于配置文件")
    parser.add_argument("--version", default="1.0.0")
    args = parser.parse_args()

    FRONTEND_DIR = args.frontend_dir
    if not os.path.isfile(os.path.join(FRONTEND_DIR, FRONTEND_MARKER)):
        raise SystemExit(
            f"找不到 C# 版前端：{os.path.join(FRONTEND_DIR, FRONTEND_MARKER)}\n"
            "请从仓库根目录运行，或用 --frontend-dir 指向包含 CakeTools.WebGui.* 的目录。"
        )

    if not os.path.exists(args.config):
        example = os.path.join(HERE, "servers.example.json")
        if os.path.exists(example):
            shutil.copyfile(example, args.config)
            print(f"[提示] 没有配置文件，已从示例生成：{args.config}")
            print("       请把里面的 host/port 改成你的服务器地址（或用 --target 直接指定）。")

    servers = state_mod.load_servers(args.config)
    if args.target:
        servers = state_mod.servers_from_target(args.target)

    if not args.target:
        for item in servers:
            if item.host in ("127.0.0.1", "localhost"):
                print(f"[注意] 目标写的是本机 {item.host}:{item.port}，示例配置没改就进不了服：")
                print(f"       编辑 {args.config}，或启动时加 --target 你的服务器地址:端口")

    port = args.port or free_port()
    launch_key = secrets.token_urlsafe(18)
    backend = Backend(servers, args.version, launch_key, port)

    handler = type("BoundHandler", (Handler,), {"backend": backend})
    try:
        httpd = ThreadingHTTPServer(("127.0.0.1", port), handler)
    except OSError as exc:
        raise SystemExit(
            f"端口 {port} 无法监听（{exc}）。换一个端口：python backend/app.py --port 8888"
        )
    httpd.daemon_threads = True
    backend.server = httpd

    url = f"http://127.0.0.1:{port}/#key={launch_key}"
    print("OpenCakeTools (Python) 已启动")
    print(f"  控制台：{url}")
    print(f"  服务器：{len(servers)} 个（{args.config}）")
    print(f"  前端：{os.path.relpath(FRONTEND_DIR, HERE)}（C# 版原文件，未做改动）")
    print(f"  也可以打开：http://localhost:{port}/#key={launch_key}")
    print("  Ctrl+C 退出")
    if not args.no_browser:
        threading.Timer(0.6, lambda: webbrowser.open(url)).start()

    try:
        httpd.serve_forever()
    except KeyboardInterrupt:
        print("\n正在退出…")
    finally:
        backend.shutdown()
        httpd.server_close()


if __name__ == "__main__":
    main()
