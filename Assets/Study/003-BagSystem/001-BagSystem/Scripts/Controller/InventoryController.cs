using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Game.Inventory.Model;
using Game.Inventory.View;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Game.Inventory.Controller
{
    /// <summary>
    /// 背包控制器：统一管理 Model 与 View，读取 JSON 与 Addressables，并进行绑定渲染。
    /// </summary>
    public class InventoryController : MonoBehaviour
    {
        [Header("View")]
        public InventoryView view;

        [Header("Config (StreamingAssets)")]
        public string itemsJsonPath = "Inventory/items.json";
        public string bagJsonPath = "Inventory/bag.json";

        [Header("Placeholders (Addressables Key)")]
        public string placeholderIconAddress = "Inventory/Placeholders/unknown";

        private ItemDatabase _itemDatabase = new ItemDatabase();
        private InventorySnapshot _snapshot = new InventorySnapshot();
        private readonly List<InventorySlotView> _slots = new List<InventorySlotView>();
        private readonly List<GameObject> _bgSlots = new List<GameObject>();
        private bool _isRendering = false;

        #region Unity
        private async void Start()
        {
            if (view == null)
            {
                Debug.LogError("InventoryController: view is not assigned.");
                return;
            }

            await InitializeAsync();
        }
        #endregion

        #region Init Flow
        public async Task InitializeAsync()
        {
            // 1) 读取 JSON
            var itemsRoot = await LoadItemsAsync();
            LoadSnapshot();

            // 2) 建索引与校验
            _itemDatabase.BuildIndex(itemsRoot?.items);
            ValidateSnapshot();

            // 3) 渲染
            await RenderAsync();
        }

        private async Task<ItemDatabase.Root> LoadItemsAsync()
        {
            try
            {
                var path = Path.Combine(Application.streamingAssetsPath, itemsJsonPath);
                if (!File.Exists(path))
                {
                    Debug.LogWarning($"InventoryController: items.json not found at {path}");
                    return null;
                }

                var json = await ReadAllTextAsync(path);
                var root = JsonUtility.FromJson<ItemDatabase.Root>(json);
                return root;
            }
            catch (Exception ex)
            {
                Debug.LogError($"LoadItemsAsync error: {ex}");
                return null;
            }
        }

        private void LoadSnapshot()
        {
            try
            {
                var path = Path.Combine(Application.streamingAssetsPath, bagJsonPath);
                if (!File.Exists(path))
                {
                    Debug.LogWarning($"InventoryController: bag.json not found at {path}, using defaults.");
                    _snapshot = new InventorySnapshot();
                    return;
                }

                var json = File.ReadAllText(path);
                _snapshot = JsonUtility.FromJson<InventorySnapshot>(json);
                if (_snapshot == null)
                {
                    _snapshot = new InventorySnapshot();
                }
                // 读取后按 index 归位
                NormalizeItemsByIndex();
            }
            catch (Exception ex)
            {
                Debug.LogError($"LoadSnapshot error: {ex}");
                _snapshot = new InventorySnapshot();
            }
        }

        private void ValidateSnapshot()
        {
            if (_snapshot == null)
            {
                _snapshot = new InventorySnapshot();
            }

            if (_snapshot.grid == null)
            {
                _snapshot.grid = new InventorySnapshot.GridSize();
            }

            _snapshot.grid.rows = Math.Max(1, _snapshot.grid.rows);
            _snapshot.grid.columns = Math.Max(1, _snapshot.grid.columns);

            int capacity = _snapshot.grid.rows * _snapshot.grid.columns;
            if (_snapshot.items == null)
            {
                _snapshot.items = new List<BagItem>();
            }

            // 固定长度：用 null 填充到容量长度，便于按 index 操作
            while (_snapshot.items.Count < capacity) _snapshot.items.Add(null);
            if (_snapshot.items.Count > capacity) _snapshot.items.RemoveRange(capacity, _snapshot.items.Count - capacity);

            // 数量与叠堆校验（跳过空位）
            for (int i = 0; i < _snapshot.items.Count; i++)
            {
                var bi = _snapshot.items[i];
                if (bi == null) continue;
                // 确保索引与位置一致
                bi.index = i;
                if (bi.quantity < 1) bi.quantity = 1;

                if (_itemDatabase.TryGet(bi.itemId, out var data))
                {
                    int maxStack = Math.Max(1, data.maxStack <= 0 ? 99 : data.maxStack);
                    if (bi.quantity > maxStack)
                    {
                        Debug.LogWarning($"InventoryController: quantity {bi.quantity} > maxStack {maxStack} for {bi.itemId}, clamped.");
                        bi.quantity = maxStack;
                    }
                }
                else if (!string.IsNullOrEmpty(bi.itemId))
                {
                    Debug.LogWarning($"InventoryController: unknown itemId '{bi.itemId}', will render placeholder.");
                }
            }
        }

        /// <summary>
        /// 将 items 列表重排为以 index 为主的固定长度布局；越界的丢弃并告警。
        /// </summary>
        private void NormalizeItemsByIndex()
        {
            if (_snapshot.items == null) return;
            int capacity = Math.Max(1, _snapshot.grid?.rows ?? 1) * Math.Max(1, _snapshot.grid?.columns ?? 1);
            var arranged = new List<BagItem>(capacity);
            for (int i = 0; i < capacity; i++) arranged.Add(null);

            foreach (var bi in _snapshot.items)
            {
                if (bi == null) continue;
                if (bi.index < 0 || bi.index >= capacity)
                {
                    Debug.LogWarning($"NormalizeItemsByIndex: item '{bi.itemId}' index {bi.index} out of capacity {capacity}, dropped.");
                    continue;
                }
                if (arranged[bi.index] != null)
                {
                    Debug.LogWarning($"NormalizeItemsByIndex: duplicate index {bi.index}, keeping first and dropping later item '{bi.itemId}'.");
                    continue;
                }
                arranged[bi.index] = bi;
            }

            _snapshot.items = arranged;
        }

        private async Task RenderAsync()
        {
            if (_isRendering) return;
            _isRendering = true;
            ClearSlots();
            int capacity = _snapshot.grid.rows * _snapshot.grid.columns;
            EnsureBackgroundCount(capacity);
            EnsureSlotCount(capacity);

            for (int i = 0; i < capacity; i++)
            {
                var slot = _slots[i];
                BagItem bi = (i < _snapshot.items.Count) ? _snapshot.items[i] : null;
                if (bi != null)
                {
                    var iconHandle = await LoadIconHandleAsync(bi.itemId);
                    ApplySlot(slot, iconHandle, bi.quantity);
                }
                else
                {
                    ApplySlot(slot, null, 0);
                }
            }
            _isRendering = false;
        }

        private void ClearSlots()
        {
            foreach (var s in _slots)
            {
                if (s != null) Destroy(s.gameObject);
            }
            _slots.Clear();
            foreach (var b in _bgSlots)
            {
                if (b != null) Destroy(b);
            }
            _bgSlots.Clear();
        }

        private void EnsureSlotCount(int capacity)
        {
            if (view == null || view.slotPrefab == null || view.slotsRoot == null)
            {
                Debug.LogError("InventoryController: view/slotPrefab/slotsRoot not assigned.");
                return;
            }

            for (int i = 0; i < capacity; i++)
            {
                var slot = Instantiate(view.slotPrefab, view.slotsRoot);
                slot.Bind(i, this);
                _slots.Add(slot);
            }
        }

        private void EnsureBackgroundCount(int capacity)
        {
            if (view == null || view.backgroundPrefab == null || view.backgroundRoot == null)
            {
                // 背景为可选项，未配置则直接跳过
                return;
            }

            // 确保背景根节点在层级上位于 slotsRoot 之前（背后）
            if (view.backgroundRoot.transform.GetSiblingIndex() > view.slotsRoot.transform.GetSiblingIndex())
            {
                view.backgroundRoot.SetSiblingIndex(view.slotsRoot.GetSiblingIndex());
            }

            for (int i = 0; i < capacity; i++)
            {
                var bg = Instantiate(view.backgroundPrefab, view.backgroundRoot);
                // 禁用背景的射线阻挡，避免拦截 OnDrop
                var img = bg.GetComponent<UnityEngine.UI.Image>();
                if (img != null) img.raycastTarget = false;
                _bgSlots.Add(bg);
            }
        }

        private async Task<AsyncOperationHandle<Sprite>?> LoadIconHandleAsync(string itemId)
        {
            string address = null;
            if (_itemDatabase.TryGet(itemId, out var data))
            {
                address = data.iconAddress;
            }

            if (string.IsNullOrEmpty(address))
            {
                if (!string.IsNullOrEmpty(placeholderIconAddress))
                {
                    var ph = Addressables.LoadAssetAsync<Sprite>(placeholderIconAddress);
                    await ph.Task;
                    if (ph.Status == AsyncOperationStatus.Succeeded)
                    {
                        return ph;
                    }
                }

                return null;
            }

            var handle = Addressables.LoadAssetAsync<Sprite>(address);
            await handle.Task;
            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                return handle;
            }
            else
            {
                Debug.LogWarning($"InventoryController: failed to load icon at '{address}', using placeholder.");
                if (!string.IsNullOrEmpty(placeholderIconAddress))
                {
                    var ph = Addressables.LoadAssetAsync<Sprite>(placeholderIconAddress);
                    await ph.Task;
                    if (ph.Status == AsyncOperationStatus.Succeeded)
                        return ph;
                }
                return null;
            }
        }

        private void ApplySlot(InventorySlotView slot, AsyncOperationHandle<Sprite>? iconHandle, int quantity)
        {
            if (slot == null) return;
            if (slot.icon != null)
            {
                slot.icon.sprite = iconHandle.HasValue ? iconHandle.Value.Result : null;
                slot.icon.enabled = slot.icon.sprite != null;
            }
            slot.SetCount(quantity);
        }

        private static async Task<string> ReadAllTextAsync(string path)
        {
            using (var reader = File.OpenText(path))
            {
                return await reader.ReadToEndAsync();
            }
        }

        #endregion

        #region Public API (Testing)
        /// <summary>
        /// 重新从 JSON 读取并刷新视图。
        /// 适合在改动 StreamingAssets 后进行一次整体刷新。
        /// </summary>
        public async void ReloadFromJsonAndRefresh()
        {
            try
            {
                var itemsRoot = await LoadItemsAsync();
                LoadSnapshot();
                _itemDatabase.BuildIndex(itemsRoot?.items);
                ValidateSnapshot();
                await RenderAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"ReloadFromJsonAndRefresh error: {ex}");
            }
        }

        /// <summary>
        /// 在现有内存数据基础上重新校验并刷新渲染。
        /// </summary>
        public async void RefreshView()
        {
            try
            {
                ValidateSnapshot();
                await RenderAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"RefreshView error: {ex}");
            }
        }

        /// <summary>
        /// 设置网格尺寸（行与列）。
        /// </summary>
        public void SetGridSize(int rows, int columns)
        {
            _snapshot.grid.rows = Math.Max(1, rows);
            _snapshot.grid.columns = Math.Max(1, columns);
        }

        /// <summary>
        /// 尝试添加一个条目（追加到末尾）。超容量将返回 false 并发出警告。
        /// </summary>
        public bool TryAddItem(string itemId, int quantity)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            if (quantity < 1) quantity = 1;

            int capacity = Math.Max(1, _snapshot.grid.rows) * Math.Max(1, _snapshot.grid.columns);
            if (_snapshot.items == null)
            {
                _snapshot.items = new List<BagItem>();
            }

            // 获取该道具的最大叠堆
            int maxStack = 99;
            if (_itemDatabase.TryGet(itemId, out var data) && data != null)
            {
                maxStack = Math.Max(1, data.maxStack <= 0 ? 99 : data.maxStack);
            }

            bool changed = false;
            int remaining = quantity;

            // 1) 优先堆叠到已有同类未满堆的条目
            for (int i = 0; i < _snapshot.items.Count && remaining > 0; i++)
            {
                var entry = _snapshot.items[i];
                if (entry == null || !string.Equals(entry.itemId, itemId, StringComparison.Ordinal))
                    continue;

                if (entry.quantity < maxStack)
                {
                    int canStack = maxStack - entry.quantity;
                    int toAdd = Mathf.Min(canStack, remaining);
                    entry.quantity += toAdd;
                    remaining -= toAdd;
                    changed = changed || toAdd > 0;
                }
            }

            // 2) 若仍有剩余，尝试创建新堆（受容量限制）
            while (remaining > 0)
            {
                if (_snapshot.items.Count >= capacity)
                {
                    Debug.LogWarning($"InventoryController: capacity full, cannot add remaining={remaining} of '{itemId}'.");
                    break;
                }

                int toAdd = Mathf.Min(maxStack, remaining);
                _snapshot.items.Add(new BagItem { itemId = itemId, quantity = toAdd });
                remaining -= toAdd;
                changed = true;
            }

            return changed;
        }

        /// <summary>
        /// 设置指定索引条目的数量。
        /// </summary>
        public bool TrySetItemQuantityAt(int index, int quantity)
        {
            if (_snapshot.items == null) return false;
            if (index < 0 || index >= _snapshot.items.Count) return false;
            if (quantity < 1) quantity = 1;

            var bi = _snapshot.items[index];
            if (bi == null) return false;
            bi.quantity = quantity;
            return true;
        }

        /// <summary>
        /// 移除指定索引的条目。
        /// </summary>
        public bool TryRemoveItemAt(int index)
        {
            if (_snapshot.items == null) return false;
            if (index < 0 || index >= _snapshot.items.Count) return false;
            _snapshot.items.RemoveAt(index);
            return true;
        }

        /// <summary>
        /// 清空所有条目。
        /// </summary>
        public void ClearAllItems()
        {
            _snapshot.items?.Clear();
        }

        /// <summary>
        /// 指定索引是否有条目（边界与空引用检测）。
        /// </summary>
        public bool HasItemAt(int index)
        {
            if (_snapshot.items == null) return false;
            if (index < 0 || index >= _snapshot.items.Count) return false;
            return _snapshot.items[index] != null;
        }

        /// <summary>
        /// 交换两个索引的条目（支持空位与越界保护）。
        /// 成功后刷新视图。
        /// </summary>
        public void TrySwapSlots(int indexA, int indexB)
        {
            if (_snapshot.items == null) return;
            if (indexA == indexB) return;
            int capacity = Math.Max(1, _snapshot.grid.rows) * Math.Max(1, _snapshot.grid.columns);
            if (indexA < 0 || indexA >= capacity || indexB < 0 || indexB >= capacity)
            {
                Debug.LogWarning($"InventoryController: swap out of capacity range A={indexA}, B={indexB}, capacity={capacity}");
                return;
            }

            // 确保列表长度与容量一致（不足的填充空位，避免越界）
            while (_snapshot.items.Count < capacity)
            {
                _snapshot.items.Add(null);
            }

            var tmp = _snapshot.items[indexA];
            _snapshot.items[indexA] = _snapshot.items[indexB];
            _snapshot.items[indexB] = tmp;
            // 同步索引
            if (_snapshot.items[indexA] != null) _snapshot.items[indexA].index = indexA;
            if (_snapshot.items[indexB] != null) _snapshot.items[indexB].index = indexB;

            RefreshView();
        }

        /// <summary>
        /// 模拟“关闭背包”：把当前快照写回 StreamingAssets 的 bag.json（覆盖）。
        /// </summary>
        public void SaveSnapshotToJson()
        {
            try
            {
                // 写出时仅输出非空项（更紧凑）
                var export = new InventorySnapshot
                {
                    grid = _snapshot.grid,
                    items = new List<BagItem>()
                };
                for (int i = 0; i < _snapshot.items.Count; i++)
                {
                    var bi = _snapshot.items[i];
                    if (bi == null) continue;
                    bi.index = i; // 确保 index 一致
                    export.items.Add(bi);
                }

                var json = JsonUtility.ToJson(export, true);
                var path = Path.Combine(Application.streamingAssetsPath, bagJsonPath);
                File.WriteAllText(path, json);
                Debug.Log($"InventoryController: snapshot saved to {path}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"SaveSnapshotToJson error: {ex}");
            }
        }
        #endregion
    }
}
