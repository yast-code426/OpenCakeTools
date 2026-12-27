"""OpenCakeTools Python 后端 —— 应用状态。

与 C# 版 WebState 字段一一对应（camelCase），前端无需任何改动即可消费。
"""
from __future__ import annotations

import json
import os
import threading
import time
from collections import deque
from dataclasses import dataclass, field
from datetime import datetime, timezone
from typing import Any


def now_iso() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="milliseconds")


@dataclass
class Server:
    key: str
    name: str
    host: str
    port: int
    summary: str = ""
    online_count: str = "—"
    versions: list[str] = field(default_factory=list)
    image_url: str | None = None


class AppState:
    """进程内状态机：事件流、服务器选择、代理生命周期。"""

    def __init__(self, servers: list[Server], version: str = "1.0.0"):
        self.lock = threading.RLock()
        self.servers = servers
        self.version = version
        self.events: deque[dict[str, Any]] = deque(maxlen=200)
        self.diagnostics: deque[dict[str, Any]] = deque(maxlen=100)
        self._seq = 0
        self.selected_key: str | None = servers[0].key if servers else None
        self.selected_role: str | None = None
        self.proxy = None  # proxy.RelayProxy
        self.proxy_instances: list[dict[str, Any]] = []
        self.allow_resource_packs = True
        self.proxy_mode = "full-detach"
        self.network_logging = False
        self.shutting_down = False
        self.phase = "就绪"
        self.message = "本地转发已就绪。"
        self._log("info", "OpenCakeTools Python 后端已启动。")

    # ---------- 事件 ----------
    def _next_seq(self) -> int:
        self._seq += 1
        return self._seq

    def _log(self, level: str, message: str) -> None:
        with self.lock:
            self.events.append(
                {
                    "sequence": self._next_seq(),
                    "time": now_iso(),
                    "level": level,
                    "message": message,
                }
            )

    def log(self, level: str, message: str) -> None:
        self._log(level, message)

    def _diag(self, code: str, stage: str, message: str, category: str, protocol: int | None = None) -> None:
        with self.lock:
            self.diagnostics.append(
                {
                    "sequence": self._next_seq(),
                    "time": now_iso(),
                    "code": code,
                    "stage": stage,
                    "message": message,
                    "category": category,
                    "protocol": protocol,
                }
            )

    def diagnose(self, code: str, stage: str, message: str, category: str = "network", protocol: int | None = None) -> None:
        self._diag(code, stage, message, category, protocol)

    # ---------- 选择 ----------
    def find_server(self, key: str | None) -> Server | None:
        if key is None:
            return None
        for s in self.servers:
            if s.key == key:
                return s
        return None

    def select_server(self, key: str) -> None:
        server = self.find_server(key)
        if server is None:
            raise ValueError("服务器不存在。")
        with self.lock:
            self.selected_key = key
            self._log("info", f"已选择服务器：{server.name}")

    def select_role(self, key: str) -> None:
        with self.lock:
            self.selected_role = key or None
            self._log("info", f"已选择角色：{key}")

    # ---------- 代理 ----------
    def set_proxy_mode(self, mode: str) -> None:
        if mode not in ("full-detach", "packet-forwarding"):
            raise ValueError("不支持的工作模式。")
        with self.lock:
            self.proxy_mode = mode
            self._log("info", f"工作模式切换为 {mode}。")

    def set_resource_packs(self, allow: bool) -> None:
        with self.lock:
            if self.proxy and self.proxy.running:
                raise ValueError("代理运行中不能修改资源包策略，请先停止。")
            self.allow_resource_packs = bool(allow)
            self._log("info", f"服务器资源包策略：{'允许' if allow else '拦截'}。")

    def set_network_logging(self, enabled: bool) -> None:
        with self.lock:
            self.network_logging = bool(enabled)
            self._log("info", f"网络日志：{'开启' if enabled else '关闭'}。")

    def install_proxy(self, proxy) -> None:
        self.proxy = proxy

    def mark_running(self, address: str, server: Server) -> None:
        with self.lock:
            self.phase = "运行中"
            self.message = f"代理已监听 {address} → {server.host}:{server.port}"
            self.proxy_instances = [
                {
                    "key": "local",
                    "mode": self.proxy_mode,
                    "server": server.name,
                    "role": self.selected_role,
                    "host": "127.0.0.1",
                    "port": int(address.rsplit(":", 1)[-1]),
                    "internalPort": None,
                    "processId": None,
                    "started": now_iso(),
                    "status": "running",
                }
            ]
            self._log("info", self.message)

    def mark_stopped(self) -> None:
        with self.lock:
            self.phase = "就绪"
            self.message = "代理已停止。"
            self.proxy_instances = []
            self._log("info", self.message)

    # ---------- 快照 ----------
    def snapshot(self) -> dict[str, Any]:
        with self.lock:
            server = self.find_server(self.selected_key)
            entries = sorted(self.events, key=lambda e: e["sequence"])
            return {
                "mode": "ready",
                "busy": None,
                "authenticated": True,
                "accountLabel": "本地转发（未接平台账号）",
                "hasSavedLogin": False,
                "savedEmail": None,
                "servers": [
                    {
                        "key": s.key,
                        "name": s.name,
                        "summary": s.summary,
                        "onlineCount": s.online_count,
                        "imageUrl": s.image_url,
                    }
                    for s in self.servers
                ],
                "selectedServer": None
                if server is None
                else {
                    "key": server.key,
                    "name": server.name,
                    "summary": server.summary,
                    "versions": server.versions or [str(server.port)],
                },
                "roles": [],
                "selectedRoleKey": self.selected_role,
                "running": bool(self.proxy and self.proxy.running),
                "localAddress": self.proxy.address if self.proxy and self.proxy.running else None,
                "phase": self.phase,
                "message": self.message,
                "events": entries[-50:],
                "launchers": [],
                "armed": False,
                "shuttingDown": self.shutting_down,
                "accounts": [
                    {
                        "key": "local",
                        "name": "本地转发",
                        "provider": "local",
                        "identifier": "127.0.0.1",
                        "hasSavedLogin": False,
                    }
                ],
                "activeAccountKey": "local",
                "challenge": None,
                "diagnostics": list(self.diagnostics)[-20:],
                "allowServerResourcePacks": self.allow_resource_packs,
                "proxyMode": self.proxy_mode,
                "forwardingVersion": "",
                "forwardingPresetKey": "",
                "forwardingPresets": [],
                "forwardingWindowTitle": "",
                "forwardingConfigMessage": None,
                "serverNotice": None,
                "proxyInstances": list(self.proxy_instances),
                "nativeMods": [],
                "nativeDependenciesReady": False,
                "nativeDependenciesPath": None,
                "nativeDependenciesSource": None,
                "nativeDependenciesDetail": None,
                "nativeDependenciesClientVersion": None,
                "nativeDependenciesJavaPath": None,
                "heartbeatStatus": "off",
                "heartbeatDetail": None,
                "lastHeartbeatUnix": None,
                "heartbeatForced": False,
                "updateAvailable": False,
                "updateMandatory": False,
                "updateVersion": None,
                "updateNotes": None,
                "announcement": None,
                "networkLogging": self.network_logging,
                "currentVersion": self.version,
                "editionMode": "java",
            }


def load_servers(path: str | None) -> list[Server]:
    """从 servers.json 读取目标服务器；缺失时给一份示例。"""
    if not path or not os.path.exists(path):
        return [
            Server(
                key="local-demo",
                name="本地示例",
                host="127.0.0.1",
                port=25566,
                summary="请在 servers.json 中填写真实目标服务器。",
                versions=["1.21.11"],
            )
        ]
    with open(path, encoding="utf-8") as fh:
        raw = json.load(fh)
    out: list[Server] = []
    for item in raw.get("servers", []):
        out.append(
            Server(
                key=str(item["key"]),
                name=str(item.get("name", item["key"])),
                host=str(item["host"]),
                port=int(item.get("port", 25565)),
                summary=str(item.get("summary", "")),
                online_count=str(item.get("onlineCount", "—")),
                versions=[str(v) for v in item.get("versions", [])],
                image_url=item.get("imageUrl"),
            )
        )
    return out
