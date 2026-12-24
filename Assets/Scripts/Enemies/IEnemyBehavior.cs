namespace Overrun
{
    /// <summary>
    /// 敌人行为覆盖接口（策略模式）。
    /// prefab 上挂一个实现本接口的组件，Enemy.Tick 就会把控制权交给它：
    /// 返回 true = 本 Tick 已接管（跳过默认的追玩家/接触伤害/分离力）。
    /// 典型用途：炮击兵（静止待机 + 周期空袭）。基础怪不挂此组件，主路径零开销。
    /// </summary>
    public interface IEnemyBehavior
    {
        /// <summary>由 Enemy.Tick 驱动（时间片轮转），deltaTime 为该敌人本片的累积时间。</summary>
        bool Tick(Enemy enemy, float deltaTime);

        /// <summary>出池/启用时重置内部状态（防上一局的计时残留）。</summary>
        void ResetBehavior();
    }
}
