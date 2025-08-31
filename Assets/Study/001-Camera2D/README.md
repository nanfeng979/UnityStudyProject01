# 2D摄像头跟随系统

这是一个灵活的2D摄像头跟随系统，支持三种不同的跟随模式，可以根据游戏需求选择合适的跟踪方式。

## 功能特性

### 1. None模式
- 完全不进行跟踪，摄像头保持当前位置
- 适合需要手动控制摄像头的场景

### 2. Simple简单跟踪模式
- 直接移动到目标位置，无任何平滑效果
- 立即响应，适合需要精确跟随的场景

### 3. Lerp平滑跟踪模式
- 使用 `Vector3.Lerp` 进行线性插值跟踪
- 可调节跟踪速度 (`lerpSpeed`)
- 平滑但可能有些延迟的跟踪效果

### 4. Smoothing平滑跟踪模式
- 使用 `Vector3.SmoothDamp` 进行平滑跟踪
- 可调节平滑速度 (`smoothingSpeed`)
- 支持偏移设置 (`smoothingOffset`)
- 更加流畅的跟踪效果

### 5. 死区跟踪模式
- 在指定区域内不跟踪，超出区域后才开始跟踪
- 可调节死区大小 (`deadZoneSize`)
- 可调节死区偏移 (`deadZoneOffset`)
- 适合需要精确控制跟踪时机的场景

## 安装和使用

### 基本设置
1. 将 `Camera2DFollow` 脚本附加到主摄像机上
2. 在Inspector中设置 `Target` 为玩家对象
3. 选择想要的跟踪模式

### 玩家控制器
1. 将 `SimplePlayerController` 脚本附加到玩家对象
2. 添加 `Rigidbody2D` 组件
3. 设置地面检测点和地面层

### UI控制 (可选)
1. 创建UI Canvas
2. 添加下拉菜单和滑块控件
3. 将 `CameraModeSwitcher` 脚本附加到Canvas或空对象
4. 连接对应的UI组件和摄像头引用

## 参数说明

### Camera2DFollow
- **Target**: 要跟踪的玩家对象
- **Follow Mode**: 跟踪模式选择
- **Lerp Speed**: Lerp模式的跟踪速度
- **Smoothing Speed**: Smoothing模式的平滑速度
- **Dead Zone Size**: 死区的大小 (X,Y)
- **Camera Offset**: 摄像头相对于目标的偏移
- **Follow X/Y**: 是否在对应轴上跟踪

### SimplePlayerController
- **Move Speed**: 移动速度
- **Jump Force**: 跳跃力度
- **Ground Check**: 地面检测点
- **Ground Layer**: 地面层设置

## 快捷键
- **0**: 切换到None模式（无跟踪）
- **1**: 切换到Simple模式（简单跟踪）
- **2**: 切换到Lerp模式
- **3**: 切换到Smoothing模式
- **4**: 切换到DeadZone模式

## 调试功能
在Scene视图中选择摄像头对象，可以查看死区范围的调试显示（黄色线框）。

## 使用建议

1. **平台游戏**: 使用死区模式，设置合适的死区大小
2. **动作游戏**: 使用Smoothing模式，获得流畅的跟踪效果
3. **休闲游戏**: 使用Lerp模式，简单易用

## 扩展功能

可以通过代码动态切换模式：
```csharp
camera2DFollow.SetFollowMode(Camera2DFollow.FollowMode.Lerp);
camera2DFollow.SetTarget(newTarget);
camera2DFollow.SetCameraOffset(new Vector2(2, 1));
```

## 注意事项

- 确保玩家对象有正确的碰撞器和刚体组件
- 根据游戏类型调整合适的跟踪参数
- 死区模式在Scene视图中可以看到调试范围�和刚体组件
- 根据游戏类型调整合适的跟踪参数
- 死区模式在Scene视图中可以看到调试范围