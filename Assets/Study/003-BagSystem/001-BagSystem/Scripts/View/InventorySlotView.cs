using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Game.Inventory.Controller;

namespace Game.Inventory.View
{
    /// <summary>
    /// 单个格子显示：图标与数量文本。背景由 InventoryView 统一渲染。
    /// 支持拖拽交换：View -> Controller -> Model -> Controller -> View。
    /// </summary>
    public class InventorySlotView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        [Header("Visuals")]
        public Image icon;
        public Text countText; // 首版使用 Text，后续可替换 TextMeshProUGUI

        [Header("Runtime Bindings")]
        public int slotIndex;                         // 该格子在网格中的序号（行优先）
        public InventoryController controller;        // 控制器引用

        private CanvasGroup _canvasGroup;             // 拖拽时禁用射线阻挡
        private Image _raycastCatcher;                // 透明射线接收器（保证空格可接收 OnDrop）

        public void SetCount(int quantity)
        {
            if (countText != null)
            {
                countText.text = quantity > 1 ? quantity.ToString() : string.Empty;
            }
        }

        public void Bind(int index, InventoryController ctrl)
        {
            slotIndex = index;
            controller = ctrl;
        }

        #region Drag & Drop
        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
            {
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            // 保证空格也能接收 OnDrop：在本节点挂一个透明 Image 作为射线接收器
            _raycastCatcher = GetComponent<Image>();
            if (_raycastCatcher == null)
            {
                _raycastCatcher = gameObject.AddComponent<Image>();
            }
            _raycastCatcher.color = new Color(0, 0, 0, 0); // 完全透明
            _raycastCatcher.raycastTarget = true;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (controller == null) return;
            // 空格子不允许拖拽
            if (!controller.HasItemAt(slotIndex)) return;

            _canvasGroup.blocksRaycasts = false; // 让下层目标能接收到 OnDrop
            _canvasGroup.alpha = 0.7f;
        }

        public void OnDrag(PointerEventData eventData)
        {
            // MVP 阶段：不做拖影或跟随，仅提供交换逻辑
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.alpha = 1f;
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (controller == null) return;
            var sourceObj = eventData.pointerDrag;
            if (sourceObj == null) return;

            var sourceSlot = sourceObj.GetComponent<InventorySlotView>();
            if (sourceSlot == null) return;

            if (sourceSlot.slotIndex == slotIndex) return;

            controller.TrySwapSlots(sourceSlot.slotIndex, slotIndex);
        }
        #endregion
    }
}
