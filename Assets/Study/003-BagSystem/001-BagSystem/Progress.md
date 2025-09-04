# 背包系统开发进度

- 2025-09-04
  - 新增需求文档：`BagSystem_Requirements.md`
  - 建立目录结构（Scripts/Model|View|Controller，Prefabs，AddressableAssets，StreamingAssets）
  - 新增脚手架代码：Model（ItemData/BagItem/InventorySnapshot/ItemDatabase）、View（InventoryView/InventorySlotView）、Controller（InventoryController）
  - 新增示例 JSON：`StreamingAssets/Inventory/items.json`、`StreamingAssets/Inventory/bag.json`
  - 待办：
    - 制作 UGUI 预制体：InventoryView、Slot（金色描边、深色背景，数量文本）
    - 为占位图与示例图标设置 Addressables Key（如：Inventory/Placeholders/unknown、Inventory/Icons/*）
    - 在测试场景中挂载 InventoryController 与 InventoryView，连线引用
    - 验收：运行时能看到 4x5 网格、图标与数量，日志符合预期
