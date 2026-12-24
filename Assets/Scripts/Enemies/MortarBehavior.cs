using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 炮击兵行为：静止待机（不追玩家、不吃接触伤、不参与分离力），
    /// 周期性向玩家附近发起空袭。被击杀即随对象池归还而停止（出池 → ResetBehavior）。
    /// 参数独立于 EnemyConfig——config 只放数值，行为能力走独立组件（项目既定决策）。
    /// </summary>
    public class MortarBehavior : MonoBehaviour, IEnemyBehavior
    {
        [Header("空袭节奏")]
        [SerializeField] float firstStrikeDelay = 2f;    // 落地后首发延迟
        [SerializeField] float strikeInterval = 3.5f;    // 两轮空袭间隔
        [SerializeField] float strikeDamage = 20f;       // 单次爆炸伤害
        [SerializeField] float maxOffset = 1f;           // 落点随机偏移上限（米）

        float _timer;

        /// <summary>实际生效的空袭间隔：config 里的 strikeInterval > 0 时以 config 为准。</summary>
        public float EffectiveInterval(Enemy enemy)
        {
            var cfg = enemy != null ? enemy.Config : null;
            return cfg != null && cfg.strikeInterval > 0f ? cfg.strikeInterval : strikeInterval;
        }

        public bool Tick(Enemy enemy, float deltaTime)
        {
            float interval = EffectiveInterval(enemy);
            _timer -= deltaTime;

            if (_timer <= 0f && AirStrikeSystem.I != null &&
                GameManager.I != null && !GameManager.I.IsOver)
            {
                var player = GameManager.I.Player;
                if (player != null)
                {
                    // 落点 = 玩家当前时刻位置 + 随机偏移；clamp 回场地由空袭侧/玩家 clamp 兜底
                    Vector2 offset = Random.insideUnitCircle * maxOffset;
                    var target = player.transform.position + new Vector3(offset.x, offset.y, 0f);
                    AirStrikeSystem.I.SpawnStrike(target, strikeDamage);
                }
                _timer = interval;
            }
            return true;   // 已接管，跳过默认追击/接触/分离
        }

        public void ResetBehavior()
        {
            _timer = firstStrikeDelay;
        }
    }
}
