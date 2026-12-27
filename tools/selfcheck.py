"""一条命令自检：起一个假服务器 + 起后端 + 走完整 HTTP/协议链路。

    python tools/selfcheck.py

它会验证前端依赖的状态字段、代理监听、以及真实 MC 握手/登录/压缩包能否
完整穿过转发层。全部通过打印 ALL OK 并退出码 0，否则打印失败项退出码 1。
"""
from __future__ import annotations

import http.cookiejar
import json
import os
import re
import socket
import struct
import subprocess
import sys
import threading
import time
import urllib.request
import zlib

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PY = sys.executable
SERVER_PORT = 25570


# ----------------------------------------------------------------- 协议工具
def vi(n: int) -> bytes:
    out = bytearray()
    while True:
        b = n & 0x7F
        n >>= 7
        out.append(b | 0x80 if n else b)
        if not n:
            return bytes(out)


def read_vi(buf: bytes, pos: int = 0):
    num = 0
    for i in range(5):
        byte = buf[pos + i]
        num |= (byte & 0x7F) << (7 * i)
        if not byte & 0x80:
            return num, pos + i + 1
    raise ValueError("varint")


def s(text: str) -> bytes:
    raw = text.encode()
    return vi(len(raw)) + raw


def frame(data: bytes, threshold: int = 0) -> bytes:
    """threshold=0 时不加压缩包的内层长度前缀，否则服务器会把它当坏包。"""
    if threshold:
        payload = vi(len(data)) + zlib.compress(data)
        return vi(len(payload)) + payload
    return vi(len(data)) + data


def read_packet(conn, threshold: int = 0) -> bytes:
    head = conn.recv(1)
    out = head
    while head[-1] & 0x80:
        head = conn.recv(1)
        out += head
    length, _ = read_vi(out)
    body = b""
    while len(body) < length:
        chunk = conn.recv(length - len(body))
        if not chunk:
            raise ConnectionError("连接被关闭")
        body += chunk
    if threshold:
        inner, pos = read_vi(body)
        return body[pos:] if inner == 0 else zlib.decompress(body[pos:])
    return body


# ----------------------------------------------------------------- 假服务器
def fake_server(stop: threading.Event) -> None:
    srv = socket.socket()
    srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    srv.bind(("127.0.0.1", SERVER_PORT))
    srv.listen(4)
    srv.settimeout(0.5)
    while not stop.is_set():
        try:
            conn, _ = srv.accept()
        except socket.timeout:
            continue
        threading.Thread(target=_serve, args=(conn,), daemon=True).start()
    srv.close()


def _serve(conn: socket.socket) -> None:
    try:
        hs = read_packet(conn)
        _, pos = read_vi(hs)
        protocol, pos = read_vi(hs, pos)
        hlen, pos = read_vi(hs, pos)
        pos += hlen + 2
        nxt, _ = read_vi(hs, pos)
        assert protocol == 774, protocol

        if nxt == 1:
            read_packet(conn)
            payload = json.dumps(
                {"version": {"name": "1.21.11", "protocol": 774}, "players": {"max": 20, "online": 0}}
            )
            conn.sendall(frame(vi(0) + s(payload)))
            conn.sendall(frame(read_packet(conn)))  # pong 原样回
            return

        login = read_packet(conn)
        nlen, p = read_vi(login, 1)
        name = login[p:p + nlen].decode()
        conn.sendall(frame(vi(0x03) + vi(64)))  # 开压缩
        uuid = bytes.fromhex("00000000000000000000000000000001")
        conn.sendall(frame(vi(0x02) + uuid + s(name) + vi(0) + b"\x01", threshold=64))
        read_packet(conn, threshold=64)  # login acknowledged
        conn.sendall(frame(vi(0x05) + s("x" * 100) + b"\xab" * 4096, threshold=64))
        time.sleep(0.3)
    except (IndexError, ConnectionError, OSError):
        pass  # 启动前的端口探测会连一下就断，属于正常噪声
    except Exception as exc:  # noqa: BLE001
        print("  [fake-server]", type(exc).__name__, exc)
    finally:
        try:
            conn.close()
        except Exception:  # noqa: BLE001
            pass


# ----------------------------------------------------------------- HTTP 客户端
class Api:
    def __init__(self, base: str) -> None:
        self.base = base
        self.jar = http.cookiejar.CookieJar()
        self.opener = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(self.jar))
        self.csrf = ""

    def post(self, path: str, payload: dict) -> dict:
        req = urllib.request.Request(self.base + path, data=json.dumps(payload).encode(), method="POST")
        req.add_header("Content-Type", "application/json")
        req.add_header("Origin", self.base)
        if self.csrf:
            req.add_header("X-Cake-CSRF", self.csrf)
        with self.opener.open(req, timeout=15) as resp:
            return json.loads(resp.read())

    def get(self, path: str) -> dict:
        with self.opener.open(self.base + path, timeout=15) as resp:
            return json.loads(resp.read())


def free_port() -> int:
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        return sock.getsockname()[1]


def main() -> int:
    stop = threading.Event()
    threading.Thread(target=fake_server, args=(stop,), daemon=True).start()
    time.sleep(0.3)

    port = free_port()
    base = f"http://127.0.0.1:{port}"
    env = dict(os.environ, PYTHONUNBUFFERED="1")
    proc = subprocess.Popen(
        [PY, os.path.join(ROOT, "backend", "app.py"), "--no-browser", "--port", str(port),
         "--target", f"127.0.0.1:{SERVER_PORT}"],
        stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, env=env,
    )

    failures = []

    def check(name: str, ok: bool, detail: str = "") -> None:
        print(("  ✓ " if ok else "  ✗ ") + name + ("" if ok else f"  {detail}"))
        if not ok:
            failures.append(name)

    try:
        key = ""
        deadline = time.time() + 15
        while time.time() < deadline and not key:
            line = proc.stdout.readline()
            match = re.search(r"key=([A-Za-z0-9_-]+)", line or "")
            if match:
                key = match.group(1)
        if not key:
            print("启动失败：没有拿到 launch key")
            return 1

        api = Api(base)
        api.csrf = api.post("/api/session/bootstrap", {"key": key})["csrf"]

        st = api.get("/api/state")
        check("mode = standalone（前端才会画启动按钮）", st["mode"] == "standalone", st["mode"])
        check("roles 非空", bool(st["roles"]), str(st["roles"]))
        check("已默认选中服务器与角色", bool(st.get("selectedServer")) and bool(st.get("selectedRoleKey")))
        check("phase = idle", st["phase"] == "idle", st["phase"])
        check("proxyMode 合法", st["proxyMode"] in ("full-detach", "native-launch", "package-forwarding"))

        st = api.post("/api/proxy/start", {})
        check("代理已监听 25565", st["running"] and st["localAddress"] == "127.0.0.1:25565", str(st.get("localAddress")))

        conn = socket.create_connection(("127.0.0.1", 25565), timeout=10)
        conn.sendall(frame(vi(0) + vi(774) + s("selfcheck.local") + struct.pack(">H", 25565) + vi(1)))
        conn.sendall(frame(vi(0)))
        status = read_packet(conn)
        data = json.loads(status[status.index(b"{"):].decode())
        check("状态查询穿透代理", data["version"]["protocol"] == 774)
        conn.close()

        conn = socket.create_connection(("127.0.0.1", 25565), timeout=10)
        conn.sendall(frame(vi(0) + vi(774) + s("selfcheck.local") + struct.pack(">H", 25565) + vi(2)))
        conn.sendall(frame(vi(0) + s("Steve") + bytes(16)))
        threshold = read_vi(read_packet(conn), 1)[0]
        check("服务器开启压缩被透传", threshold == 64, str(threshold))
        login = read_packet(conn, threshold=threshold)
        check("登录成功包透传", login[0] == 0x02)
        conn.sendall(frame(vi(0x03), threshold=threshold))
        big = read_packet(conn, threshold=threshold)
        check("4KB 大包完整", big[0] == 0x05 and big.endswith(b"\xab" * 4096), str(len(big)))
        conn.close()

        st = api.post("/api/proxy/stop", {})
        check("代理可停止", not st["running"])
    finally:
        proc.terminate()
        stop.set()
        try:
            proc.wait(timeout=5)
        except subprocess.TimeoutExpired:
            proc.kill()

    if failures:
        print(f"\n{len(failures)} 项失败：{', '.join(failures)}")
        return 1
    print("\nALL OK")
    return 0


if __name__ == "__main__":
    sys.exit(main())
