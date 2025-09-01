# Camera2DFollow 组件文档

## 简单解释
这是一个灵活的2D摄像头跟随系统，可以平滑跟踪玩家角色。提供5种跟踪模式，适合不同游戏场景需求。

## 详细功能说明

### 跟踪模式
```csharp
public enum FollowMode {
    None,       // 不跟踪
    Simple,     // 直接跟踪
    Lerp,       // 线性插值平滑
    Smoothing,  // 阻尼平滑
    DeadZone    // 死区跟踪
}
```

### 核心参数
- **target**: 要跟踪的玩家对象
- **followMode**: 当前跟踪模式
- **cameraOffset**: 相机相对于目标的偏移量
- **followX/Y**: 是否在对应轴上跟踪

### 模式特有参数
1. **Lerp模式**:
   - `lerpSpeed`: 插值速度(0.1-10)
   
2. **Smoothing模式**:
   - `smoothingSpeed`: 平滑速度(0.1-10)
   - `smoothingOffset`: 平滑偏移量

3. **DeadZone模式**:
   - `deadZoneSize`: 死区大小
   - `deadZoneOffset`: 死区偏移量

## 代码结构
- `LateUpdate()`: 每帧最后执行跟踪逻辑
- `GetTargetPosition()`: 计算目标位置(含偏移)
- 各模式对应的跟踪方法

## 使用建议
- 平台游戏: DeadZone模式
- 动作游戏: Smoothing模式 
- 需要精确控制: Simple模式
- 调试: 在Scene视图查看死区范围(黄色线框)