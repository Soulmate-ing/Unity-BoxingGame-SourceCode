using UnityEngine;

namespace Boxing.Data
{
    /// <summary>
    /// 动作配置 ScriptableObject
    /// 
    /// 职责：完全剥离动作的所有数值和时间关系，并将其集中存储在一个可调优的资产文件中。
    /// 动作的数值与时间线定义。存储特定动作（如左勾拳）的所有动画、物理、资源消耗和精细化调参数据。
    /// 它实现了动作逻辑（AttackState）与动作数据（ActionConfigSO）的完美解耦。
    /// </summary>
    [CreateAssetMenu(fileName = "NewActionConfig", menuName = "Boxing/ActionConfig")]
    public class ActionConfigSO : ScriptableObject
    {
        // =======================================================
        // A. 数据模型/提供的变量
        // =======================================================
        
        [Header("动画与时间线")]
        [Tooltip("对应要播放的动画片段名称")]
        public string AnimationName;
        
        [Tooltip("动作的预期总时长")]
        public float ActionDuration;
        
        [Tooltip("动作活跃阶段开始时间比例 (0.0 ~ 1.0)，例如 0.3 表示在动作进行到 30% 时进入活跃阶段")]
        [Range(0f, 1f)]
        public float ActiveStartRatio = 0.3f;
        
        [Tooltip("动作活跃阶段结束时间比例 (0.0 ~ 1.0)，例如 0.7 表示在动作进行到 70% 时结束活跃阶段")]
        [Range(0f, 1f)]
        public float ActiveEndRatio = 0.7f;
        
        [Tooltip("【已废弃】请使用 MusclePowerCurve 替代（基于 MusclesPower 的新方案）")]
        [System.Obsolete("请使用 MusclePowerCurve 替代（基于 MusclesPower 的新方案）")]
        public AnimationCurve PhysicsWeightCurve;
        
        [Header("肌肉力量配置（Muscle Power 方案）")]
        [Tooltip("定义动作执行期间的肌肉硬度变化曲线（0.0-1.0，建议默认：起手即 1.0，结束前快速下降）")]
        public AnimationCurve MusclePowerCurve;
        
        [Tooltip("肌肉力量倍率（用于某些强力攻击需要超过 100% 力量的情况，默认 1.0）")]
        [Range(0.5f, 2.0f)]
        public float MuscleMultiplier = 1.0f;
        
        [Header("动画过渡")]
        [Tooltip("进入此动作的过渡时间（秒）。从上一个动作切换到当前动作时的动画过渡时间")]
        [Range(0f, 1f)]
        public float EnterTransitionTime = 0.1f;
        
        [Tooltip("退出此动作的过渡时间（秒）。从此动作切换到下一个动作或回到待机状态时的动画过渡时间")]
        [Range(0f, 1f)]
        public float ExitTransitionTime = 0.1f;
        
        [Header("物理驱动配置（暂时未使用）")]
        [Tooltip("【暂时禁用】关节驱动配置。物理驱动功能开发时启用。")]
        public JointMotorConfigSO JointMotorProfile;
        
        [Tooltip("【已废弃】请使用 JointMotorProfile 替代（物理驱动功能开发时启用）")]
        [System.Obsolete("请使用 JointMotorProfile 替代（物理驱动功能开发时启用）")]
        public DynamicCollisionEvaluatorConfigSO TargetMotorProfile;

        [Header("资源与逻辑")]
        [Tooltip("执行此动作消耗的体力值")]
        public float StaminaCost;
        
        [Tooltip("动作执行后的冷却时间")]
        public float CooldownDuration;
        
        [Tooltip("定义该动作被其他动作打断的优先级")]
        public int InterruptPriority;

        [Header("碰撞与数值覆盖")]
        [Tooltip("伤害倍率（乘以物理计算的伤害值）。例如 1.5 表示造成 150% 的物理伤害，0.5 表示造成 50% 的物理伤害。默认 1.0 表示不改变物理伤害")]
        [Range(0.1f, 5.0f)]
        public float DamageMultiplier = 1.0f;
        
        [Tooltip("顿帧倍率（用于调节时间操控系统的顿帧时长）。例如 1.0 = 标准顿帧，2.0 = 双倍顿帧（终结技），0.2 = 极短顿帧（多段连打）。默认 1.0")]
        [Range(0.1f, 3.0f)]
        public float HitStopMultiplier = 1.0f;
        
        /// <summary>
        /// 【已废弃】请使用 DamageMultiplier 替代（作为伤害倍率）
        /// </summary>
        [System.Obsolete("请使用 DamageMultiplier 替代（作为伤害倍率，乘以物理计算的伤害值）")]
        [Tooltip("【已废弃】请使用 DamageMultiplier 替代")]
        public float BaseDamage;
        
        [Tooltip("覆盖全局配置的最大硬直时间")]
        public float MaxStunDurationOverride;

        [Header("====== 移动配置 (Phase II 新增) ======")]
        [Tooltip("标记此动作是否为移动指令")]
        public bool IsMovement = false;

        [Tooltip("移动方向向量 (相对于角色朝向)。例如 (0,0,1) 是前, (1,0,0) 是右")]
        public Vector3 MoveDirectionVector;

        [Tooltip("移动距离 (米)")]
        public float MoveDistance = 1.0f;
        
        [Tooltip("最小分离距离，用于防止贴脸。移动后与对手的距离不应小于此值")]
        public float MinSeparationDistance = 0.5f;

        [Header("====== AI 战术参数 (Phase II 新增) ======")]
        [Tooltip("最佳攻击距离（米）。AI 会优先在此时机使用此动作")]
        public float IdealRange = 1.0f;

        [Tooltip("有效距离容差（米）。例如 IdealRange=1.0, Tolerance=0.2，则 0.8~1.2 都是满分区间")]
        public float RangeTolerance = 0.2f;

        [Tooltip("基础分数。动作的默认权重，用于 AI 评分系统")]
        public float BaseScore = 10f;

        [Header("====== 特殊行为参数 ======")]
        [Tooltip("是否为特殊行为（如跳舞、庆祝等）。特殊行为有独立的触发逻辑")]
        public bool IsSpecialAction = false;

        [Tooltip("特殊行为触发概率（0.0-1.0）。满足条件时，以此概率触发特殊行为")]
        [Range(0f, 1f)]
        public float SpecialActionTriggerProbability = 0.05f;
    }
}

