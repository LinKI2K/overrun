# TODO · 潮涌（OVERRUN）项目

> 最后更新：2026-12-18
> 最新提交：`80d959c 制作了三个UI动画`（已 push 到 `origin/main`）；伤害数字已落地但未提交
> 远程：`https://github.com/LinKI2K/overrun`
> 本文件已合并原「玩法扩展 TODO」（2026-12-17 讨论定稿）。
> 总原则：**技术骨架不动、玩法往上长**。简历骨架 = 技术量化（可验证），玩法 = 让人愿意点开的外壳（靠试玩/视频证明）。

## 下一步（按优先级）

1. **P5 手感与 BGM**（已完成）：受击反馈、音效、首局引导（已 push `81e7229`，冻土泥地背景 alpha 0.45 无暖光晕）、伤害数字、双场景 8-bit BGM（Start A + Main C 双层升级轨 + 选卡低通，代码 `BgmPlayer.cs` 已实机验证，待提交）均已落地。**DPS 账已完成**（见下）。下一步：BenchmarkRunner 2000 敌性能回归 → 录屏 / README / 仓库公开 / 简历。
2. **P0 玩法骨架**：波次配置化 → 翻滚 → 射击重做与数值平衡 → 炮击预警怪。
3. **性能回归**：BenchmarkRunner 2000 敌档确认 GC 归零；波次配置化后重跑一次，确认历史数据口径不破。
4. **收尾**：录屏、README 补全、仓库转公开、简历成稿。

## 0. 定位与口径

- [ ] 明确两套数据口径，README 分开写：
  - **Benchmark 档（实验室）**：2000 / 3000 / 4000 敌，用于证明优化收益与斜率（32× 只有 4000 档测得出来），**不是关卡内容**。
  - **完整游戏实测（门禁）**：真实峰值档（按配额定最大同屏 + 弹幕 + UI/特效），帧时退化 >10% 停。
- [ ] 简历 4~6 行：定位 1 行 + 技术 3 条带数字 + 玩法 1~2 条 + 在线试玩/30~60s 视频链接。
- [ ] 措辞：不写「强化 Player 性能（角色能力）」与「性能优化」混用；不写 "Undertale / Sans"；内容量不夸大。
- [ ] 投递前先封板可演示版本：**当前版本 + 翻滚 + 手感三件套 + 1 种新怪**；Hazard 与其余新怪放投递后迭代。

## 1. P0 必做（按顺序）

### 1.1 P5 手感三件套（优先级高于新怪）

- [x] 伤害数字（2026-12-18 落地：`FX_DamageDigits` 合图 + `DamageNumberSystem`，0.5s 弹出/上浮/渐隐，`Enemy.TakeDamage` 触发，无每击分配，未提交）
- [x] 受击反馈（含屏幕反馈）：冰红四边暗角（0.2s 淡出）+ 相机 0.12s 抖动 + A 版 8-bit 短叮 `SFX_Hit.wav`；`PlayerController.TakeDamage` 0.35s 节流；2026-12-24，未提交
- [x] 音效（2026-12-26 全部选定并接入）：`SfxSystem` 场景单例（根节点 `SfxSystem`，`shootSource` 每次开火 ±5% 变调，`sfxSource` PlayOneShot，零分配）；10 个 clip 在 `Assets/Audio/SFX_*.wav`（PCM / DecompressOnLoad）
  - 选型：射击 A / 击杀 A / 翻滚 B / 选卡 A / 波次开始 B / 波次结束 C / 炮击预警 C / 炮击爆炸 B / 死亡 A / 通关 A；生成器 `_ArtSource/audio_gen.py`，终选归档 `_ArtSource/audio/chosen/`；炮击预警后续二次调软（1500→430Hz、RMS 0.12→0.05，以视觉提示为主）
  - 挂点：AutoWeapon.Fire→shoot；Enemy.Die→kill；PlayerRoll.TryRoll→roll；WaveDirector（PickCard→cardPick、StartCombat→waveStart、EndWave 非末波→waveClear）；AirStrikeSystem（SpawnStrike→warn、进入 Blast→blast）；GameManager（GameOver→over、CompleteRun→victory、Restart→StopAll）
- [x] 首局引导（2026-12-28 落地，已提交 `81e7229`）：放 `StartScene`（`Canvas/IntroNoteGuide`，平时 SetActive(false)）；`StartMenu.StartGame` 在 `SaveService.Load().runs <= 0` 时拦截并禁用开始按钮，播放 `IntroNoteGuide`（0.85s 黑暗浮现 → 点击/Space 烧毁 → 9 帧序列 + 合成烧纸音 `SFX_NoteBurn.wav` → 末 0.25s 压黑 → `LoadScene("Main")`）
  - 素材：Aseprite 手绘 `intro_note_wide.aseprite`（256×160，4x=1024×640）+ `intro_note_burn.aseprite`（9 帧），导入 `Assets/Art/StartScene/IntroNote/`（Sprite / Point / 无压缩 / alphaIsTransparency）；光晕 `Intro_Note_Glow.png`（Bilinear）；音效生成脚本 `_ArtSource/gen_note_burn_sfx.py`
  - 注意：Linear 色彩空间下黑底 alpha 0.88 只有约 38% 感知亮度，待机黑底用 `idleBlackAlpha=0.985`；预览开关 `debugAlwaysShow`（自己的档 runs=19，想亲眼看勾它或右键组件「立即播放引导」）
  - 已 Play 验证：runs=0 拦截并播引导、点击推进烧毁序列与音效、末段压黑后进 Main（约 1.23s）、runs=1 走 `onClick` 直接进 Main 不播、AudioListener 全程 1 个；`GameManager.Restart` 在 Main 内重开不经 StartScene 天然不重播。测试后已恢复真实存档

### 1.2 波次配置化重构

- [x] `WaveDefinition` 增加 `WaveEntry[] entries`（config + prefab + count，固定种类与数量；`TotalQuota` 自动求和）
- [x] `EnemySpawner`：**按 config 分池** + 配额队列固定种子洗牌；保留 `SpawnAt(Vector3)` 兼容 BenchmarkRunner（池按需增长，暂未预热）
- [ ] 出生点随机：检查现存 `dir.x*radius*1.7` 椭圆分布 vs 16×9 场地；保证大于安全距离，不刷在玩家脚下
- [x] `WaveDirector`：结束条件定死为「配额出完且场上清空 + 0.6s 缓冲」优先，`duration` 兜底超时
- [x] 评级口径同步改：击杀分分母换 `TotalQuota`，HP 评分权重不变
- [x] 2000 敌 bench 回归：BehaviourUpdate 中位数 2.015ms（L2b 基线 1.783ms），GC 中位数 16708B（基线 15924B），无数量级退化
- 决策：`EnemyConfig` 本版不加行为/类型字段，新怪能力由独立行为组件承载，避免 config 膨胀

### 1.3 翻滚

- [x] 独立组件 `PlayerRoll.cs`（不塞进 `PlayerController.Update` 长条件）
- [x] 参考参数：位移 3m / 0.18s、无敌帧 0.25s、冷却 0.9s（从起手计）
- [x] 无敌帧 `IsInvincible` 豁免 `touchDps`（`TakeDamage` 已接入），Hazard 后续查询同一属性；**未复用** `Invincible`（跑分专用）
- [x] 方向取当前移动输入，无输入取当前朝向；输入用 Space / 左 Shift；2026-12-24，未提交

### 1.4 射击重做 + 数值平衡

- [x] 降射速（`Weapon_Basic.interval` 0.12 → 0.30）+ 放大子弹贴图（`Bullet.prefab` scale 0.55 → 1.10，2× 整数像素倍）；2026-12-24，未提交
- [x] `Bullet.HitRadius` 由 0.45 同步调到 0.65（判定略大于视觉半径 0.55，HitRangeDebugger 绿圈可对齐验证）
- [ ] 做 DPS 账（2026-12-28 完成）：离散仿真（复刻子弹飞行/自毁/4桶时间片/空袭/抽卡，约2000局校准）+ 引擎 Play 实测三波。新数值：枪伤 6→8（0.30s 不变，裸枪 26.7 DPS）、基础怪 10→12 血 & contactRadius 1.05→0.85（touchDps 12 与 separationRadius 0.6 不动以保跑分口径）、炮击兵 maxHp 35→20 & strikeInterval 1.5→3.5（asset 优先于 prefab）；三波配额 40+5/50+10/60+10 → **36+3 / 48+4 / 60+5（总 39/52/65）**，hpMul 1/1.8/3 → **1.0/1.25/1.5**（基础怪 12/15/18 血，裸枪 2/2/3 发），speedMul → **1.35/1.45/1.55**，baseInterval → **0.36/0.30/0.24**，intervalDecayPerSecond=0、batchStepSeconds=999；评级阈值 s/a/b → **0.97/0.80/0.62**（防清场时 S 泛滥）。炮击兵保持外圈刷点（玩家自行抉择外圈清剿还是内圈风筝）。修复 `EnemySpawner` 用全局 `GameManager.Elapsed` 刷怪导致跨波加速（W2/W3 开场 3.2s/0.9s 倒完配额）的 bug，改本波 `_waveElapsed` 计时 + batchStep 除零保护；实测三波匀速出完于 13.8s/15.5s/15.7s
- [ ] 实测三波节奏，确认手感变化

### 1.5 炮击预警怪（人型扛筒兵，边缘刷新，击杀即停止炮击）

- [x] 表现三件套（2.5D）：灼烧环贴地 64×64×6 帧 + 边缘光墙 128×24（底亮上隐）+ 弹影 12×6 滑向圈心；`Assets/Art/FX/{AirStrike_Warning, AirStrike_LightWall, Shell_Shadow}.png`；2026-12-24
- [x] 行为覆盖点 `IEnemyBehavior`（策略模式）：`Enemy.Tick` 优先交给挂载的行为组件，基础怪零开销；2026-12-24
- [x] `AirStrikeSystem`（场景单例）：预警环+光墙+弹影+炮弹+爆炸五类池，状态机 Telegraph(0.9s)→Falling(0.35s)→Blast(0.3s)，集中 Tick 零分配；爆炸点到点判定 2.8m（不叠玩家受击圈，翻滚 3m 恰好出圈），翻滚无敌帧经 TakeDamage 自动豁免；2026-12-24
- [x] `MortarBehavior`：静止待机 + 周期空袭（首发 2s / 间隔 3.5s / 伤害 20 / 落点=玩家+≤1m 偏移）；击杀即停（出池 Unregister）；2026-12-24
- [x] `Enemy_Mortar` config（maxHp 20 / speed 0 / strikeInterval 3.5，2026-12-28 调；原 maxHp 35 / strikeInterval 1.5）+ `Mortar_Man` prefab（32×32 贴图 scale 1.6）+ 波次接入（wave2 +1、wave3 +2，配额 40/71/102）；2026-12-24
- [x] Play 验证：预警期不伤人 → 爆炸恰扣 20 → 翻滚出圈（dist 3>2.8）+ 无敌帧双保险不扣血 → 击杀后 Unregister 停止空袭；2026-12-24
- [ ] 爆炸特效暂用程序生成扩散环（`Explosion_Ring.png` 576×96），后续可换 Aseprite 手绘帧

## 2. P1 选做

### 2.1 弹幕敌兵

- [ ] 独立 `EnemyBulletPool` + 集中 Tick + 同屏上限 150~200（禁止每弹 Update / 协程 Instantiate）
- [ ] 弹幕模式 1~2 种（环形 / 扇形），SO 数据驱动

## 3. P2 延后（投递后迭代）

### 3.1 环境弹幕 / 场景危害层（Hazard，不是 Boss、不是怪）

- [ ] 独立 `HazardDirector` + 独立对象池 + 独立 sorting layer
- [ ] **不进** `EntityRegistry` / `AutoWeapon` 索敌 / `SpatialHash` / 分离力 / 击杀数；不是 `Enemy` 子类
- [ ] `WaveDefinition` 加 `hazard` / `patternSet` 字段挂接（不是 entries 条目）
- [ ] 判定用解析式（点到线段距离 / 圆-圆），**不挂 Collider**、不用 Physics2D
- [ ] 激光三态：细线预警 → 闪光蓄力 → 实线贯穿；预警 0.6~1s；配颜色/音效
- [ ] 设计约束：分区/通道不全屏（保留安全区）；有物理锚点（场边发生器）；时间窗 4~6s 非常驻；翻滚无敌帧生效
- [ ] 弹幕模式 SO 事件表（时间 → 类型 → 方向 → 速度 → 间隔）
- [ ] 联动：`ClearArena()` 一起停并归还、暂停跟随 `Time.timeScale`、死亡/重开/波次结束停
- [ ] 跑分隔离：不进 2000 敌 Benchmark 路径
- [ ] 性能可加「弹幕压力档」：真实敌数 + 200~300 发敌弹，池化 vs 朴素对照（新数据点）

## 4. 性能回归执行项

- [ ] BenchmarkRunner 2000 敌档，确认 GC 列归零（采样循环的 `string.Format` 已移走，未验证）
- [ ] 波次配置化与 Hazard 落地后各重跑一次，确认 §0 两套口径都成立

## 5. 收尾

- [ ] 录屏（30~60s 试玩视频）
- [ ] README 补全「完整游戏」章节（含真实峰值帧时）
- [ ] 仓库转公开
- [ ] 简历成稿（口径见 §0）
- [ ] 可选：`磨刀` 卡图标上半部分骷髅齿轮装饰观感偏怪，不满意可重生成

## 6. 防坑 / 已作废的结论

- 环境弹幕按独立 hazard 层实现后，原「评级冲突 / 索敌锁无敌目标」**不成立**（前提：不进战斗实体），无需 `IsTargetable`。
- 多体型怪会破坏「全敌同一 separationRadius → 一张空间哈希网格」的前提：杂兵统一半径，或分离力只对近战类生效。
- 新玩法任何一条，先问「挂在哪个池、是否零分配、是否走集中 Tick」，再写代码。
- 不为玩法推倒架构；不为做「像商业游戏」而无限加内容。

## 已完成

| 项目 | 结果 |
|---|---|
| DOTween 导入 | 官方免费版 1.3.045（`Assets/Plugins/Demigiant/DOTween`、`Assets/Resources/DOTweenSettings.asset`、17 个构建组加 `DOTWEEN` 宏）；`1edd7cd` |
| 暂停面板动画 | `PausePanelAnimator`：遮罩淡入 → 内容从上方滑入屏幕中心 → 阻尼弹簧 Q 弹；`80d959c` |
| 选卡分发动画 | `CardSelectAnimator`：三张卡中心半倍叠放 → 左 → 右 → 中 依次分发落位（中卡原地放大带轻微回弹）；`80d959c` |
| 结算面板动画 | `ResultPanelAnimator`：右侧滑入屏幕中央 → 轻微 Q 弹 → 停稳后文本上浮淡入、按钮依次缩放浮现；`80d959c` |
| 动画防长帧跳过 | 三套动画统一 `ManualUpdate` + 单帧步长封顶 0.05s；修掉首次发卡时首帧卡顿（实测 1.18s 长帧）导致直接落位的问题；`80d959c` |
| UI 图标落地 | 卡图标 ×12（64×64）、结算面板（620×420）、HUD 图标 ×2（24×24）；最近邻 + Point + 无压缩；`c365a12` |
| 卡槽布局调整 | 图标放大到 92×92、标题/描述下移不挡图标、删掉「按 1/2/3 选择」提示；快捷键仍可用 |
| 玩家动画状态机 | `Player.controller`：Bool `IsMoving`，Idle ↔ WalkShoot 零时长切换；Walk 24 帧 12 fps；`c581835` |
| 切换跳位修复 | Player 下加 `Visual` 子节点承载渲染，切 walk 上移 0.48 抵消 pivot 差异；坐标/发射点不动 |
| 朝向判定 | 左走朝左、右走朝右、上下移动保持朝向；只翻 SpriteRenderer.flipX；`7afbdd9` |
| 基础系统 | 性能基线、数值配置 SO 化、三波闭环、JSON 存档、各界面 UI、相机跟随、波次清场；`c365a12` 及更早 |
| 伤害数字 | 8-bit 像素 0–9 合图 + 池化 `DamageNumberSystem`：命中上方跳出、0.12s 弹出过冲、0.5s 上浮渐隐；`Enemy.TakeDamage` 触发、无每击分配；`9a41556` |
| 波次配置化 | `WaveEntry[]` 固定配额 + 按 config 分池 + 固定种子洗牌队列 + 清场提前结算（duration 兜底）+ 评级分母 `TotalQuota`；三波配额 39/52/65（36+3/48+4/60+5，2026-12-28 调） |
| 受击反馈 | `HitFeedbackSystem` 常驻冰红暗角 0.2s 淡出 + `CameraFollow.AddShake` 0.12s 抖动 + `SFX_Hit.wav` 8-bit 短叮；`TakeDamage` 0.35s 节流；2026-12-24，未提交 |
| 翻滚 | 独立 `PlayerRoll`：Space/左Shift 触发 3m/0.18s 位移、0.25s 无敌帧、0.9s 冷却（起手计），方向取输入或朝向，场地 Clamp 复用；`IsInvincible` 与跑分 `Invincible` 分离；2026-12-24，未提交 |
| 音效系统 | 10 个事件 × 3 版候选（`audio_gen.py`）→ 选定 A/A/B/A/B/C/C/B/A/A 接入 `SfxSystem` + 7 处调用点；Play 验证：选卡/开火/通关触发播放、Restart 停音、退出无脏场景；2026-12-26，未提交 |

## 参考（2026-12-17 讨论输入，来自截图原始想法）

1. EnemySpawner 大改：增加怪物种类
2. 三波各自独立 levelconfig：固定出怪种类与数量，仅随机出生地点
3. 强化 Player：添加翻滚；降射速 + 放大子弹贴图；平衡降射速后的怪物数值
4. 新怪：① 发射弹幕的敌兵 ② 大面积远程炮击 + 地面预警（只伤玩家） ③ 贯通激光环境弹幕（不可伤害、独立层级、Sans 式演出）
