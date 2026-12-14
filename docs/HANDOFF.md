# 交接文档 · 潮涌 Overrun

> 最后更新：2026-12-14 13:09
> 接手前先读这份，再动代码。

## 一、这是什么

一个 2D 弹幕生存（幸存者类）Unity 原型，**定位是「性能工程案例」，不是「做个游戏」**。
游戏是载体，真正交付的是「可复现的测量链 + 逐级优化的数据」。

当前正把它从「性能 demo」补成「完整可玩的游戏」（见 `docs/roadmap.md`）。

## 二、仓库与提交状态

- 远程：`https://github.com/LinKI2K/overrun`（**私有**）
- 分支：`main`
- 最后一次已推送提交：`c7e5a7f feat(P2): 卡与波次的数据层`

**⚠️ 本地有未提交改动**（P2 系统层，写完但没提交）：

| 文件 | 内容 |
|---|---|
| `Assets/Scripts/Systems/WaveDirector.cs` | 新增：波次状态机 + 战前补给 + 评级 + IMGUI 三选一 |
| `Assets/Editor/CardBootstrap.cs` | 新增：生成 12 张卡 / 卡池 / 三波表，挂 WaveDirector |
| `Assets/Configs/Cards/*.asset` | 12 张卡（C/B/A/S 各 3 张） |
| `Assets/Configs/CardPool_Core.asset`、`WaveTable_Standard.asset` | 卡池与波次表 |
| `Assets/Scripts/UI/HUD.cs` | 布局调整：左上只留 HP/KILL/ENEMY/FPS；死亡与通关结算文案分开 |
| `Assets/Scripts/UI/StartMenu.cs` | 开始界面交互控制器：只恢复 timeScale 并处理开始按钮，不再绘制 UI |
| `Assets/Scripts/UI/CardSlotView.cs` | 单张补给卡的 UGUI 视图：只显示数据、上报点击，不做布局 |
| `Assets/Scripts/UI/MainUIController.cs` | Main 场景 UGUI 状态控制器：HUD / 选卡 / 暂停 / 结算切换与 4Hz 文本刷新 |
| `Assets/Scenes/Main.unity` | 已挂 Canvas + MainUIController；旧 `HUD` 组件已移除，`DebugStress` 保留 |
| `Assets/Scripts/UI/TitleIdleSway.cs` | 标题待机摆动：围绕自身中心 Z 轴 ±15° 循环，周期 2.4 秒 |
| `Assets/Scripts/UI/IcefieldScroll.cs` | 冰原长卷 Quad 滚动：按相机视野重算 Quad 尺寸与 tiling，UV 横向循环 |
| `Assets/Scripts/UI/IcefieldSnowFitter.cs` | 雪花发射区跟随相机顶边与屏宽，避免分辨率变化时铺不满 |
| `Assets/Art/StartScene/BG_IcefieldScroll.png` | 冰原长卷背景素材，Point/无压缩/Repeat |
| `Assets/Art/StartScene/FX_SnowParticles.png` | 雪花 4 帧粒子图，Point/无压缩/Multiple |
| `Assets/Art/StartScene/IcefieldScroll.mat` | 长卷 Quad 用的 Unlit/Texture 材质 |
| `Assets/Art/StartScene/SnowParticles.mat` | 雪花粒子用的 Sprites/Default 材质 |
| `Assets/Scenes/StartScene.unity` | 新增：Build Settings 第一项；Canvas/EventSystem/标题/说明/按钮均为场景对象 |
| `Assets/Editor/StartSceneBootstrap.cs` | ⚠️ 旧的一次性装配脚本，会重建旧版 StartScene，**不要随意运行**，否则会覆盖当前手动调好的界面 |
| `Packages/manifest.json` | 新增 Unity 官方 UGUI 包 `com.unity.ugui` 1.0.0 |
| `Assets/Scripts/Core/GameManager.cs` | 死亡锁时间；通关与死亡区分；重开还原属性并重置到第一波 |
| `Assets/Scripts/Debug/DebugStress.cs` | R 只在死亡后重开、通关后返回 StartScene；选卡阶段忽略 R |
| `AutoWeapon` / `PlayerController` / `Enemy` / `EnemySpawner` | 加了卡片接口与波次倍率；武器和玩家支持重开还原初始属性 |

**规则：不说不做。** commit 和 push 都必须等负责人明确说，两件事分开。

## 三、目录与职责

```
Assets/
  Scenes/Main.unity          装配式场景（相机/Player/EnemySpawner/GameManager/HUD/Benchmark/WaveDirector）
  Prefabs/                   Enemy.prefab、Bullet.prefab
  Configs/                   所有数值资产（SO）
    Enemy_Basic / Weapon_Basic / Wave_Default   P1 抽离的三份配置
    Cards/*.asset                               12 张补给卡
    CardPool_Core / WaveTable_Standard          卡池与波次表
  Scripts/
    Core/       GameManager、EntityRegistry、EnemyUpdater、EnemySnapshot、SpatialHash
    Enemies/    Enemy（时间片 Tick + 分离力）、EnemySpawner（对象池 + 出怪）
    Player/     PlayerController、AutoWeapon（对象池 + 索敌）
    Combat/     Bullet（池化，命中或超时归还）
    Systems/    WaveDirector（P2 新增）
    UI/         HUD（IMGUI，4Hz 缓存文本避免 GC）
    Debug/      BenchmarkRunner、DebugStress
    Config/     EnemyConfig / WeaponConfig / WaveConfig（P1）、CardConfig / WaveDefinition / WaveTable / CardPool（P2）
  Editor/
    ProjectSetup.cs   一次搭场景（Tools/Overrun/Rebuild Scene）
    BuildScript.cs    打 Windows Development Build
    ConfigBootstrap.cs 建 P1 配置并接线 + 校验器
    CardBootstrap.cs  建 P2 卡与波次表并接线
```

## 四、已经做完的（有数据）

| 阶段 | 做了什么 | 结果 |
|---|---|---|
| L0 | 朴素实现 + 跑分器 + Dev Build 口径 | 3000 敌：脚本 7.27 ms、GC 5.7 KB/帧 |
| L1 | 实体注册表 / 对象池 / 4 组时间片 | 脚本 2.99 ms（−59%）、GC 0.8 KB（−86%） |
| L2a | 敌人分离力，朴素 O(n²) | 4000 敌 102 ms |
| L2b | 均匀网格空间哈希（格子=分离半径、3×3 邻格、零分配） | 3.16 ms，加速比随规模 12.5× → 32.3× |
| P1 | 数值配置抽离到 SO + 校验器 | 改数值不碰代码 |

数据存档：`docs/bench/L0_baseline.csv`、`L1_baseline.csv`、`L2a_naive_separation.csv`、`L2b_spatial_hash.csv`。

## 五、怎么跑

1. Unity 2022.3 LTS 打开项目，载入 `Assets/Scenes/StartScene.unity`
2. 按 Play，点击「开始游戏」进入 Main；也可直接载入 `Assets/Scenes/Main.unity` 测试
3. 进入 Main 后先弹**战前补给**（三张卡），按数字键 1/2/3 选一张才开打；选卡阶段按 R 无效
4. `WASD` 移动，自动攻击；`F2` 加 100 敌
5. 波次制：每波 30 秒，共 3 波，波次间弹卡
6. 玩家死亡时游戏暂停，按 R 从第一波重开，并还原玩家与武器的初始属性
7. 三波完成后游戏暂停，按 R 返回 StartScene

## 六、怎么测（重要）

- **必须用 Development Build**，编辑器数据含编辑器开销，不能当绝对值
- 打包：菜单 `Tools/Overrun/Build Benchmark Player` → `Build/Overrun.exe`
- 跑分：场景里 `Benchmark` 对象，勾 `autoRunOnPlay` 后 Play；档位在 Inspector 里配；输出 `Build/Logs/*.csv`
- 口径：每档预热 3 s + 采样 15 s；指标看 `behaviourMs`（脚本耗时）与 `gcBytes`
- **帧时在 L2b 之后不可跨版本比较**：分离力改变了敌人分布，大量敌人被剔除到屏幕外，帧时下降来自剔除

## 七、约定与红线

1. **不自行 commit / push**，等明确指令
2. 不引第三方框架（ECS / DI / 状态机库），每一行都要讲得清
3. UI 不做每帧 `SetText`；IMGUI 文本按 4Hz 缓存（会污染 GC 数据）
4. 补给卡改的是组件的**运行期字段**，不改原始 SO（否则污染资产、重启丢失）
5. 每次优化只改一个变量，改完必须复测并更新 README 数据表

## 八、已知问题

| 问题 | 说明 |
|---|---|
| 评级阈值偏严 | `score = 0.5×击杀比 + 0.5×生命比`，S 档需 ≥0.85，实战很难拿到 |
| 卡池要求每档 ≥3 张 | `CardPool.Draw` 抽 3 张不重复，某档不足 3 张就只会给 2 张 |
| 三波打完走的是旧流程 | `WaveDirector.Finish()` 只是调 `GameManager.GameOver()`，没有独立结算界面 |
| 局内 IMGUI 界面是临时的 | StartScene 已用 UGUI；局内 HUD、选卡、结算仍由 IMGUI 绘制，P3 统一换 UGUI |
| 卡片数值叠加无上限 | 没有对同一张卡的重复次数做限制 |
| 卡池权重随机目前失效 | 每档只有 3 张卡，`Draw` 固定抽 3 张，实际每波都会给出整档全部卡 |
| 敌人速度疑似调试残留 | `Enemy_Basic.asset` 的 `speed` 当前为 8，P1 基线是 1.6，提交前确认是否恢复 |

## 九、下一步（按优先级）

1. **验证 P2**：选卡 → 30 秒 → 结算 → 下一波卡品质变化，跑满三波
2. **P3 UGUI**：主菜单 / 局内 HUD / 暂停 / 结算四状态，替换所有 IMGUI
3. **P4 存档**：局外成长 + JSON（带 schemaVersion）
4. **P5 打磨**：伤害数字、受击反馈、音效、首局引导
5. 收尾：录屏、仓库转公开、README 补「完整游戏」章节、简历加一条玩法闭环

## 十、踩过的坑（别重复踩）

- **Unity 窗口失焦时播放循环会停**：必须 `PlayerSettings.runInBackground = true`，且**改这个必须在非播放模式**，播放中改不落盘
- **`SpatialHash.CellSize` 默认值恰好等于分离半径**：只比较数值会导致网格从未配置、索引 −1、每帧抛 `IndexOutOfRange`。已加 `IsConfigured` 判断与 Clamp 兜底
- **朴素分离别直接读 `Transform.position`**：100 万次原生调用会把算法代价完全盖掉（曾测出 300 ms/帧的假数据），必须先做位置快照
- **IMGUI 的 `GUI.color` 只是给默认 Box 贴图染色**，做不出品质色边框，要用 `DrawTexture` 自己画
- **`Time.timeScale = 0` 会跨场景保留**：从死亡/通关结算返回 StartScene 后，开始界面必须在 `Awake` 里恢复为 1，否则按钮点了也没反应
