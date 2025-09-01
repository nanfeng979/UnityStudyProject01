# Camera2DFitTargets 组件文档

## 简单解释
这是一个智能2D相机系统，可以自动调整位置和缩放，确保多个目标对象始终保持在视野范围内。

## 详细功能说明

### 核心特性
- **多目标跟踪**：同时跟踪多个对象，计算最佳包围框
- **自适应缩放**：自动调整orthographicSize包含所有目标
- **平滑过渡**：位置和缩放都有独立的平滑参数
- **灵活更新时机**：支持Update/FixedUpdate/LateUpdate

### 主要参数
```csharp
public List<Transform> targets;  // 要包含的目标列表
public float padding = 2f;       // 边缘留白
public float minSize = 3f;       // 最小缩放值
public float maxSize = 0f;       // 最大缩放值(0表示无限制)
```

### 平滑控制
```csharp
public float moveSmoothTime = 0.2f;  // 移动平滑时间
public float zoomSmoothTime = 0.2f;  // 缩放平滑时间
```

### 高级选项
```csharp
public bool holdWhenNoTargets = true;  // 无目标时是否保持状态
public UpdatePhase updatePhase;  // 更新时机选择
```

## 代码结构
- `Step()`: 核心计算逻辑
- `GetValidTargets()`: 过滤有效目标
- 使用`Bounds`计算包围框
- 基于宽高比的自适应缩放

## 使用示例
```csharp
// 动态添加目标
camera2DFit.targets.Add(newTarget);

// 设置平滑参数
camera2DFit.moveSmoothTime = 0.5f;
```

## 最佳实践
1. **竞技游戏**：跟踪多个玩家角色
2. **策略游戏**：框选单位后自动调整视野
3. **调试工具**：动态添加调试标记点

## 注意事项
- 仅适用于正交相机(Orthographic)
- 目标z坐标不影响计算
- 建议使用LateUpdate更新模式