# OpenCakeTools

[![License: MITNC-1.1](https://img.shields.io/badge/License-MITNC--1.1-orange.svg)](https://github.com/the-shop/mitnc)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4.svg)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/platform-Windows%20x64-0078D4.svg)](#运行环境)
[![Minecraft](https://img.shields.io/badge/Minecraft-1.7.10%20%E2%80%93%2026.1-62B47A.svg)](#协议支持)
[![Release](https://img.shields.io/badge/release-latest-success.svg)](../../releases)

CakeTools 的开源分支。面向 Minecraft Java 版的本地代理与包转发工具，自带 Web 控制台，全部组件内置、离线可用。

## 功能

- **两种工作模式**：本地代理（自有账号直连目标服）与包转发（保留你自己的客户端，把连接改道到本地端口）。
- **多版本协议**：登录层覆盖 1.7.10 → 26.1 的协议号白名单（`5, 47, 107 … 775`），非白名单协议明确拒绝而不是猜字段。
- **Web 控制台**：Kestrel 仅监听 `127.0.0.1`，随机端口，浏览器里完成账号、服务器、角色、代理的所有操作。
- **平台账号**：支持网易中国版 Java 版（`x19`）与基岩版（`g79`）账号登录、服务器目录与角色管理，另含 4399 渠道 OAuth。
- **基岩版转发**：内置 RakNet 与基岩协议实现，支持 Java ↔ 基岩方块与注册表对齐。
- **资源包策略**：默认透明转发；可关闭，关闭时按协议 772 / 774 的 packet id 精确拦截，不伪造加载成功。
- **诊断**：内置网络日志（脱敏后写入程序目录 `res.txt`）、连接诊断与逐阶段耗时。

## 运行环境

| 项目 | 要求 |
|---|---|
| 系统 | Windows 10 / 11 x64 |
| 运行时 | .NET 8（自包含发布包无需单独安装） |
| 端口 | 本机回环端口，自动分配 |

## 快速开始

1. 从 [Releases](../../releases) 下载最新自包含包并解压。
2. 运行 `CakeTools.exe`，浏览器会自动打开控制台；没有自动打开时，看控制台窗口输出的 `http://127.0.0.1:<端口>`。
3. 登录平台账号 → 选择服务器 → 选角色 → 启动代理 → 用本地端口进服。

## 从源码构建

```bash
git clone https://github.com/yast-code426/OpenCakeTools.git
cd OpenCakeTools
dotnet publish src/CakeTools.csproj -c Release -r win-x64 --self-contained true
```

产物在 `src/bin/Release/net8.0/win-x64/publish/`。工程为 `Microsoft.NET.Sdk.Web`、`net8.0`、`x64`、`LangVersion 12`，依赖只有 BCL。

## 目录结构

```
src/                                   反编译还原的完整 C# 工程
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
  CakeTools.WebGui.*                   内嵌前端（React + MUI）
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

覆盖 1.7.10 至 26.1 系列；未核对的协议（含 4、108、485、776、777 与未知快照）直接拒绝，不猜登录字段。

## 说明

- 远程组件与授权校验已移除，所有原生组件随包内置，断网可用。
- 账号凭据使用 Windows DPAPI 加密保存在本机，不上传。
- 本项目基于 CakeTools 整理发布，**已获得原作者许可**；原始实现版权归原作者所有。
- 与 Mojang、Microsoft、网易均无关联。使用第三方登录方式连接服务器可能违反对应平台的用户协议，风险自负。

## 许可证

**MITNC-1.1（MIT + No Capture License）**，源可用许可，非 OSI 开源许可。全文见 [LICENSE](./LICENSE)，官方仓库：[the-shop/mitnc](https://github.com/the-shop/mitnc)。

除被排除方外，任何人可自由使用、修改、分发与商用，需保留版权声明、完整许可证文本与权利管理信息。
