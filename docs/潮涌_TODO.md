# TODO · 潮涌（OVERRUN）项目

> 最后更新：2026-12-17 15:45
> 最新提交：`80d959c 制作了三个UI动画`（已 push 到 `origin/main`）
> 远程：`https://github.com/LinKI2K/overrun`

## 下一步（按优先级）

1. **P5 手感打磨**：伤害数字 → 受击反馈（含屏幕反馈）→ 音效 → 首局引导。前两个对体感提升最直接，目前都还没做。
2. **2000 敌档性能回归**：跑 BenchmarkRunner，重点看 GC 列是否归零（采样循环的 `string.Format` 已移走，未验证）。
3. **收尾**：录屏、README 补全「完整游戏」章节、仓库转公开、简历加一条玩法闭环。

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

## 待办细节

- [ ] P5：伤害数字
- [ ] P5：受击反馈（含屏幕反馈）
- [ ] P5：音效
- [ ] P5：首局引导
- [ ] 2000 敌档 BenchmarkRunner 回归，确认 GC 列归零
- [ ] 可选：`磨刀` 卡图标上半部分骷髅齿轮装饰观感偏怪，不满意可重生成
- [ ] 收尾：录屏、README 补「完整游戏」章节、仓库转公开、简历加一条玩法闭环
