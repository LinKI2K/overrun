using UnityEngine;

namespace Overrun
{
    [CreateAssetMenu(menuName = "Overrun/Weapon Config", fileName = "WeaponConfig")]
    public class WeaponConfig : ScriptableObject
    {
        public string id = "weapon_basic";
        public float range = 7f;
        public float interval = 0.12f;
        public float bulletDamage = 6f;
        public float bulletSpeed = 14f;
    }
}
