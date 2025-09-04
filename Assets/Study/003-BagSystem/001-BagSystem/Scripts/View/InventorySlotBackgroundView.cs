using UnityEngine;
using UnityEngine.UI;

namespace Game.Inventory.View
{
    /// <summary>
    /// 背景格子视图（仅视觉，不含数据）。
    /// </summary>
    public class InventorySlotBackgroundView : MonoBehaviour
    {
        [Header("Visuals")]
        public Image backgroundImage; // 可替换为九宫格金色边框
    }
}
