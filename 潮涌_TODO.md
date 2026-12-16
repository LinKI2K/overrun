# TODO · 潮涌（OVERRUN）项目

> 最后更新：2026-12-16 11:12

## 已完成（2026-12-16）

**新 UI 图标已落地到 Unity 项目**，素材源在 `F:\桌面\OVERRUN\`，缩放后副本在 `Assets/Art/UI/`：

| 类别 | 落地内容 | 状态 |
|---|---|---|
| 卡片图标 ×12 | 缩到 64×64（最近邻）→ `CardConfig.icon` → 卡槽 `IconImage` 叠加 | ✅ |
| 结算面板 ×1 | 缩到 620×420 → `ResultPanel` 背景；补了 `ResultText` 接线 | ✅ |
| HUD 图标 ×2 | 缩到 24×24（最近邻）→ 血条旁 + 计时器旁，显示尺寸 48×48 | ✅ |

落地细节：
1. 效果图先给 Link 审过，确认采用推荐版：计时图标先裁透明边再缩到 24×24，其余严格最近邻
2. 导入设置：Sprite (2D and UI) + Point + 无压缩 + 无 Mip Map，Standalone / WebGL 平台也设为无压缩
3. 卡槽外框保留品质自动切图（CardSlotView 的 C/B/A/S Frame 字段），图标只叠在框内上部，不覆盖外框
4. 12 张 CardConfig 资产已写入 icon 引用；`Main.unity` 已保存
5. 未 commit / 未 push

## 之前遗留

- [ ] `磨刀` 卡图标上半部分有个带骷髅的齿轮装饰，观感偏怪，不满意可重新生成
- [ ] P5 打磨：伤害数字、受击反馈、音效、首局引导
- [ ] 性能回归：2000 敌档跑一次
- [ ] Main 场景相机跟随 + 卡片 UI 相关改动未 commit（`Enemy.cs`/`Bullet.cs` 守卫修复、`Enemy_Basic.speed=1.6`、README 清理、波次清场这些也未提交）
- [ ] 收尾：录屏、README 补全、仓库转公开
