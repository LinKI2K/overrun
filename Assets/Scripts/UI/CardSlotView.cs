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
        [SerializeField] Text keyText;
        [SerializeField] Image borderImage;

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
            if (keyText != null) keyText.text = "按 " + (index + 1) + " 选择";
            if (borderImage != null) borderImage.color = WaveDirector.RarityColor(card.rarity);
        }

        public void Click()
        {
            Clicked?.Invoke(Index);
        }
    }
}
