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

            if (_snapshot.items.Count > capacity)
            {
                int overflow = _snapshot.items.Count - capacity;
                Debug.LogWarning($"InventoryController: items exceed capacity, truncating overflow={overflow}");
                _snapshot.items.RemoveRange(capacity, overflow);
            }

            // 数量与叠堆校验
            for (int i = 0; i < _snapshot.items.Count; i++)
            {
                var bi = _snapshot.items[i];
                if (bi == null) continue;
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
                else
                {
                    Debug.LogWarning($"InventoryController: unknown itemId '{bi.itemId}', will render placeholder.");
                }
            }
        }

        private async Task RenderAsync()
        {
            ClearSlots();
            int capacity = _snapshot.grid.rows * _snapshot.grid.columns;
            EnsureSlotCount(capacity);

            for (int i = 0; i < capacity; i++)
            {
                var slot = _slots[i];
                if (i < _snapshot.items.Count)
                {
                    var bi = _snapshot.items[i];
                    var iconHandle = await LoadIconHandleAsync(bi.itemId);
                    ApplySlot(slot, iconHandle, bi.quantity);
                }
                else
                {
                    ApplySlot(slot, null, 0);
                }
            }
        }

        private void ClearSlots()
        {
            foreach (var s in _slots)
            {
                if (s != null) Destroy(s.gameObject);
            }
            _slots.Clear();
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
                _slots.Add(slot);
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
    }
}
