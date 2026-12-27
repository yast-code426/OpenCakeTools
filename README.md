# OpenCakeTools

[![License: MITNC-1.1](https://img.shields.io/badge/License-MITNC--1.1-orange.svg)](https://github.com/the-shop/mitnc)
[![Python](https://img.shields.io/badge/Python-3.10%2B-3776AB.svg)](https://www.python.org/)
[![Deps](https://img.shields.io/badge/dependencies-none-brightgreen.svg)](#运行环境)
[![Minecraft](https://img.shields.io/badge/Minecraft-1.7.10%20%E2%80%93%2026.1-62B47A.svg)](#协议支持)
[![Release](https://img.shields.io/badge/release-latest-success.svg)](../../releases)

CakeTools 的开源分支。面向 Minecraft Java 版的本地代理工具，自带 Web 控制台。

**后端已换成 Python（标准库，零依赖），前端沿用 C# 版原文件** —— 后端直接读取 `src/CakeTools.WebGui.*`，仓库里只有这一份前端，不存在副本漂移；同一套 `/api` 契约、同样的 CSP nonce 机制。

| 打开控制台 | 启动代理后 |
|---|---|
| ![连接页](docs/python-backend-connect.png) | ![运行中](docs/python-backend.png) |

## 功能

- **本地端口转发**：监听 `127.0.0.1:25565`，把客户端连接接到目标服务器；建立连接前解析握手包，日志里直接看到协议号、目标主机和 next_state。
- **三种模式开关保留**：`full-detach`（直连）/ `native-launch`（白端）/ `package-forwarding`（包转发）。后两种需要注入官方客户端，Python 后端不做注入，会按直连处理并在日志里提示。
- **Web 控制台**：仅监听回环地址，一次性启动密钥换 Cookie，所有写操作校验 `X-Cake-CSRF`，CSP/`X-Frame-Options`/`no-referrer` 与原版一致。
- **状态契约不变**：`GET /api/state` 返回与 C# `WebState` 完全相同的字段集，前端零改动。
- **服务器配置**：`servers.json` 维护目标列表，支持多服务器切换。
- **零依赖**：Python 标准库 `http.server` + `asyncio`，`pip install` 都不需要。

## 运行环境

| 项目 | 要求 |
|---|---|
| Python | 3.10+（只用标准库） |
| 系统 | Windows / macOS / Linux 均可 |
| 端口 | 本机回环端口，默认自动分配 |

## 快速开始

Windows：双击 `start.bat`（会自己找 Python，报错会停住不闪退）。

命令行：

```bash
./start.sh                            # Linux / macOS，等价于下面第一条
python backend/app.py                 # 随机端口，自动打开浏览器
python backend/app.py --port 8787     # 固定端口
python backend/app.py --target mc.example.com:25565   # 临时指定目标服，不用改配置文件
```

打开后：选服务器 → 选角色（默认已选「本地转发」）→ **启动本地代理** → 在 Minecraft 里连 `127.0.0.1:25565`（端口被占时界面会显示实际端口）。

自检（不用开游戏，跑完逐项打勾）：

```bash
python tools/selfcheck.py
```

控制台会打印 `http://127.0.0.1:<端口>/#key=…`，`#key` 是本次启动的一次性密钥，用来换取会话 Cookie（等价于原版的 `launchKey`）。

## 配置服务器

`backend/servers.json`：

```json
{
  "servers": [
    { "key": "my", "name": "我的服务器", "host": "mc.example.com", "port": 25565,
      "summary": "1.21.11 生存", "versions": ["1.21.11"] }
  ]
}
```

## 已实现 / 未移植

| 能力 | 状态 |
|---|---|
| 前端渲染、CSP nonce、会话引导、CSRF（`X-Cake-CSRF`） | ✅ |
| `GET /api/state` 全字段快照（与 C# `WebState` 一一对应） | ✅ |
| 本地端口转发（握手解析 + 透明字节转发） | ✅ |
| 服务器选择、工作模式、资源包策略、网络日志、启动/停止、退出 | ✅ |
| 界面上的「启动本地代理」（`mode=standalone` + 内置角色/会话） | ✅ 可直接点 |
| 平台账号登录（网易 x19 / g79）、服务器目录刷新、角色创建 | ❌ 501（界面用内置本地角色，不影响启动） |
| 包转发（DLL 注入）、原生依赖 | ❌ 501（界面上的「白端」「包转发」会按直连处理并给出提示） |
| 基岩版（RakNet）转发、Edition 切换、自更新 | ❌ 501 |

501 返回 `{"error": "原因"}`，前端会显示在状态栏，不会白屏。未移植项的原因与取舍见 [backend/README.md](backend/README.md)。

## 目录结构

```
backend/                               Python 后端（默认）
  app.py                               HTTP 服务 + /api 路由 + 静态资源解析
  proxy.py                             本地端口转发（asyncio）
  state.py                             状态机与 WebState 快照
  servers.example.json                 服务器配置示例
src/                                   反编译还原的完整 C# 工程（参考实现）
  CakeTools/                           主程序（Web 控制台、代理、鉴权、代理转发）
    WebGuiHost.cs                      Kestrel + /api/* 路由
    MinecraftProxy.cs                  Java 版协议代理
    TcpRelayProxy.cs / MinecraftResourcePackRelay.cs
    PlatformAuth.cs / ChannelAuth.cs / G79Auth.cs / AuthSign.cs
    BedrockProxy/ RakNet/ BedrockProtocol/
  CakeTools.Native.proxy1201.dll       包转发组件 1.20.1
  CakeTools.Native.proxy1218.dll       包转发组件 1.21.8
  CakeTools.Native.proxy12111.dll      包转发组件 1.21.11
  CakeTools.Native.hwid.dll            硬件标识组件
  CakeTools.Forwarding.injector.exe    注入器
  CakeTools.Agent.relay.jar            Java 侧 relay agent
  CakeTools.WebGui.*                   前端（React + MUI），Python 后端直接读取这几个文件
  CakeTools.Registries.*.bin           1.21.4 注册表快照
app/
  managed/CakeTools.dll                从发布包中提取的主程序集
  manifest.json                        bundle 清单
```

## 协议支持

`PROTOCOL-COMPATIBILITY.md` 与代码中的白名单一致：

```
5, 47, 107, 109, 110, 210, 315, 316,
335, 338, 340, 393, 401, 404, 477, 480, 490, 498,
573, 575, 578, 735, 736, 751, 753, 754, 755, 756,
757, 758, 759, 760, 761, 762, 763, 764, 765, 766,
767, 768, 769, 770, 771, 772, 773, 774, 775
```

覆盖 1.7.10 至 26.1 系列；未核对的协议（含 4、108、485、776、777 与未知快照）在参考实现里直接拒绝。

Python 后端的转发是透明隧道，不做版本裁决——协议号只用于日志与诊断，能不能进服由目标服务器决定。

## 说明

- Python 后端不保存任何账号凭据，也不联网上报；`servers.json` 只存目标地址。
- 原版的远程授权校验与心跳已移除；原生组件仍保留在 `src/` 供参考，Python 后端不加载它们。
- 本项目基于 CakeTools 整理发布，**已获得原作者许可**；原始实现版权归原作者所有。
- 与 Mojang、Microsoft、网易均无关联。使用第三方登录方式连接服务器可能违反对应平台的用户协议，风险自负。

## 许可证

**MITNC-1.1（MIT + No Capture License）**，源可用许可，非 OSI 开源许可。全文见 [LICENSE](./LICENSE)，官方仓库：[the-shop/mitnc](https://github.com/the-shop/mitnc)。

除被排除方外，任何人可自由使用、修改、分发与商用，需保留版权声明、完整许可证文本与权利管理信息。
