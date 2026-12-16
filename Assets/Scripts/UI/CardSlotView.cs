using UnityEngine;
using UnityEngine.UI;

namespace Overrun
{
    /// <summary>
    /// 单张补给卡的 UGUI 视图。只负责显示数据和上报点击，不做布局计算。
    /// </summary>
    public class CardSlotView : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] Text titleText;
        [SerializeField] Text descText;
        [SerializeField] Image borderImage;
        [SerializeField] Image iconImage;

        [Header("品质卡框")]
        [SerializeField] Sprite cFrame;
        [SerializeField] Sprite bFrame;
        [SerializeField] Sprite aFrame;
        [SerializeField] Sprite sFrame;

        public int Index { get; private set; }

        public event System.Action<int> Clicked;

        public void SetData(CardConfig card, int index)
        {
            Index = index;

            if (card == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);

            if (titleText != null) titleText.text = card.title;
            if (descText != null) descText.text = card.description;
            if (borderImage != null)
            {
                borderImage.sprite = GetFrameSprite(card.rarity);
                borderImage.color = Color.white;
            }

            if (iconImage != null)
            {
                iconImage.sprite = card.icon;
                iconImage.color = Color.white;
                iconImage.enabled = card.icon != null;
            }
        }

        Sprite GetFrameSprite(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.S: return sFrame;
                case CardRarity.A: return aFrame;
                case CardRarity.B: return bFrame;
                default: return cFrame;
            }
        }

        public void Click()
        {
            Clicked?.Invoke(Index);
        }
    }
}
