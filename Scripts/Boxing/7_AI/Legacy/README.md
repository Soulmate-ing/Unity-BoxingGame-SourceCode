# Legacy AI 文件

此文件夹存放已废弃或未完成的 AI 相关文件。

## 文件说明

### AIController.cs
- **状态**: 已废弃
- **原因**: 所有逻辑都被注释掉，未完成实现
- **替代方案**: 使用 `AICharacterController.cs`（位于 `Assets/Scripts/Boxing/4_Character/`）

### RandomAIStrategy.cs
- **状态**: 占位符实现
- **原因**: `Decide()` 方法永远返回 null，未完成实现
- **说明**: 可作为测试/备用策略保留，但当前项目使用 `UtilityAIStrategy`

## 当前架构

- **AICharacterController**: 位于 `Assets/Scripts/Boxing/4_Character/AICharacterController.cs`，完整的 AI 角色控制器
- **UtilityAIStrategy**: 位于 `Assets/Scripts/Boxing/7_AI/UtilityAIStrategy.cs`，当前使用的 AI 策略
- **IAIStrategy**: 位于 `Assets/Scripts/Boxing/7_AI/IAIStrategy.cs`，AI 策略接口
