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

        [Header("分离力")]
        public float separationRadius = 0.6f;
        public float separationStrength = 2.5f;
    }
}
