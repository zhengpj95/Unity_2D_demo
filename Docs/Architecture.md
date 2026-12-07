# Unity_2D_demo 架构说明

> 本文记录仓库**当前可验证的实现**与明确的演进约束，作为 ChatGPT / Codex 理解项目时的项目级事实源。
>
> 若本文与代码冲突，以当前分支代码和 `ProjectSettings/ProjectVersion.txt` 为准；架构发生变化时，应在同一次变更中同步更新本文。

## 1. 项目定位

- 引擎：Unity `2022.3.62f2c1`
- 语言：C#
- 项目性质：用于持续学习、验证和沉淀 Unity 2D 游戏能力及通用游戏框架的工程。
- 当前仓库同时包含框架代码与多个玩法/示例模块，因此不要假设所有 `Assets/Scripts/Modules` 下的代码都使用同一成熟度或同一套架构。

## 2. 架构事实源优先级

AI 或开发者判断“项目现在是什么样”时，按以下顺序取证：

1. 当前分支中的实际代码与 Unity 配置。
2. 本文 `Docs/Architecture.md`。
3. `Assets/Scripts/Framework/**/README.md` 等局部框架文档。
4. `.codex/skills/**` 中的任务型操作规范。
5. `AGENTS.md` 中的开发约束与工程规则。
6. issue、聊天记录、TODO 和口头计划。

计划中的类、目录或架构不能仅因为出现在文档或聊天中，就当作已经存在；修改前必须搜索仓库确认。

## 3. 当前顶层代码组织

当前核心代码主要分为两类：

```text
Assets/Scripts/
├── Define/                    # Event、ModuleName、ViewType、协议等共享定义
├── Framework/                 # 通用框架与基础设施
│   ├── Animation/             # SpriteRenderer / UI Image 序列帧播放
│   ├── Core/                  # 纯 C# 与 MonoBehaviour 单例基类
│   ├── Launcher/              # 游戏启动与全局生命周期编排
│   ├── Manager/               # Audio、EventBus、Timer
│   ├── MVC/                   # Module / Proxy / Command / Presenter / UIManager
│   ├── Network/               # WebSocket、Packet、Proto、消息分发
│   ├── Player/                # Character 与学习型 FSM
│   ├── Pool/                  # 普通 GameObject 池与 UI 池
│   ├── Resource/              # 统一资源加载抽象与 Resources/Addressables 后端
│   └── UI/                    # 通用 UI 组件与虚拟列表
├── Modules/                   # 具体玩法或业务模块
│   ├── Misc/                  # 通用杂项业务/提示类功能
│   ├── Guide/                 # 通用引导流程与展示
│   ├── FrogAdventure/         # 青蛙冒险相关玩法
│   ├── Melee/                 # 轻量近战原型
│   ├── Rpg/                   # RPG 学习原型，当前未接入 Module/MVC
│   └── VampireSurvivorsLike/# 当前主要演进的类幸存者玩法
└── TestCode/                  # 测试、学习和验证代码
```

ScriptableObject 配置统一放在 `Assets/Configs/`，按业务域分子目录，`Assets/Scripts/` 下只保存 C# 代码：

```text
Assets/Configs/
├── Guide/                     # 引导流程与光标动画配置
├── Rpg/Loot/                  # RPG 掉落物配置
└── Survivor/
    ├── WeaponConfig/          # 武器 SO
    ├── BuffConfig/            # Buff SO
    ├── WaveConfig/            # Wave 时间轴与刷怪组合
    ├── EnemyAnimConfig/       # 敌人序列帧配置
    ├── EnemyTypeConfig/       # 敌人类型数值、碰撞体与显示配置
    └── DropItemAnimConfig/    # 掉落物序列帧配置
```

移动配置资源时必须让 `.asset` 与同名 `.meta` 一起移动，保证 GUID 不变，场景和 Prefab 中的序列化引用才不会断。`AddressableAssetsData/`、`ThirdParty/TextMesh Pro/` 等第三方或系统生成资源不属于业务配置，不纳入该约定。

`Assets/Editor/` 还包含虚拟列表等组件的自定义 Inspector 与创建菜单。目录是职责提示，不等于强制依赖边界；FrogAdventure、RPG、Melee 和 TestCode 保留较多学习/原型式 MonoBehaviour，不应仅因位于 `Modules` 就假设它们已经使用统一 Module/MVC。

## 4. 启动与全局生命周期

当前全局启动入口为：

```text
Assets/Scripts/Framework/Launcher/GameMgr.cs
```

`GameMgr` 当前职责：

```text
Awake
  ├─ 建立单例
  ├─ DontDestroyOnLoad
  ├─ InitializeManagers（按依赖顺序创建）
  │    ├─ AssetLoader
  │    ├─ PoolManager
  │    ├─ TimerManager
  │    ├─ NetworkMgr
  │    └─ ModuleManager
  └─ InitializeModules
       ├─ PushModules<MiscModule>()
       ├─ PushModules<LoginModule>()
       ├─ PushModules<GuideModule>()
       ├─ PushModules<SurvivorModule>()
       └─ ModuleManager.InitializeAll()

Start
  └─ NetworkMgr.Connect(...)

Update
  ├─ TimerManager.OnUpdate()
  ├─ PoolManager.OnUpdate()
  └─ ModuleManager.Update()

OnDestroy
  ├─ ModuleManager.ReleaseAll()
  ├─ UIManager.Release()
  ├─ PoolManager.ClearAll()
  ├─ 非退出流程：NetworkMgr.Dispose()
  └─ AssetLoader.ReleaseAll()

OnApplicationQuit
  └─ await NetworkMgr.Close()
       └─ NetworkMgr.Dispose()
```

`GameMgr.InitializeManagers` 先创建 `AssetLoader` 再创建 `PoolManager`，并在初始化模块前创建 `NetworkMgr`，因为 `MiscModule.OnInit` 会订阅网络连接失败事件。`UIManager` 的层级配置由 `UILauncher.Awake` 根据场景引用初始化；UI 对象池也在同一生命周期阶段绑定 Canvas，允许 `PoolManager` 已由 `GameMgr` 预先创建。

停止 Editor Play Mode 或退出 Player 时，`GameMgr.OnApplicationQuit` 会先等待 WebSocket Close 握手，再释放 Socket 回调和本地引用；此时 `OnDestroy` 不会提前调用 `Dispose`。普通对象销毁仍使用同步 `Dispose` 作为本地资源清理。进程被强制终止、编辑器崩溃或操作系统直接杀进程时无法保证关闭握手完成。

因此，新增“全局常驻系统”前应先判断它属于：

- `GameMgr` 的生命周期编排；
- 某个独立 Manager/Service；
- 某个业务 Module；
- 或仅属于单一场景/玩法。

不要把具体业务逻辑继续堆入 `GameMgr`。

当前 Survivor 的场景入口由常驻的 `SurvivorModule` 统一编排：

```text
Launcher 登录成功
  → SurvivorHomePresenter（Launcher 场景，不加载战斗对象）
  → 点击开始
  → 异步加载 SurvivorsDemo
  → SurvivorMainPresenter / 战斗
  → GameOver 返回主页
  → 异步加载 Launcher 并重新显示 SurvivorHomePresenter
```

`UILauncher/UIRoot` 与 `GameMgr` 都会跨场景保留。Home、局内 HUD 和 GameOver 因而可以复用原有 UIManager Presenter 缓存；新加载的 Launcher 中若存在重复启动对象，继续由现有单例逻辑销毁。`EventSystem` 不再序列化到 Launcher 场景，而由首个有效 `UILauncher` 在常驻 UIRoot 下创建一次，避免返回场景时短暂启用两个 EventSystem。完整规则见 `Docs/Modules/SurvivorSceneFlow.md`。

## 5. Module / MVC 业务框架

核心目录：

```text
Assets/Scripts/Framework/MVC/
```

当前框架采用按业务域组织的 Module + MVP/MVC 风格职责划分：

```text
ModuleManager
    ↓
 BaseModule
    ├─ Command
    ├─ Proxy
    └─ Presenter
          ↓
         View
```

### ModuleManager

负责：

- Module 注册和创建；
- 批量初始化；
- Update 驱动；
- Module 释放。

它是 Module 系统的统一入口，不承载具体业务规则。

### BaseModule

每个业务模块通过唯一 `ModuleName` 标识，并聚合本模块的 Command、Proxy 与 Presenter。

原则：

- `OnInit` 做模块内部对象登记和初始化；
- `OnRelease` 负责对应生命周期收口；
- 模块内部组件优先通过模块自身获取；
- 跨模块访问必须显式经过 `ModuleManager` 或稳定接口/事件边界；
- 禁止形成循环依赖。

`GuideModule` 是由 `GameMgr` 注册的独立业务模块，持有纯 C# `GuideRunner`，并登记 `GuidePresenter` 管理引导界面。开始引导时模块先启动流程，再通过 UIManager 加载 `GuidePanel` Prefab；Presenter 订阅 Runner 与目标点击，`GuideView` 只更新 Prefab 内的手势、说明和四片遮罩。引导层使用 `Tip` 层并置于该层最上方，不在场景里另行创建遮罩或气泡。

Presenter 采用定义于 `Assets/Scripts/Define/ViewType.cs` 的模块 ViewType 映射：模块在 `OnInit` 中通过
`RegPresenter<TPresenter>(viewType)` 登记 ViewType 与 Presenter 的一一对应关系，调用方统一 `await OpenWindow<TPresenter>(viewType, args)` 打开界面。该方法始终返回 Task；`UIManager` 内部决定复用缓存或异步加载 Prefab，调用方不需要选择同步/异步接口。Presenter 的 `Layer` 与 `PrefabPath` 属性分别决定 UI 层级和传给 `AssetLoader` 的资源键，默认层级是 `Window`；特殊界面由具体 Presenter 重写，注册或打开接口不再传入层级和资源键。一个 Presenter 类型应只归属一个 Module，并只绑定一个 ViewType；`BaseModule` 负责本模块内的重复注册校验。Presenter 缓存身份由 `UIManager` 内部使用模块名与 ViewType 组合生成，组合键不属于共享 ViewType 定义或业务 API。ViewType 命名采用 `模块名ViewType`，例如 `SurvivorViewType` 与 `MiscViewType`。
已打开的 Presenter 仅可通过 `GetPresenter(viewType)` 按 ViewType 查询，不提供按 Presenter 类型查询的 Module API。

### Proxy

负责：

- 模块业务数据与状态；
- 网络协议注册和协议回调；
- 数据层面的业务操作。

不应直接操作 UI。

### Command

负责一次明确的业务动作或业务流程编排。

Command 不自行成为长期事件中心，不应承担持久化数据容器，也不要直接处理底层网络协议细节。

`BaseEmitter` 是 Module、Command、Proxy 与 Presenter 共用的 EventBus 生命周期封装：`On` 记录订阅，`Emit` 派发事件，`OffAll` 统一解绑且可重复调用。Presenter 在 `OnClose` 解绑，Proxy、Command 与 Module 在释放时解绑；它不创建第二套事件系统。

### EventBus 使用约定（团队统一规则）

- 统一使用 `EventBus.On(eventId, listener, owner)` / `EventBus.Off(eventId, listener, owner)`。
- 事件 ID 必须在 `Assets/Scripts/Define/EventDefine.cs` 中集中声明；该文件从 1000 起自动分配递增 ID，业务代码禁止直接传入数字。
- `owner` 表示订阅归属对象，通常是 `this`、Presenter、Module 或 UI 实例；它不是可选参数。
- 同一事件名允许多个 `owner` 同时监听；同一 `owner + listener` 仅允许注册一次，避免重复订阅。
- 发生销毁、关闭或场景切换时，必须按 owner 做清理，例如 `EventBus.Off(..., this)` 或 `EventBus.OffAll(this)`。
- 不再使用无 owner 的旧写法：`EventBus.On(eventId, listener)`、`EventBus.Off(eventId, listener)`。
- 所有监听器统一使用 `Action<EventContext>`；`EventContext.EventId` 保存事件 ID，`Data` 保存可选数据，`HasData` 直接根据 `Data != null` 判断是否存在数据，因此无参派发与显式传入 `null` 都视为无数据。
- `Emit(eventId)` 与 `Emit(eventId, data)` 可以用于同一事件 ID，监听方通过 `HasData` 判断是否携带数据，并通过 `TryGetData<T>` 或 `GetData<T>` 读取具体类型。
- 统一消息结构以一次 `object` 装箱换取相同事件名下的有参/无参派发能力；高频且类型固定的对象内部通知仍优先使用直接调用或强类型 C# 事件。
- `owner` 不可为 `null`；传入 `null` 会记录错误日志并拒绝本次注册/解绑，不再抛出异常，避免产生无法通过 `OffAll(owner)` 清理的订阅。
- `Emit` 派发时逐监听器隔离异常：单个监听器抛出的异常会记录事件 ID 与 owner 类型后继续派发给其他订阅者，不会中断事件链。
- `EventContext.GetData<T>()` 在无数据或类型不匹配时记录错误日志并返回类型默认值；需要显式判断类型时使用 `TryGetData<T>()`。
- `GameMgr.OnDestroy` 在所有系统释放后调用无参 `EventBus.OffAll()` 兜底清空静态订阅表，避免未解绑的 MonoBehaviour 被跨会话强引用。

```csharp
// 正确：按 owner 归属注册
EventBus.On(EventDefine.FROG_HEALTH_CHANGED, OnUpdateHp, this);
EventBus.Off(EventDefine.FROG_HEALTH_CHANGED, OnUpdateHp, this);

void OnUpdateHp(EventContext context)
{
    if (context.TryGetData(out int hp))
    {
        // 有参事件：使用本次携带的数据。
        return;
    }

    // 无参事件：从当前业务状态刷新。
}

// 正确：一个事件可被多个界面同时监听
EventBus.On(EventDefine.FROG_HEALTH_CHANGED, RefreshUIA, panelA);
EventBus.On(EventDefine.FROG_HEALTH_CHANGED, RefreshUIB, panelB);

// 错误：不要再写回无 owner 版本
// EventBus.On(EventDefine.FROG_HEALTH_CHANGED, RefreshHp);
```

### Presenter / View

Presenter 负责界面生命周期、交互协调和展示逻辑；View 负责 Unity 组件引用与显示。

业务 UI 的目标调用方向为：

```text
UIManager -> Presenter -> View
                    ↓
             Module / Proxy / Command
```

网络回调不要直接反向操作 View。

## 6. UI 系统现状

核心实现：

```text
Assets/Scripts/Framework/MVC/UIManager.cs
```

`UIManager` 当前是纯 C# 单例，已经包含：

- UI 层级配置；
- 通过 `AssetLoader` 加载 Prefab；
- 统一的 Task Presenter 打开接口；缓存复用与首次异步加载由 UIManager 内部处理，相同 ViewKey 的并发打开共享任务，Module 释放时阻止迟到加载创建界面；
- Presenter 创建、缓存和生命周期调用；默认按 `Presenter.Layer` 挂到全局层级，也支持复合界面显式指定局部父节点；
- Window 打开/关闭；
- 为兼容 FrogAdventure 原型而暂留的旧式 `ShowUI` / `HideUI` 路径缓存接口（已标记弃用）；

`Framework/UI` 另提供与业务窗口框架相互独立的通用组件：

- `VirtualList`：固定尺寸纵向、横向或网格虚拟列表，支持单一渲染/点击/滚动回调、稳定键选中恢复和索引定位；
- `ListTab`：基于 `VirtualList` 显示页签，通过 `ModuleName + ViewType` 在宿主 `content` 下打开目标 Presenter；切走的 Presenter 隐藏后延迟销毁，宿主销毁时立即清理所有子 Presenter；
- `VariableHeightVirtualList`：纵向异高列表，支持多模板、业务高度计算/失效刷新、稳定键选中恢复和索引定位；
- `UIProgressBar`、`UIImageFont`、`UISizeFitter`、`UIGray`、`TMPOutline` 等表现组件。

两种虚拟列表都只创建可见范围附近的 Item，并要求绑定方在关闭或销毁时调用 `ClearHandlers()`。固定尺寸列表负责 horizontal/grid；异高列表只负责 vertical，不要把两套布局能力混写成一个组件。

当前层级枚举为：

```text
Main
Window
Model
Tip
```

需要注意：

1. `AssetLoader` 是项目资源加载的唯一入口，提供兼容同步/异步加载与显式 `AssetHandle<T>` 租约接口；`UIManager`、`AudioManager` 等调用方不得直接使用 `Resources.Load` 或 Addressables API。异步同键同类型的并发请求共享一次后端加载。UI Presenter 销毁、音频停止/播放结束、对象池清空且活跃实例归还时分别释放句柄；全局退出时 `GameMgr` 先释放 UI 与池缓存，再调用 `AssetLoader.ReleaseAll()` 兜底。迁移期间先查询 `ResourcesAssetLoader`，未命中时再查询 `AddressablesAssetLoader`，资源键保持稳定。四个 Survivor UI Prefab 已迁移到本地 `SurvivorUI` Group，通用弹窗 `AlertTipsPanel` 位于本地 `CommonView` Group，公共音频 Clip 位于本地 `Audio` Group。具体边界见 `ResourceManagement.md`。
2. `CloseWindow` 会关闭并销毁 Presenter；`HidePresenter` 只关闭显示状态并保留缓存。`Model` 仅表示 UI 渲染层级，不参与弹窗栈管理。
3. 修改 UI 层级、粒子、红点等渲染顺序时，优先遵循现有 Canvas/父子层级模型，而不是无限放大 `sortingOrder`。

资源系统的当前能力、所有权边界、对象池协作和 Addressables 演进计划见 [ResourceManagement.md](ResourceManagement.md)。

## 7. Network / Protobuf 现状

核心目录：

```text
Assets/Scripts/Framework/Network/
```

仓库中当前可验证的核心组成包括：

```text
NetworkMgr.cs
PacketCodec.cs
ProtoMgr.cs
ProtoRegister.cs
README.md
```

职责方向保持为：

```text
连接管理
   ↓
Packet 编解码
   ↓
Proto 编解码 / 注册
   ↓
消息分发
   ↓
Proxy / Module 业务处理
   ↓
Presenter / UI
```

约束：

- 底层网络层不直接操作 UI；
- 协议处理优先落到 Proxy/业务层；
- `cmd` 类型在整个协议链路保持统一；
- Proto 映射/注册优先自动化，避免业务协议越来越多后维护大量手写注册代码。
- `NetworkMgr` 通过 `ConnectionState` / `ConnectionStateChanged` 向业务层暴露连接流程；首次连接失败与已连接后的断线都会进入指数退避重连流程，等待时间受上限和随机抖动控制，`Close()` / `Dispose()` 会取消等待中的重连。`GameMgr.EnableSocketConnection` 只控制 `GameMgr.Start` 的启动自动连接；显式调用 `NetworkMgr.Connect()`（例如测试按钮）不受该自动连接开关影响。
- `NetworkMgr` 的 `Send` 返回传输结果；`Request` 支持按 responseCmd 等待响应并超时。`MessageId` 是请求/响应的业务协议类型，同一 responseCmd 由唯一职责方处理，不支持并发等待。网络层通过 `ConnectionFailed` 上报重连耗尽，由 `MiscModule` 决定通用提示与场景重载，不再直接依赖 UI 或场景 API。
- `MiscProxy` 注册并处理服务端通用 `S2C_ERROR` 协议，通过 `MISC_OPEN_ALERT` 事件进入现有通用弹窗链路；协议 Handler 随 Misc 模块生命周期自动注册和注销。
- `NetworkMgr` 在解码前校验 WebSocket 二进制帧总长度，默认上限为 1 MiB；未知 cmd、Packet/Proto 解码异常和业务 Handler 异常按阶段隔离并丢弃当前帧，不输出协议正文，也不因此主动改变连接状态。

Network 的已知限制、优化优先级与后续规划统一记录在 `Assets/Scripts/Framework/Network/README.md`；新增网络能力时应同步更新该文档。

## 8. 通用基础设施

`GameMgr` 当前明确驱动：

- `TimerManager`
- `PoolManager`
- `ModuleManager`
- `NetworkMgr`

`TimerManager.AddTimer` 的时间参数以毫秒为单位，内部按缩放后的游戏时间推进；帧计时器仍以帧数配置。

`PoolManager` 的普通 GameObject 池按 Prefab 分组复用实例，并通过最低保留量、最大隐藏缓存量和空闲超时进行分批缩容；这些限制只作用于 `[PoolRoot]` 中已归还的对象，不限制场上活跃对象。用资源句柄预热的池会保留 Prefab，清池后仍等待活跃实例归还或被检测销毁才释放句柄。UI 池保持独立生命周期。

`Framework/Animation` 提供不依赖 Animator Controller 的通用序列帧能力：`AnimFrameBase` 负责播放状态和生命周期，`AnimFrame` 是显示组件，通过 Inspector 拖入 `SpriteRenderer` 或 UI `Image` 决定渲染目标；前者按 `Time.deltaTime` 推进，后者按 `Time.unscaledDeltaTime` 推进，使暂停时 UI 动画仍可播放。动画数据统一由 `AnimFrameConfig` 资源提供，播放器仅从配置的 `Clips` 与 `DefaultClipName` 查找动作；未挂载配置时不会播放并输出告警。池对象或界面被禁用时会停止播放并清理完成回调，重新启用时可按配置自动播放。

这些属于项目级基础设施。新增 Manager 前先检查是否已有同职责实现，避免产生：

```text
XXXManager
XXXMgr
XXXService
```

三套重复系统。

## 9. Codex Skill

仓库已存在：

```text
.codex/skills/unity-mvc-development/SKILL.md
```

它用于“新增或修改 MVC 风格业务模块”这类任务，不是所有 Unity 工作的万能 Skill。

执行 MVC 业务任务时推荐阅读顺序：

```text
AGENTS.md
   ↓
Docs/Architecture.md
   ↓
.codex/skills/unity-mvc-development/SKILL.md
   ↓
目标 Module 与 Framework/MVC 基类
   ↓
真实调用方
```

对于 Shader、场景布局、纯美术资源、Editor 工具等非 MVC 工作，不应强行套用该 Skill。

## 10. 依赖设计原则

推荐依赖方向：

```text
Gameplay / Feature Module
        ↓
Business Abstraction / Framework API
        ↓
Framework Infrastructure
        ↓
Unity / Network / Resource implementation
```

重点规则：

- Framework 不反向依赖某个具体玩法 Module。
- View 不成为业务状态真源。
- Network 不依赖 UI。
- 跨 Module 协作优先稳定接口、事件或共享 Service。
- 不为了“解耦”滥用全局 EventBus；明确的一对一调用仍可使用接口。
- 遇到互相依赖时，先抽取共同契约或上移稳定能力，不允许用 Singleton 查找把循环依赖藏起来。

## 11. 当前架构的演进原则

以下是演进原则，不代表已经完成：

- 资源加载已抽象为 `AssetLoader`，当前采用 Resources 优先、Addressables 回退的迁移模式，后续逐步迁移剩余资源并补齐按资源生命周期释放；
- Module 系统继续保持显式生命周期和依赖边界；
- Proto 注册继续向生成式/自动注册方向演进；
- 具体玩法逐步复用 Framework，而不是把玩法特例塞回 Framework；
- 新通用系统先在真实业务中验证，再沉淀为 Framework，避免提前设计“大而全”框架。

## 12. Survivor 模块当前实现

Survivor 玩法的模块级设计记录在：

```text
Docs/Modules/Survivor.md
```

当前已实现的职责边界：

- `SurvivorModel` 保存一局 Survivor 的血量、等级、经验、待处理升级次数、击杀数、局内宝石/金币、玩家永久属性修正和游戏状态；
- `SurvivorProxy` 持有 Model，是生命和永久玩家属性的唯一修改入口，负责数据修改及未来协议同步，不直接操作 UI；
- `SurvivorGameplayController` 编排 Home 开始战斗、场景切换、经验结算、连续升级、暂停、结算重开和返回主页；
- `SurvivorHomePresenter` 只提交开始战斗请求，局内主界面 Presenter 只读取 Model 快照并展示；
- 技能选择 Presenter 仅将玩家选择通过回调交给 GameplayController。

Survivor 内部的 `PlayerAttributeSystem` 统一定义 `PlayerStat`、固定/百分比修正和最终计算公式。`UpgradeSystem` 只提交永久升级，`BuffSystem` 只提供有生命周期的临时修正，`Hero` 和武器只消费最终属性，不各自保存永久升级数据。该能力属于 Survivor 业务域，不是项目级全局 Manager。

`DropItemManager` 和 `WeaponManager` 目前仍是 Survivor 场景中的旧组件；它们的生成与武器创建逻辑尚未迁移，但不再保存 UI 展示数据，也不再由 Presenter 直接调用。

## 13. AI 修改项目时的检查表

修改前：

- 搜索目标类是否真实存在；
- 阅读调用方和生命周期；
- 判断修改属于 Framework 还是具体 Module；
- 判断文档描述的是“当前实现”还是“未来方向”。

修改后：

- 检查是否引入跨层反向依赖；
- 检查事件、Tween、协程、异步回调是否正确释放；
- 检查序列化字段和 Prefab/Scene 兼容；
- 检查是否误改 Unity `.meta`、场景或无关资源；
- 架构边界若发生变化，同步更新本文。
- 区分静态检查、Unity 编译、Play Mode 与 Build 的验证结果；仓库当前没有正式 Test Assembly，`TestCode` 不能作为自动化测试通过的证据。

---

这份文档的目标不是把项目冻结成某种“完美架构”，而是让后续 ChatGPT、Codex 和开发者每次进入项目时，都先基于**仓库真实状态**继续演进，而不是根据上一次聊天记忆重新猜一遍项目。
