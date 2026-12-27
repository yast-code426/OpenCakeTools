# Python 后端

前端**沿用 C# 版原文件**：不复制、不重打包，运行时直接读仓库 `src/` 下从 `CakeTools.exe` 还原出来的那三个文件（`CakeTools.WebGui.index.html`、`CakeTools.WebGui.assets.index-BZ11rRRq.js`、`CakeTools.WebGui.assets.favicon-BkcZ7l9T.svg`）。仓库里只有这一份前端，改不动也漂移不了。后端则用 Python 标准库重写了 HTTP 服务、会话校验与端口转发。

```
backend/
├── app.py                 HTTP 服务 + /api 路由（标准库 http.server）
├── proxy.py               本地端口转发代理（asyncio，VarInt 握手解析）
├── state.py               状态机与 WebState 快照（字段与 C# 版一致）
├── servers.json           目标服务器配置（示例：servers.example.json）
└── README.md
```

## 为什么旧版界面点不动

C# 版的「启动」按钮只在 `mode == "standalone"` 时渲染，并且要求角色列表非空、`phase` 落在它认识的枚举里（`idle` / `listening` / `stopped` / `error` …）。之前的 Python 后端照抄了字段名却填了 `mode: "ready"`、`phase: "就绪"`、`roles: []`，前端于是把整块面板当成「由启动器接管」，灰掉且不画启动按钮——看起来就是完全不能用。

现在的做法是不改前端、只把状态填成前端认可的值：

| 字段 | 值 | 作用 |
|---|---|---|
| `mode` | `standalone` | 让前端走「本地代理」分支，放出启动按钮与服务器卡片 |
| `phase` | `idle` / `listening` / `stopped` | 状态文案与圆点颜色才对得上 |
| `roles` | `[{key: "local", name: "本地转发（无需账号）"}]` | 角色非空，启动按钮才可用 |
| `launchers` / `armed` | 内置一个本地会话 | 界面不再卡在「代理由启动器会话管理」 |
| `proxyMode` | `full-detach` / `native-launch` / `package-forwarding` | 前端的模式切换只有这三个值 |

## 运行

```bash
# 无第三方依赖，Python 3.10+
python backend/app.py                     # 随机端口，自动打开浏览器
python backend/app.py --port 8787          # 固定端口
python backend/app.py --config servers.json --no-browser
python backend/app.py --frontend-dir ./src    # 指定 C# 版前端所在目录
python backend/app.py --target 1.2.3.4:25565  # 临时指定目标服（优先于 servers.json）
```

Windows 下直接双击仓库根的 `start.bat`：找不到 Python 会说清楚怎么装，启动失败会停住让你看错误。

前端目录默认取仓库根的 `src/`，也可用环境变量 `CAKE_FRONTEND_DIR` 覆盖。启动时若找不到 `CakeTools.WebGui.index.html` 会直接报错退出，不会静默返回空白页。

### 静态资源如何映射

前端是 ILSpy 导出的扁平命名，请求路径按下面顺序翻译，两条都在前端目录内，`..` 逃逸一律 404：

| 请求 | 命中文件 |
|---|---|
| `GET /` 或 `/index.html` | `CakeTools.WebGui.index.html` |
| `GET /assets/index-BZ11rRRq.js` | `CakeTools.WebGui.assets.index-BZ11rRRq.js` |
| `GET /assets/favicon-BkcZ7l9T.svg` | `CakeTools.WebGui.assets.favicon-BkcZ7l9T.svg` |

`index.html` 里的 `__CAKE_CSP_NONCE__` 占位符按请求替换成随机 nonce，并只下发一条带该 nonce 的 CSP（不重复下发默认策略，否则两个策略取交集会把内联样式挡掉）。

启动后控制台会打印形如 `http://127.0.0.1:8787/#key=…` 的地址，`#key` 是本次启动的一次性密钥，用于换取会话 Cookie —— 与原版 `launchKey` 的机制一致。

## 服务器配置

```json
{
  "servers": [
    { "key": "my", "name": "我的服务器", "host": "mc.example.com", "port": 25565,
      "summary": "1.21.11 生存", "versions": ["1.21.11"] }
  ]
}
```

`key` 会作为选择项提交给 `/api/servers/select`，`host`/`port` 是代理的真实目标。

## 已实现 vs 未移植

| 能力 | 状态 |
|---|---|
| 静态前端 + CSP nonce | ✅ 与 C# 版一致 |
| 会话引导、Cookie、CSRF（`X-Cake-CSRF`） | ✅ 逐字节对齐 |
| `GET /api/state` 全字段快照 | ✅ 字段与 `WebState` 一一对应 |
| 本地端口转发（透明字节转发 + 握手解析） | ✅ 见下 |
| 服务器选择、工作模式、资源包策略、网络日志开关 | ✅ |
| 启动 / 停止代理、退出工具 | ✅ |
| 平台账号登录（网易 x19/g79）、服务器目录、角色 | ❌ 返回 501 |
| 包转发（DLL 注入）、原生依赖下载、启动器桥接 | ❌ 返回 501 |
| 基岩版（RakNet）转发、Edition 切换 | ❌ 返回 501 |
| 自更新 | ❌ 已移除 |

501 的响应体是 `{"error": "原因"}`，前端会把它显示在状态栏，不会白屏。

## 转发实现

`proxy.py` 监听 `127.0.0.1:25565`（占用时自动挑空闲端口），每个客户端连接先窥探一次握手包：

```
[VarInt 长度][packet id=0x00][protocol VarInt][host String][port u16][next_state VarInt]
```

解析结果只用于日志与诊断（协议号、目标主机、next_state），**原始字节原样转发**，所以压缩、加密、login/configuration/play 状态切换都不需要理解——它是纯隧道。随后两条协程双向 `read → write`，直到任一端关闭。

实测（本地假服务器）：

```
[info] 本地代理监听 127.0.0.1:25565 → 127.0.0.1:25566
[info] 握手：协议 774，目标 localhost:25565，状态 2
[info] ('127.0.0.1', 46392) 已接入。
```

上界：单进程 asyncio，32 连接并发上限（由 `start_server(backlog=32)` 与连接表控制），单连接不做超时裁剪以外的限速。

## 与 C# 版的取舍

- **没有移植**账号鉴权与注入，因为那部分依赖网易官方 SDK 语义、Windows DPAPI、JNI 注入官方客户端；在 Python 里重做既不可靠，也会把仓库重新拖回“代登录 + 反作弊对抗”的定位。
- **保留**了全部 UI 交互路径，取消的功能用 501 明确报错，而不是静默失败。
- 原 C# 源码仍留在 `src/`，作为协议实现与字段语义的参考。

## 自检

```bash
python tools/selfcheck.py
```

它会自己起一个假 MC 服务器、起后端、走完 `bootstrap → state → proxy/start → 握手/登录/压缩包 → stop` 全链路，逐项打勾。修完 bug 后先跑这个，比开游戏快。

## 访问地址

浏览器用 `127.0.0.1`、`localhost`、`[::1]` 访问都行，Host/Origin 校验按这三种本机写法放行；其它 Host 一律 403（防 DNS rebinding）。

## 已知问题

- `http.server` 是每连接一线程，压测下不如 Kestrel；控制台面向本机单用户，够用。
- 浏览器首次访问若没带 `#key=`，会走 `GET /api/session` 并因为没 Cookie 得到 401 —— 与原版行为一致，重新从控制台打印的地址进入即可。
