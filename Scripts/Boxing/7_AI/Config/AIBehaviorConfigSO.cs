using UnityEngine;
using System;

namespace Boxing.AI.Config
{
    /// <summary>
    /// AI 难度配置结构体
    /// 包含所有影响AI差异化行为的参数（智商、性格、操作精度）
    /// </summary>
    [System.Serializable]
    public struct DifficultyProfile 
    {
        [Header("1. 基础机能 (Physical Capability)")]
        [Tooltip("旋转速度（度/秒）。决定了能否咬住玩家的绕背移动")]
        public float rotationSpeed;
        
        [Tooltip("决策间隔（秒）。反应速度，越小越像挂")]
        public float decisionInterval;
        
        [Tooltip("动作容忍度。允许在多大的误差下出拳 (距离误差m, 朝向误差0-1)")]
        public Vector2 executionTolerance;

        [Header("2. 战术智商 (Tactical IQ)")]
        [Tooltip("动作确认能力（0-1）。打空时取消后续连招的概率")]
        [Range(0,1)] 
        public float hitConfirmChance;
        
        [Tooltip("防御精度（0-1）。面对攻击时正确防御的概率")]
        [Range(0,1)] 
        public float defensePrecision;
        
        [Tooltip("体力管理（0-1）。体力低于多少时强制回气")]
        [Range(0,1)] 
        public float staminaConservation;

        [Header("3. 性格倾向 (Personality)")]
        [Tooltip("攻击欲望（0-1）。空闲时发起攻击的频率")]
        [Range(0,1)] 
        public float aggressiveness;
        
        [Tooltip("防御倾向（0-1）。越高越保守，喜欢防御")]
        [Range(0,1)] 
        public float defensiveness;
        
        [Tooltip("移动倾向（0-1）。喜欢乱动还是喜欢站桩")]
        [Range(0,1)] 
        public float movementTendency;
        
        [Tooltip("连击倾向（0-1）。越高越喜欢连续攻击")]
        [Range(0,1)] 
        public float comboTendency;
        
        [Tooltip("欺诈频率（0-1）。做出前摇后取消动作的概率")]
        [Range(0,1)] 
        public float feintFrequency;
        
        [Tooltip("恐慌阈值（0-1）。血量低于多少时进入\"瞎跑/龟缩\"状态")]
        [Range(0,1)] 
        public float panicThreshold;
    }

    /// <summary>
    /// AI 行为配置（统一管理距离和性格参数）
    /// 
    /// 职责：
    /// - 统一管理 AI 距离相关的所有参数
    /// - 统一管理 AI 差异化配置（DifficultyProfile）
    /// - 统一管理系统级别配置参数
    /// - 支持在 Inspector 中快速配置
    /// - 支持不同角色使用不同的行为配置
    /// - 支持创建预设配置（攻击型、防御型、闪避型等）
    /// 
    /// 使用方式：
    /// 1. 右键 → Create → Boxing/AI → AI Behavior Config
    /// 2. 在 Inspector 中配置参数
    /// 3. 在 AICharacterController 或 PlayerCharacterController 中引用
    /// 4. 可以创建多个预设配置，如：AttackType、DefenseType、EvasionType
    /// </summary>
    [CreateAssetMenu(fileName = "AIBehaviorConfig", menuName = "Boxing/AI/AI Behavior Config")]
    public class AIBehaviorConfigSO : ScriptableObject
    {
        [Header("通用战斗距离")]
        [Tooltip("目标攻击距离（米）。AI 会尝试维持这个距离")]
        public float targetAttackRange = 0.85f;
        
        [Tooltip("最小攻击距离（米）。小于此距离时，AI 会优先后撤")]
        public float minAttackRange = 0.7f;
        
        [Tooltip("最大攻击距离（米）。大于此距离时，AI 会优先前进")]
        public float maxAttackRange = 1.0f;
        
        [Tooltip("最小分离距离（米）。防止贴脸，小于此距离时强制后撤")]
        public float minSeparationDistance = 0.6f;
        
        [Header("移动评分系数")]
        [Tooltip("距离太远时，向前移动的基础分数")]
        public float forwardMoveBaseScore = 200f;
        
        [Tooltip("距离太远时，向前移动的距离系数（每超出1米增加的分数）")]
        public float forwardMoveCoefficient = 400f;
        
        [Tooltip("距离太近时，向后移动的基础分数")]
        public float backwardMoveBaseScore = 150f;
        
        [Tooltip("距离太近时，向后移动的距离系数（每超出1米增加的分数）")]
        public float backwardMoveCoefficient = 300f;
        
        [Tooltip("微调位置时的基础分数（在攻击范围内但不在最佳位置）")]
        public float fineTuneBaseScore = 30f;
        
        [Tooltip("微调位置时的改善系数")]
        public float fineTuneCoefficient = 100f;
        
        [Tooltip("侧移动作的基础分数")]
        public float sideMoveBaseScore = 40f;

        [Header("目标位置计算增强")]
        [Tooltip("随机偏移范围（米）。目标位置会在敌人周围随机偏移，增加不可预测性。0 = 无偏移")]
        [Range(0f, 0.5f)]
        public float randomOffsetRange = 0.2f;

        [Tooltip("侧向位置权重（0.0-1.0）。0 = 完全正面，1.0 = 完全侧向。增加战术多样性")]
        [Range(0f, 1f)]
        public float lateralPositionWeight = 0.3f;

        [Tooltip("环境障碍检测距离（米）。检查目标位置周围是否有墙壁")]
        public float obstacleCheckDistance = 0.5f;

        [Tooltip("环境障碍检测层。用于检测墙壁和障碍物")]
        public LayerMask obstacleLayer;

        [Header("移动区域碰撞检测")]
        [Tooltip("角色宽度（米）。用于计算移动矩形区域的宽度")]
        public float characterWidth = 0.25f; // 【降低严格程度】从0.5f降低到0.25f

        [Tooltip("移动区域安全边距（米）。矩形区域的安全边距，防止角色在移动过程中碰撞")]
        public float movementRegionSafetyMargin = 0.1f; // 【降低严格程度】从0.2f降低到0.1f

        [Tooltip("角色位置半径（米）。角色自身的圆形区域半径，移动目标点不能选在对手的这个范围内")]
        public float characterPositionRadius = 0.3f;

        // ========== DifficultyProfile (AI差异化配置) ==========
        [Header("AI 差异化配置（Difficulty Profile）")]
        [Tooltip("AI 难度配置，包含基础机能、战术智商、性格倾向等差异化参数")]
        public DifficultyProfile difficultyProfile = new DifficultyProfile
        {
            // 基础机能默认值
            rotationSpeed = 5.0f,
            decisionInterval = 3.0f,
            executionTolerance = new Vector2(0.2f, 0.3f),
            
            // 战术智商默认值
            hitConfirmChance = 0.5f,
            defensePrecision = 0.5f,
            staminaConservation = 0.3f,
            
            // 性格倾向默认值
            aggressiveness = 0.7f,
            defensiveness = 0.3f,
            movementTendency = 0.4f,
            comboTendency = 0.4f,
            feintFrequency = 0.2f,
            panicThreshold = 0.2f
        };
        
        // ========== 系统级别配置 ==========
        [Header("决策控制参数")]
        [Tooltip("耐心值增长速度（每秒）")]
        public float patienceGrowthRate = 2.0f;
        
        [Tooltip("最大耐心值上限")]
        public float maxPatience = 20f;
        
        [Tooltip("玩家指令偏好的衰减速率（每秒）")]
        public float biasDecayRate = 5.0f;
        
        [Tooltip("动作历史记录的最大长度（记录最近多少个动作）")]
        public int actionHistorySize = 5;
        
        [Tooltip("重复使用动作的惩罚分数")]
        public float repetitionPenalty = 20f;
        
        [Header("环绕行为参数")]
        [Tooltip("选择环绕移动的概率（0.0-1.0）")]
        [Range(0f, 1f)]
        public float circlingProbability = 0.3f;
        
        [Tooltip("环绕行为的最小距离（米）。小于此距离时不环绕")]
        public float minCirclingRange = 0.6f;
        
        [Tooltip("环绕行为的最大距离（米）。大于此距离时不环绕")]
        public float maxCirclingRange = 1.2f;
        
        [Tooltip("环绕移动的距离（米）。每次环绕移动的距离，建议0.8-1.5米")]
        public float circlingDistance = 1.0f;
        
        [Tooltip("环绕冷却时间（秒）。环绕完成后，在此时间内不会再次触发环绕")]
        public float circlingCooldown = 2.0f;
        
        [Tooltip("体力低于此值时，大幅降低环绕概率（而非完全不环绕）")]
        [Range(0f, 1f)]
        public float circlingLowStaminaThreshold = 0.3f;
        
        [Tooltip("体力不足时环绕概率的降低系数（0.0-1.0）。体力低于circlingLowStaminaThreshold时，环绕概率 = 基础概率 × 此系数")]
        [Range(0f, 1f)]
        public float circlingLowStaminaProbabilityMultiplier = 0.1f;
        
        [Tooltip("体力高于此值时，环绕移动的额外加分")]
        [Range(0f, 1f)]
        public float circlingHighStaminaThreshold = 0.7f;
        
        [Tooltip("体力充足时侧移的额外加分")]
        public float highStaminaSideMoveBonus = 50f;
        
        // ========== 向后兼容（已废弃） ==========
        [Obsolete("请使用 circlingLowStaminaThreshold 和 circlingLowStaminaProbabilityMultiplier")]
        [HideInInspector]
        public float circlingMinStamina 
        { 
            get => circlingLowStaminaThreshold;
            set => circlingLowStaminaThreshold = value;
        }
        
        [Header("距离判断参数")]
        [Tooltip("距离偏差的容差范围（米）")]
        public float distanceTolerance = 0.4f;
        
        [Tooltip("在攻击范围内允许的容差倍数")]
        public float distanceToleranceMultiplier = 1.5f;
        
        [Tooltip("移动后至少改善多少距离才加分（米）")]
        public float distanceImprovementThreshold = 0.1f;
        
        [Header("评分系数")]
        [Tooltip("攻击倾向的分数系数")]
        public float aggressivenessScoreMultiplier = 50f;
        
        [Tooltip("防御倾向的分数系数")]
        public float defensivenessScoreMultiplier = 40f;
        
        [Tooltip("移动倾向的分数系数")]
        public float movementTendencyScoreMultiplier = 30f;
        
        [Tooltip("连击倾向的分数系数")]
        public float comboTendencyScoreMultiplier = 30f;
        
        [Tooltip("耐心值高时攻击动作的加分系数")]
        public float patienceAttackBonusCoefficient = 20f;
        
        [Tooltip("耐心值高时移动/防御动作的扣分")]
        public float patienceMovementPenalty = -50f;
        
        // ========== 向后兼容（已废弃） ==========
        [Obsolete("请使用 difficultyProfile.aggressiveness")]
        [HideInInspector]
        public float aggressiveness 
        { 
            get => difficultyProfile.aggressiveness;
            set => difficultyProfile.aggressiveness = value;
        }
        
        [Obsolete("请使用 difficultyProfile.defensiveness")]
        [HideInInspector]
        public float defensiveness 
        { 
            get => difficultyProfile.defensiveness;
            set => difficultyProfile.defensiveness = value;
        }
        
        [Obsolete("请使用 difficultyProfile.movementTendency")]
        [HideInInspector]
        public float mobility 
        { 
            get => difficultyProfile.movementTendency;
            set => difficultyProfile.movementTendency = value;
        }
        
        [Obsolete("请使用 difficultyProfile.comboTendency")]
        [HideInInspector]
        public float comboTendency 
        { 
            get => difficultyProfile.comboTendency;
            set => difficultyProfile.comboTendency = value;
        }
    }
}
