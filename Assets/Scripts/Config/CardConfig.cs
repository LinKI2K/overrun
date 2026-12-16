using UnityEngine;

namespace Overrun
{
    public enum CardRarity
    {
        C = 0,
        B = 1,
        A = 2,
        S = 3
    }

    /// <summary>
    /// 战前补给卡。品质由上一波评级决定，品质只影响「能抽到哪一档卡」，
    /// 不直接告诉玩家分数——玩家只从卡框颜色感知这波打得怎么样。
    /// 数值全是乘算/加算修正，作用在组件的运行期字段上，不动原始配置资产。
    /// </summary>
    [CreateAssetMenu(menuName = "Overrun/Card Config", fileName = "Card_")]
    public class CardConfig : ScriptableObject
    {
        public string id = "card_new";
        public string title = "新卡";
        [TextArea] public string description = "";
        public CardRarity rarity = CardRarity.C;

        [Tooltip("卡槽内叠加显示的 64×64 图标（Point / 无压缩 / 无 Mip Map）")]
        public Sprite icon;

        [Header("效果（1 表示不变）")]
        public float damageMul = 1f;
        public float fireRateMul = 1f;
        public float rangeMul = 1f;
        public float moveSpeedMul = 1f;

        [Tooltip("立即回复最大生命的比例，0 表示不回复")]
        public float healPercent = 0f;

        [Tooltip("同品质内抽卡权重")]
        public float weight = 1f;
    }
}
