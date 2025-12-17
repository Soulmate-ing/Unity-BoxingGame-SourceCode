using UnityEngine;

namespace Boxing.Data
{
    /// <summary>
    /// 常量覆盖配置 ScriptableObject
    /// 
    /// 职责：允许在编辑器中覆盖脚本中的常量值，实现运行时参数调整。
    /// 
    /// 使用场景：
    /// - 需要频繁调整的常量值（如物理参数、AI参数等）
    /// - 不同场景或不同角色需要不同的常量值
    /// - 测试和调试时需要快速调整参数
    /// 
    /// 注意：此配置仅用于编辑器中的参数调整，不会修改源代码中的常量定义。
    /// </summary>
    [CreateAssetMenu(fileName = "ConstantOverrideConfig", menuName = "Boxing/Constant Override Config")]
    public class ConstantOverrideConfigSO : ScriptableObject
    {
        [Header("物理系统常量")]
        [Tooltip("面向敌人的角度容忍值（度）。角色朝向与敌人方向的夹角超过此值时，会旋转面向敌人")]
        public float faceOpponentAngleTolerance = 10f;

        [Tooltip("Idle 状态的肌肉力量（保持呼吸感）")]
        [Range(0f, 1f)]
        public float idleMusclesPower = 0.9f;

        [Tooltip("默认曲线的峰值保持比例（前 90% 保持最大值）")]
        [Range(0f, 1f)]
        public float defaultCurvePeakRatio = 0.9f;

        [Tooltip("默认曲线的最大值")]
        [Range(0f, 2f)]
        public float defaultCurveMaxValue = 1.0f;

        [Tooltip("默认曲线的结束值（动作结束时的肌肉力量）")]
        [Range(0f, 1f)]
        public float defaultCurveEndValue = 0.3f;

        [Header("碰撞系统常量")]
        [Tooltip("物理逃逸的冲量阈值（超过此值触发临时卸力）")]
        public float physicalEscapeImpulseThreshold = 20f;

        [Tooltip("临时卸力的 MusclesPower 值（模拟受阻卸力）")]
        [Range(0f, 1f)]
        public float temporaryLimpMusclesPower = 0.1f;

        [Tooltip("临时卸力持续时间（秒）")]
        [Range(0f, 1f)]
        public float temporaryLimpDuration = 0.2f;

        [Header("受击反馈系统常量")]
        [Tooltip("手臂最小倍率（极软，可以让手臂被打得像鞭子一样甩出去）")]
        [Range(0f, 1f)]
        public float armMinMultiplier = 0.05f;

        [Tooltip("头部最小倍率（保留支撑，防止断头现象）")]
        [Range(0f, 1f)]
        public float headMinMultiplier = 0.2f;

        [Tooltip("躯干最小倍率（必须硬一点，否则会跪下）")]
        [Range(0f, 1f)]
        public float coreMinMultiplier = 0.6f;

        [Tooltip("腿部最小倍率（建议不处理，或保持高倍率）")]
        [Range(0f, 1f)]
        public float legMinMultiplier = 0.8f;

        [Header("移动系统常量")]
        [Tooltip("移动命令的最小分离距离覆盖值（米）。如果设置，将覆盖 MoveCommand 中的默认值")]
        public float moveCommandMinSeparationDistance = 0.5f;

        [Header("其他常量")]
        [Tooltip("是否启用常量覆盖。如果为 false，将使用源代码中的常量值")]
        public bool enableOverride = true;
    }
}



