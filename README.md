# MMONetcode — Unity 多人在线 ARPG 个人项目

基于 **Unity + Netcode for GameObjects + HybridCLR** 的多人在线 ARPG 个人项目，包含客户端与服务端：程序集分层、网络同步、AOI 视野管理、战斗与状态机、任务/背包/对话系统、Addressables + HybridCLR 热更新与 MongoDB 持久化。

> 本项目为个人项目：在课程项目基础上、基于 JKFrame 开源框架重构与补全。项目来源、开发时间线与可运行范围见下方「项目来源与开发说明」。

---

## 项目来源与开发说明

- 项目最初为课程项目，使用 JKFrame 开源框架；不是从零原创全部底层框架。
- 2024.02–2025.01：课程项目阶段的本地 Git 提交记录（最早提交 2024-02-15）。
- 2025.06–2025.11：在课程项目基础上进行个人重构与补全，主要包括程序集分层、网络消息层、服务端 AOI、战斗与状态机、MongoDB 持久化、热更新等。
- 2026.09：整理并上传本公开仓库；公开仓库只有一个初始化提交，不包含此前逐日 commit 历史。
- 公开仓库不包含第三方美术素材与商业插件，不能一键运行；本地完整工程可运行。演示视频暂未公开。

## 技术栈

| 方向 | 技术 |
|---|---|
| 引擎 | Unity **2022.3.14f1 (LTS)** |
| 网络同步 | Unity **Netcode for GameObjects**（C/S 架构、NetworkVariable、RPC、自定义消息、断线重连） |
| 热更新 | **HybridCLR**（代码热更）+ **Addressable**（资源热更）+ AssetBundle |
| 服务端持久化 | **MongoDB**（玩家数据存取） |
| 架构 | 程序集分离（AOT / HotUpdate / Common / Server / ProjectEditor）、状态机、单例、事件中心、对象池、配置驱动 |
| UI | UGUI + 事件中心 + 对象池列表复用 |
| 其他 | Odin Inspector、DOTween、LitJson |

## 工程结构

```
Assets/
├── Scripts/
│   ├── AOT/            # 不可热更的底层：入口、热更流程、Loading 界面、设置
│   ├── Common/         # 客户端与服务端共享：网络协议、实体基类、配置、事件
│   ├── HotUpdate/      # 业务逻辑（走热更）：玩家/怪物/NPC/子弹/地图/UI/对话/登录
│   ├── Server/         # 服务端逻辑：连接管理、MongoDB 数据持久化
│   ├── DllBytes/       # 热更 DLL 的字节资源（构建产物）
│   └── Test/           # 测试代码
├── Prefab/             # 网络实体、UI 预制体
├── Config/             # 角色/物品/任务等配置表
├── Scenes/             # 4 个场景：登录 / 客户端启动 / 服务端启动 / 游戏主场景
├── Settings/           # 渲染管线与项目设置
└── JKFrame/            # 基础框架（事件系统、资源管理、日志等）
```

**程序集划分**：`Aot` / `Common` / `HotUpdate` / `Server` / `ProjectEditor` —— 业务逻辑集中在 `HotUpdate`，改逻辑只需重新编译该程序集，热更体积小，同时避免 AOT 与热更代码互相引用导致的裁剪问题。


## 核心功能

- **网络同步**：基于 Netcode for GameObjects 的 C/S 架构，`NetworkVariable` 同步状态、自定义消息协议、断线重连
- **AOI 视野管理**：九宫格分块 + 动态可见性控制，只向玩家同步其视野内的实体，显著降低同步与广播开销
- **战斗系统**：近战 / 远程攻击、伤害计算、击退表现，完整战斗流程
- **游戏世界模块**：玩家、怪物、物品、任务、聊天、NPC
- **系统功能**：背包、任务、对话、地图切换、登录注册
- **热更新**：Addressable 资源分组 + HybridCLR 代码热更，支持资源分包与增量下载
- **数据持久化**：服务端 MongoDB 存储玩家数据，客户端本地存档

## 如何运行

> ⚠️ **本仓库为代码仓库，不包含美术素材与第三方付费资源**（原因见文末"关于素材"）。

1. 安装 **Unity 2022.3.14f1**（含 HybridCLR 与 Addressable 包）
2. 克隆仓库并用 Unity Hub 打开
3. 美术资源缺失会导致场景内模型/贴图显示为粉色或丢失，**不影响代码阅读与逻辑理解**
4. 运行时：
   - 先运行 `ServerStartScene` 启动服务端
   - 再运行 `LoginScene` 启动客户端并登录
5. 本地 MongoDB 需自行安装，连接串位于 `Assets/Scripts/Server/` 下的 `DatabaseManager.cs`

## 关于素材（重要）

本仓库**刻意排除了**以下内容，仓库体积因此控制在几十 MB：

| 排除内容 | 原因 |
|---|---|
| `Assets/EnvRes/`、`Assets/Res/`（约 5.3 GB） | 来自 Unity Asset Store 的第三方素材包，**授权不允许公开再分发** |
| `Assets/Plugins/` 中的商业插件 | Odin Inspector 等为付费插件，仅保留引用不重新分发 |
| `Library/`、`HybridCLRData/`、`Builds/`、`Client/`、`ServerData/` | Unity 生成目录与打包产物，可由工程重新生成 |

因此，**公开仓库用于展示代码与架构，不能一键运行；本地完整工程可运行，演示视频暂未公开**。

如需完整工程，请通过邮件联系我。

## 联系方式

- 邮箱：2745344341@qq.com
- 求职方向：Unity 客户端开发工程师（2027 届）
