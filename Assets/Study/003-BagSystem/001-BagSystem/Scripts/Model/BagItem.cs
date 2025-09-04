using System;

namespace Game.Inventory.Model
{
    /// <summary>
    /// 背包中的一个条目（itemId + 数量）。
    /// </summary>
    [Serializable]
    public class BagItem
    {
        public string itemId;
        public int quantity;
    }
}
