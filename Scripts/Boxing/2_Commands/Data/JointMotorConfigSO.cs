using UnityEngine;

namespace Boxing.Data
{
    /// <summary>
    /// 关节马达配置 ScriptableObject
    ///
    /// 【暂时未使用】物理驱动功能开发时启用
    ///
    /// 职责：存储关节驱动的物理参数，用于配置 Ragdoll Animator 2 插件的关节驱动参数。
    /// 定义动作执行时，各个关节需要施加多大的驱动力（MotorForce）来驱动角色执行动作。
    ///
    /// 架构说明：
    /// - 关节驱动功能已由 Ragdoll Animator 2 插件内置提供，无需独立的 JointMotorDriver 脚本
    /// - 此配置用于设置插件的 MusclesPower、SpringsValue、DampingValue 等参数
    /// - HybridAnimationPhysicsController 会根据此配置调用插件的 User_UpdateJointsPlayParameters()
    ///
    /// 这是物理驱动系统的配置数据，与 DynamicCollisionEvaluatorConfigSO（碰撞评估配置）完全不同：
    /// - JointMotorConfigSO：用于"主动驱动"（我出拳时，关节需要多大的力）
    /// - DynamicCollisionEvaluatorConfigSO：用于"被动评估"（我被撞时，多少力算伤害）
    /// </summary>
    [CreateAssetMenu(fileName = "NewJointMotorConfig", menuName = "Boxing/JointMotorConfig")]
    public class JointMotorConfigSO : ScriptableObject
    {
        [Header("关节驱动力配置")]
        [Tooltip("基础驱动力值（用于驱动关节执行动作）")]
        public float MotorForce = 1000f;
        
        [Tooltip("驱动力曲线（随时间变化的驱动力强度）")]
        public AnimationCurve MotorForceCurve;
        
        [Tooltip("关节弹簧强度（用于保持目标姿态）")]
        public float SpringValue = 1500f;
        
        [Tooltip("关节阻尼值（用于平滑运动）")]
        public float DampingValue = 40f;
        
        [Header("关节目标配置")]
        [Tooltip("是否启用关节驱动")]
        public bool EnableMotor = true;
        
        [Tooltip("关节驱动的最大速度限制")]
        public float MaxMotorVelocity = 10f;
        
        /// <summary>
        /// 获取指定时间点的驱动力值
        /// </summary>
        /// <param name="normalizedTime">归一化时间（0-1）</param>
        /// <returns>驱动力值</returns>
        public float GetMotorForceAtTime(float normalizedTime)
        {
            if (MotorForceCurve != null && MotorForceCurve.keys.Length > 0)
            {
                return MotorForce * MotorForceCurve.Evaluate(normalizedTime);
            }
            return MotorForce;
        }
    }
}
