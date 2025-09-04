using UnityEngine;
using UnityEngine.UI;

namespace Game.Inventory.View
{
    /// <summary>
    /// 单个格子显示：背景、图标、数量文本。
    /// </summary>
    public class InventorySlotView : MonoBehaviour
    {
        [Header("Visuals")]
        public Image background;
        public Image icon;
        public Text countText; // 首版使用 Text，后续可替换 TextMeshProUGUI

        public void SetCount(int quantity)
        {
            if (countText != null)
            {
                countText.text = quantity > 1 ? quantity.ToString() : string.Empty;
            }
        }
    }
}
