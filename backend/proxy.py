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
        """读开头一小段，尽力解析握手包；读到的字节一个都不能丢，全部原样转给目标服务器。

        以前按长度前缀精确 ``readexactly``，遇到旧版 0xFE 探测包或分片很慢的客户端会
        把已读字节吞掉；现在改成「边读边攒、能解析就停」，失败也只是少一条日志。
        """
        buf = b""
        loop = asyncio.get_running_loop()
        deadline = loop.time() + 3.0
        while len(buf) < 4096:
            if buf[:1] == b"\xfe":  # 旧版（≤1.6）服务器列表探测，单字节就够
                break
            if _handshake_complete(buf):
                break
            remaining = deadline - loop.time()
            if remaining <= 0:
                break
            try:
                chunk = await asyncio.wait_for(reader.read(4096), timeout=remaining)
            except (asyncio.TimeoutError, ConnectionError):
                break
            if not chunk:
                break
            buf += chunk

        if buf[:1] == b"\xfe":
            self.on_event("info", "旧版服务器列表探测（0xFE）。")
            return buf

        hs = _try_parse_handshake(buf)
        if hs is not None:
            self.stats.last_protocol = hs.protocol
            self.stats.last_host = hs.host
            self.on_event(
                "info",
                f"握手：协议 {hs.protocol}，目标 {hs.host}:{hs.port}，状态 {hs.next_state}",
            )
        return buf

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


def _split_varint(buf: bytes) -> tuple[int, int] | None:
    """从 buf 开头解一个 VarInt，返回 (值, 占用字节数)；数据不足返回 None。"""
    num = 0
    for i, byte in enumerate(buf[:5]):
        num |= (byte & 0x7F) << (7 * i)
        if not byte & 0x80:
            return num, i + 1
    return None


def _handshake_complete(buf: bytes) -> bool:
    head = _split_varint(buf)
    if head is None:
        return False
    length, used = head
    if length <= 0 or length > 4096:
        return True  # 明显不是握手包，别再等
    return len(buf) >= used + length


def _try_parse_handshake(buf: bytes) -> "Handshake | None":
    head = _split_varint(buf)
    if head is None:
        return None
    length, used = head
    if length <= 0 or len(buf) < used + length:
        return None
    try:
        return parse_handshake(buf[used : used + length])
    except ValueError:
        return None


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
