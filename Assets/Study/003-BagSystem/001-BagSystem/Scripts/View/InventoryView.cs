using UnityEngine;
using UnityEngine.UI;

namespace Game.Inventory.View
{
    /// <summary>
    /// 背包视图容器：持有 GridLayoutGroup 与 Slot 预制引用。
    /// </summary>
    public class InventoryView : MonoBehaviour
    {
        [Header("Grid")]
        public GridLayoutGroup gridLayout;

        [Header("Prefabs")]
        public InventorySlotView slotPrefab;

        [Header("Container")]
        public RectTransform slotsRoot;
    }
}
