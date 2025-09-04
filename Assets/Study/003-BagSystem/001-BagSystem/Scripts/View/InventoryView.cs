using UnityEngine;
using UnityEngine.UI;

namespace Game.Inventory.View
{
    /// <summary>
    /// 背包视图容器：持有 GridLayoutGroup 与 Slot 预制引用。
    /// </summary>
    public class InventoryView : MonoBehaviour
    {
        [Header("Prefabs")]
        public InventorySlotView slotPrefab;

        [Header("Container")]
        public RectTransform slotsRoot;

        [Header("Per-Slot Background Grid")]
        public RectTransform backgroundRoot;           // 背景格子父节点（在层级上位于 slotsRoot 之前）
        public GameObject backgroundPrefab;            // 背景格子预制（仅视觉）
    }
}
