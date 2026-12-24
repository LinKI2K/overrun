using UnityEngine;

namespace Overrun
{
    [CreateAssetMenu(menuName = "Overrun/Enemy Config", fileName = "EnemyConfig")]
    public class EnemyConfig : ScriptableObject
    {
        public string id = "enemy_basic";
        public float speed = 1.6f;
        public float maxHp = 10f;
        public float touchDps = 12f;

        [Header("接触判定")]
        [Tooltip("敌人单侧受击圈半径（米）；实际接触距离 = 本值 + 玩家 hitRadius。按视觉身体宽的约 80% 收缩，视觉略大于判定，对玩家友好。")]
        public float contactRadius = 1.05f;

        [Header("分离力")]
        public float separationRadius = 0.6f;
        public float separationStrength = 2.5f;
    }
}
