"""Minecraft Java 版本地端口转发代理。

与原版一样监听 127.0.0.1 的本地端口，把客户端连接接到目标服务器；
区别是这一版只做**字节级透明转发**（不代登录、不改写登录包），
足以覆盖「本机端口 → 远程服」的联机与排障场景。

实现用 asyncio 的 stream，一条任务读客户端→服务器，另一条反向，
连接建立前先窥探一次握手包，用来在控制台显示目标版本与主机名。
"""
from __future__ import annotations

import asyncio
import socket
from dataclasses import dataclass, field


# ---------------------------------------------------------------- VarInt
async def read_varint(reader: asyncio.StreamReader, limit: int = 5) -> int:
    num = 0
    for i in range(limit):
        raw = await reader.readexactly(1)
        byte = raw[0]
        num |= (byte & 0x7F) << (7 * i)
        if not byte & 0x80:
            return num
    raise ValueError("VarInt 过长")


def encode_varint(value: int) -> bytes:
    out = bytearray()
    while True:
        byte = value & 0x7F
        value >>= 7
        if value:
            out.append(byte | 0x80)
        else:
            out.append(byte)
            return bytes(out)


@dataclass
class Handshake:
    protocol: int
    host: str
    port: int
    next_state: int


def parse_handshake(payload: bytes) -> Handshake:
    """payload 不含长度前缀，首个字段应为 packet id = 0。"""
    pos = 0

    def varint() -> int:
        nonlocal pos
        num = 0
        shift = 0
        while True:
            if pos >= len(payload):
                raise ValueError("截断")
            byte = payload[pos]
            pos += 1
            num |= (byte & 0x7F) << shift
            if not byte & 0x80:
                return num
            shift += 7
            if shift > 35:
                raise ValueError("VarInt 过长")

    packet_id = varint()
    if packet_id != 0:
        raise ValueError("不是握手包")
    protocol = varint()
    host_len = varint()
    if host_len < 0 or pos + host_len + 2 > len(payload):
        raise ValueError("主机名长度异常")
    host = payload[pos : pos + host_len].decode("utf-8", "replace")
    pos += host_len
    port = int.from_bytes(payload[pos : pos + 2], "big")
    pos += 2
    next_state = varint()
    return Handshake(protocol, host, port, next_state)


@dataclass
class ConnStats:
    connections: int = 0
    bytes_up: int = 0
    bytes_down: int = 0
    last_protocol: int | None = None
    last_host: str | None = None
    open: set = field(default_factory=set)


class RelayProxy:
    """本地监听 → 目标服务器 的透明转发。"""

    def __init__(self, target_host: str, target_port: int, listen_port: int = 25565, on_event=None):
        self.target_host = target_host
        self.target_port = target_port
        self.listen_port = listen_port
        self.on_event = on_event or (lambda level, msg: None)
        self.server: asyncio.AbstractServer | None = None
        self.stats = ConnStats()
        self._tasks: set[asyncio.Task] = set()
        self.address = ""

    @property
    def running(self) -> bool:
        return self.server is not None

    async def start(self) -> str:
        for port in (self.listen_port, 0):
            try:
                self.server = await asyncio.start_server(self._handle, "127.0.0.1", port, backlog=32)
                break
            except OSError:
                self.server = None
        if self.server is None:
            raise OSError("本地端口不可用")
        sock = self.server.sockets[0]
        self.address = f"127.0.0.1:{sock.getsockname()[1]}"
        self.on_event("info", f"本地代理监听 {self.address} → {self.target_host}:{self.target_port}")
        return self.address

    async def stop(self) -> None:
        if self.server is not None:
            self.server.close()
            await self.server.wait_closed()
            self.server = None
        for task in list(self._tasks):
            task.cancel()
        if self._tasks:
            await asyncio.gather(*self._tasks, return_exceptions=True)
        self._tasks.clear()
        self.on_event("info", "本地代理已停止。")

    # -------------------------------------------------------------- 连接
    async def _handle(self, client_reader: asyncio.StreamReader, client_writer: asyncio.StreamWriter) -> None:
        task = asyncio.current_task()
        if task:
            self._tasks.add(task)
        peer = client_writer.get_extra_info("peername")
        self.stats.connections += 1
        try:
            prefix = await self._peek_handshake(client_reader)
            up_reader, up_writer = await asyncio.wait_for(
                asyncio.open_connection(self.target_host, self.target_port), timeout=10
            )
            if prefix:
                up_writer.write(prefix)
                await up_writer.drain()
                self.stats.bytes_up += len(prefix)
            self.on_event("info", f"{peer} 已接入。")
            await asyncio.gather(
                self._pipe(client_reader, up_writer, up=True),
                self._pipe(up_reader, client_writer, up=False),
            )
        except asyncio.TimeoutError:
            self.on_event("error", f"{peer} 连接目标服务器超时。")
        except (ConnectionError, OSError) as exc:
            self.on_event("error", f"{peer} 连接中断：{exc}")
        except Exception as exc:  # noqa: BLE001 —— 单连接异常不应带崩监听
            self.on_event("error", f"{peer} 处理失败：{exc}")
        finally:
            for writer in (client_writer,):
                try:
                    writer.close()
                except Exception:  # noqa: BLE001
                    pass
            self.stats.open.discard(peer)
            if task:
                self._tasks.discard(task)

    async def _peek_handshake(self, reader: asyncio.StreamReader) -> bytes:
        """读一个完整握手包并返回原始字节（含长度前缀），失败则返回已读部分。"""
        try:
            raw_len = await asyncio.wait_for(_read_varint_bytes(reader), timeout=5)
            length = _decode_varint(raw_len)
            if length <= 0 or length > 4096:
                return raw_len
            payload = await asyncio.wait_for(reader.readexactly(length), timeout=5)
            try:
                hs = parse_handshake(payload)
                self.stats.last_protocol = hs.protocol
                self.stats.last_host = hs.host
                self.on_event(
                    "info",
                    f"握手：协议 {hs.protocol}，目标 {hs.host}:{hs.port}，状态 {hs.next_state}",
                )
            except ValueError:
                pass
            return raw_len + payload
        except (asyncio.IncompleteReadError, asyncio.TimeoutError, ValueError):
            return b""

    async def _pipe(self, reader: asyncio.StreamReader, writer: asyncio.StreamWriter, up: bool) -> None:
        try:
            while True:
                chunk = await reader.read(65536)
                if not chunk:
                    break
                writer.write(chunk)
                await writer.drain()
                if up:
                    self.stats.bytes_up += len(chunk)
                else:
                    self.stats.bytes_down += len(chunk)
        except (ConnectionError, asyncio.CancelledError):
            pass
        finally:
            try:
                writer.close()
            except Exception:  # noqa: BLE001
                pass


async def _read_varint_bytes(reader: asyncio.StreamReader) -> bytes:
    out = bytearray()
    for _ in range(5):
        raw = await reader.readexactly(1)
        out += raw
        if not raw[0] & 0x80:
            return bytes(out)
    raise ValueError("VarInt 过长")


def _decode_varint(data: bytes) -> int:
    num = 0
    for i, byte in enumerate(data):
        num |= (byte & 0x7F) << (7 * i)
    return num


def port_free(port: int, host: str = "127.0.0.1") -> bool:
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as sock:
        sock.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        try:
            sock.bind((host, port))
            return True
        except OSError:
            return False
