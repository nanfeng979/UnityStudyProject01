using System;
using System.Collections.Generic;

namespace Game.Inventory.Model
{
    /// <summary>
    /// 道具静态表（items.json）的容器与索引。
    /// </summary>
    [Serializable]
    public class ItemDatabase
    {
        [Serializable]
        public class Root
        {
            public List<ItemData> items = new List<ItemData>();
        }

        public Dictionary<string, ItemData> map = new Dictionary<string, ItemData>();

        public void BuildIndex(IEnumerable<ItemData> list)
        {
            map.Clear();
            if (list == null) return;
            foreach (var it in list)
            {
                if (string.IsNullOrEmpty(it?.itemId)) continue;
                if (!map.ContainsKey(it.itemId))
                {
                    map.Add(it.itemId, it);
                }
            }
        }

        public bool TryGet(string itemId, out ItemData data)
        {
            return map.TryGetValue(itemId, out data);
        }
    }
}
