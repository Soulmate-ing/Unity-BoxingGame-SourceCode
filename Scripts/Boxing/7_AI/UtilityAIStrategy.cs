/*
 * Author: chenziqiong
 * Module: AI Decision System
 * Description: 基于效用理论 (Utility Theory) 的 AI 决策核心类。
 * 负责汇总所有 Scorer 的分数并选择最优 Action。
 * 
 * 核心特性：
 * - 三层架构：感知层（Sensors + Blackboard）→ 决策层（Planner + Strategies）→ 执行层（Modules）
 * - 组件化设计，每个评分器独立，便于调试和扩展
 * - 支持 AI 差异化（通过性格参数实现不同的 AI 行为倾向）
 * - 实现耐心值系统，防止 AI 陷入僵局
 * - 支持玩家指令偏好（教练模式），动态调整动作权重
 */
using UnityEngine;
using System.Collections.Generic;
using Boxing.Commands;
using Boxing.Data;
using Boxing.Character;
using Boxing.Sensors;
using Boxing.States;
using BoxingAI.Input.Data;
using Boxing.AI.Scoring;
using Boxing.AI.CommandCreation;
using Boxing.AI.Config;
using Boxing.AI.Distance;
using Boxing.AI.Positioning;
using Boxing.AI.Blackboard;
using Boxing.AI.Blackboard.Perception;
using Boxing.AI.Decision;
using Boxing.AI.Execution;

namespace Boxing.AI
{
    /// <summary>
    /// 效用 AI 策略
    /// 
    /// 实现基于评分的决策系统（Utility AI），为每个可用动作计算效用分数，选择分数最高的动作执行。
    /// 
    /// 评分公式：最终得分 = 基础分 + 距离分 + 状态分 + 耐心分 + 性格分 + 朝向分 + 重复惩罚 + 玩家指令偏好
    /// 
    /// 核心特性：
    /// - 距离感知：根据与对手的距离调整动作评分
    /// - 状态感知：根据体力、血量等状态调整评分
    /// - 耐心值系统：打破僵局，强制出手
    /// - AI差异化：通过性格参数实现不同的AI行为倾向
    /// - 玩家指令支持：教练模式，动态调整动作权重
    /// 
    /// 架构设计：
    /// - 采用组件化设计，将评分、距离检查、位置计算等功能拆分为独立组件
    /// - 支持敌人AI和玩家AI，通过配置参数区分行为
    /// </summary>
    public class UtilityAIStrategy : IAIStrategy
    {
        #region 字段和属性
        
        /// <summary>
        /// AI 自身角色
        /// </summary>
        private CharacterBase _self;
        
        /// <summary>
        /// 对手角色
        /// </summary>
        private CharacterBase _opponent;
        
        /// <summary>
        /// 可用的动作配置列表
        /// </summary>
        private List<ActionConfigSO> _availableActions;
        
        /// <summary>
        /// 决策计时器
        /// </summary>
        private float _decisionTimer;
        
        /// <summary>
        /// 决策间隔时间（秒），防止 AI 每帧都决策
        /// </summary>
        private float _decisionInterval = 1.0f;
        
        /// <summary>
        /// 耐心值：随着对峙时间增加，强制打破僵局
        /// </summary>
        private float _patience = 0f;
        
        /// <summary>
        /// 耐心值增长速度（每秒）
        /// </summary>
        private float _patienceGrowthRate = 2.0f;
        
        /// <summary>
        /// 耐心值阈值：超过此值后强制提升攻击权重
        /// </summary>
        private float _patienceThreshold = 5.0f;
        
        /// <summary>
        /// 最大耐心值上限
        /// </summary>
        private float _maxPatience = 20f;
        
        /// <summary>
        /// 玩家指令偏好字典 [Key: 动作名, Value: 额外加分]
        /// 用于教练模式：玩家喊话后，特定动作的分数会增加
        /// </summary>
        private Dictionary<string, float> _playerBiases = new Dictionary<string, float>();
        
        /// <summary>
        /// 玩家指令衰减速率（每秒）
        /// </summary>
        private float _biasDecayRate = 5.0f;
        
        /// <summary>
        /// 最近使用的动作历史记录（用于重复惩罚）
        /// 记录最近 N 个动作的名称，避免 AI 重复使用同一动作
        /// </summary>
        private Queue<string> _recentActionHistory = new Queue<string>();
        
        /// <summary>
        /// 动作历史记录的最大长度（记录最近多少个动作）
        /// </summary>
        private int _actionHistorySize = 5; // 【修复问题六】从 3 增加到 5，减少误判
        
        /// <summary>
        /// 重复惩罚系数：如果动作在历史记录中，每次出现扣多少分
        /// </summary>
        private float _repetitionPenalty = 20f; // 【修复问题六】从 30f 降低到 20f，减少过度惩罚
        
        /// <summary>
        /// 【AI差异化】AI性格参数：攻击倾向（0.0-1.0，越高越激进）
        /// </summary>
        private float _aggressiveness = 0.5f;
        
        /// <summary>
        /// 【AI差异化】AI性格参数：防御倾向（0.0-1.0，越高越保守）
        /// </summary>
        private float _defensiveness = 0.3f;
        
        /// <summary>
        /// 【AI差异化】AI性格参数：移动倾向（0.0-1.0，越高越喜欢移动）
        /// </summary>
        private float _mobility = 0.4f;
        
        /// <summary>
        /// 【AI差异化】AI性格参数：连击倾向（0.0-1.0，越高越喜欢连击）
        /// </summary>
        private float _comboTendency = 0.3f;
        
        /// <summary>
        /// 【AI差异化】是否为玩家AI（true=玩家AI，false=敌人AI）
        /// </summary>
        private bool _isPlayerAI = false;
        
        /// <summary>
        /// 是否启用调试日志
        /// </summary>
        private bool _enableDebugLog = true;
        
        /// <summary>
        /// 命令注册表（用于验证命令是否存在，可选）
        /// </summary>
        private CommandRegistrySO _commandRegistry;
        
        // ========== 感知层（Blackboard + Sensors） ==========
        
        /// <summary>
        /// AI 黑板（统一数据源）
        /// </summary>
        private AIBlackboard _blackboard;
        
        /// <summary>
        /// 距离感知器
        /// </summary>
        private DistanceSensor _distanceSensor;
        
        /// <summary>
        /// 体力感知器
        /// </summary>
        private StaminaSensor _staminaSensor;
        
        /// <summary>
        /// 威胁感知器
        /// </summary>
        private ThreatSensor _threatSensor;
        
        /// <summary>
        /// 状态感知器
        /// </summary>
        private Boxing.AI.Blackboard.Perception.StateSensor _stateSensor;
        
        // 组件化拆分后的核心组件
        
        /// <summary>
        /// 距离评分器（MVP版本：从主类中拆分）
        /// </summary>
        private DistanceScorer _distanceScorer;
        
        /// <summary>
        /// 命令工厂（MVP版本：从主类中拆分）
        /// </summary>
        private ICommandFactory _commandFactory;
        
        /// <summary>
        /// 行为配置（可选，用于统一管理距离参数和性格参数）
        /// </summary>
        private AIBehaviorConfigSO _behaviorConfig;
        
        /// <summary>
        /// 状态评分器
        /// </summary>
        private StateScorer _stateScorer;
        
        /// <summary>
        /// 耐心值评分器
        /// </summary>
        private PatienceScorer _patienceScorer;
        
        /// <summary>
        /// AI性格评分器
        /// </summary>
        private PersonalityScorer _personalityScorer;
        
        /// <summary>
        /// 朝向评分器
        /// </summary>
        private FacingScorer _facingScorer;
        
        /// <summary>
        /// 重复惩罚评分器
        /// </summary>
        private RepetitionPenaltyScorer _repetitionPenaltyScorer;
        
        /// <summary>
        /// 玩家指令偏好评分器
        /// </summary>
        private PlayerBiasScorer _playerBiasScorer;
        
        /// <summary>
        /// 距离控制器
        /// </summary>
        private DistanceController _distanceController;
        
        /// <summary>
        /// 目标位置计算器
        /// </summary>
        private TargetPositionCalculator _targetPositionCalculator;
        
        /// <summary>
        /// 移动区域碰撞检测器
        /// </summary>
        private MovementRegionCollisionDetector _collisionDetector;
        
        // ========== 决策层组件 ==========
        
        /// <summary>
        /// 策略规划器（高层策略决策）
        /// </summary>
        private ActionPlanner _actionPlanner;
        
        /// <summary>
        /// 攻击策略
        /// </summary>
        private AttackStrategy _attackStrategy;
        
        /// <summary>
        /// 移动策略
        /// </summary>
        private MovementStrategy _movementStrategy;
        
        /// <summary>
        /// 防御策略
        /// </summary>
        private DefenseStrategy _defenseStrategy;
        
        /// <summary>
        /// 语音覆盖策略（可选，用于玩家AI）
        /// </summary>
        private VoiceOverrideStrategy _voiceOverrideStrategy;
        
        // ========== 【第三阶段重构】状态管理 ==========
        
        /// <summary>
        /// 当前战术意图（用于动态闭环）
        /// </summary>
        private ActionIntent _currentIntent = ActionIntent.None;
        
        /// <summary>
        /// 意图开始时间（用于超时检查）
        /// </summary>
        private float _intentStartTime = 0f;
        
        /// <summary>
        /// 上次环绕时间（用于冷却检查）
        /// </summary>
        private float _lastCirclingTime = -999f;
        
        /// <summary>
        /// 最大意图持续时间（秒），超过此时间强制重置意图
        /// </summary>
        private const float MAX_INTENT_DURATION = 5.0f;
        
        // ========== 执行层组件 ==========
        
        /// <summary>
        /// 移动执行模块
        /// </summary>
        private MovementModule _movementModule;
        
        /// <summary>
        /// 战斗执行模块
        /// </summary>
        private CombatModule _combatModule;
        
        /// <summary>
        /// 防御执行模块
        /// </summary>
        private DefenseModule _defenseModule;
        
        #endregion
        
        #region 构造函数
        
        /// <summary>
        /// 初始化效用 AI 策略
        /// </summary>
        /// <param name="availableActions">可用的动作配置列表</param>
        /// <param name="commandRegistry">命令注册表（可选，用于验证命令）</param>
        /// <param name="enableDebugLog">是否启用调试日志</param>
        /// <param name="isPlayerAI">是否为玩家AI（true=玩家AI，false=敌人AI）</param>
        /// <param name="aggressiveness">攻击倾向（0.0-1.0，越高越激进）</param>
        /// <param name="defensiveness">防御倾向（0.0-1.0，越高越保守）</param>
        /// <param name="mobility">移动倾向（0.0-1.0，越高越喜欢移动）</param>
        /// <param name="comboTendency">连击倾向（0.0-1.0，越高越喜欢连击）</param>
        /// <param name="behaviorConfig">行为配置（可选，用于统一管理距离参数和性格参数）</param>
        /// <param name="aggressiveness">攻击倾向（0.0-1.0，如果 behaviorConfig 不为 null，则从配置读取）</param>
        /// <param name="defensiveness">防御倾向（0.0-1.0，如果 behaviorConfig 不为 null，则从配置读取）</param>
        /// <param name="mobility">移动倾向（0.0-1.0，如果 behaviorConfig 不为 null，则从配置读取）</param>
        /// <param name="comboTendency">连击倾向（0.0-1.0，如果 behaviorConfig 不为 null，则从配置读取）</param>
        public UtilityAIStrategy(List<ActionConfigSO> availableActions, CommandRegistrySO commandRegistry = null, bool enableDebugLog = true,
            bool isPlayerAI = false, float aggressiveness = 0.5f, float defensiveness = 0.3f, float mobility = 0.4f, float comboTendency = 0.3f,
            AIBehaviorConfigSO behaviorConfig = null)
        {
            if (availableActions == null || availableActions.Count == 0)
            {
                Debug.LogWarning("[UtilityAIStrategy] ⚠️ 可用动作列表为空，AI 将无法做出决策");
            }
            
            _availableActions = availableActions ?? new List<ActionConfigSO>();
            _enableDebugLog = enableDebugLog;
            _decisionTimer = 0f;
            
            // 【AI差异化】设置AI性格参数
            _isPlayerAI = isPlayerAI;
            
            // 保存行为配置
            _behaviorConfig = behaviorConfig;
            
            // 从配置读取性格参数（优先从difficultyProfile读取，保持向后兼容）
            if (_behaviorConfig != null)
            {
                // 优先从difficultyProfile读取，如果未设置则使用旧字段（向后兼容）
                var profile = _behaviorConfig.difficultyProfile;
                _aggressiveness = Mathf.Clamp01(profile.aggressiveness > 0 || _behaviorConfig.aggressiveness == 0 ? profile.aggressiveness : _behaviorConfig.aggressiveness);
                _defensiveness = Mathf.Clamp01(profile.defensiveness > 0 || _behaviorConfig.defensiveness == 0 ? profile.defensiveness : _behaviorConfig.defensiveness);
                _mobility = Mathf.Clamp01(profile.movementTendency > 0 || _behaviorConfig.mobility == 0 ? profile.movementTendency : _behaviorConfig.mobility);
                _comboTendency = Mathf.Clamp01(profile.comboTendency > 0 || _behaviorConfig.comboTendency == 0 ? profile.comboTendency : _behaviorConfig.comboTendency);
                
                // 从配置读取系统级别参数
                _patienceGrowthRate = _behaviorConfig.patienceGrowthRate;
                _maxPatience = _behaviorConfig.maxPatience;
                _biasDecayRate = _behaviorConfig.biasDecayRate;
                _actionHistorySize = _behaviorConfig.actionHistorySize;
                _repetitionPenalty = _behaviorConfig.repetitionPenalty;
            }
            else
            {
                _aggressiveness = Mathf.Clamp01(aggressiveness);
                _defensiveness = Mathf.Clamp01(defensiveness);
                _mobility = Mathf.Clamp01(mobility);
                _comboTendency = Mathf.Clamp01(comboTendency);
            }
            
            // 添加调试日志，确认行为配置是否正确传递
            if (enableDebugLog)
            {
                if (_behaviorConfig != null)
                {
                    var profile = _behaviorConfig.difficultyProfile;
                    Debug.Log($"[UtilityAIStrategy] ✅ 行为配置已设置 - 攻击范围: {_behaviorConfig.minAttackRange:F2}m-{_behaviorConfig.maxAttackRange:F2}m, 目标: {_behaviorConfig.targetAttackRange:F2}m, " +
                             $"性格参数 - 攻击: {_aggressiveness:F2}, 防御: {_defensiveness:F2}, 移动: {_mobility:F2}, 连击: {_comboTendency:F2}, " +
                             $"决策间隔: {profile.decisionInterval:F2}s, 旋转速度: {profile.rotationSpeed:F1}°/s");
                }
                else
                {
                    Debug.LogWarning("[UtilityAIStrategy] ⚠️ 行为配置为null，将使用默认值");
                }
            }
            
            // 如果没有注入 CommandRegistrySO，尝试从 Resources 加载
            _commandRegistry = commandRegistry;
            if (_commandRegistry == null)
            {
                _commandRegistry = Resources.Load<CommandRegistrySO>("Configs/7_CommandRegistry/CommandRegistry");
                if (_commandRegistry != null && _enableDebugLog)
                {
                    Debug.Log("[UtilityAIStrategy] ✅ 从 Resources 加载 CommandRegistrySO 成功");
                }
            }
            
            // MVP版本：初始化组件化拆分后的核心组件
            _distanceScorer = new DistanceScorer(_behaviorConfig);
            
            // 从difficultyProfile读取体力管理阈值（如果配置存在），否则使用默认值
            float staminaConservationThreshold = 0.3f;
            if (_behaviorConfig != null)
            {
                staminaConservationThreshold = _behaviorConfig.difficultyProfile.staminaConservation;
            }
            _stateScorer = new StateScorer(staminaConservationThreshold);
            _patienceScorer = new PatienceScorer(_patienceThreshold);
            
            // 从difficultyProfile创建PersonalityScorer（如果配置存在），否则使用单独参数（向后兼容）
            if (_behaviorConfig != null)
            {
                _personalityScorer = new PersonalityScorer(
                    _behaviorConfig.difficultyProfile, _isPlayerAI, _recentActionHistory);
            }
            else
            {
                _personalityScorer = new PersonalityScorer(
                    _aggressiveness, _defensiveness, _mobility, _comboTendency, _isPlayerAI, _recentActionHistory);
            }
            
            _repetitionPenaltyScorer = new RepetitionPenaltyScorer(_repetitionPenalty, _actionHistorySize, _enableDebugLog);
            _playerBiasScorer = new PlayerBiasScorer();
            _distanceController = new DistanceController(_availableActions, _behaviorConfig, _enableDebugLog);
            _commandFactory = null;
            _targetPositionCalculator = null;
            _collisionDetector = null;
            
            // 初始化感知层
            _blackboard = new AIBlackboard();
            _distanceSensor = new DistanceSensor();
            _staminaSensor = new StaminaSensor();
            _threatSensor = new ThreatSensor();
            _stateSensor = new Boxing.AI.Blackboard.Perception.StateSensor(); // 【第二阶段重构】新增状态感知器
        }
        
        #endregion
        
        #region IAIStrategy 接口实现
        
        /// <summary>
        /// 初始化 AI 策略
        /// </summary>
        /// <param name="self">AI 自身角色</param>
        /// <param name="opponent">对手角色</param>
        public void Initialize(CharacterBase self, CharacterBase opponent)
        {
            _self = self;
            _opponent = opponent;
            _decisionTimer = 0f;
            _patience = 0f;
            _playerBiases.Clear();
            _recentActionHistory.Clear(); // 清空动作历史
            
            // 初始化Blackboard
            if (_blackboard != null)
            {
                _blackboard.Reset();
                _blackboard.lastActions = _recentActionHistory;
            }
            
            // 【第三阶段重构】重置当前意图
            _currentIntent = ActionIntent.None;
            _intentStartTime = 0f;
            _lastCirclingTime = -999f; // 重置环绕冷却时间
            
            // 更新组件引用（用于降级方案和向后兼容）
            _patienceScorer.UpdatePatience(_patience);
            _personalityScorer.UpdateActionHistory(_recentActionHistory);
            _repetitionPenaltyScorer.UpdateActionHistory(_recentActionHistory);
            
            // 【第二阶段重构】FacingScorer 不再需要 CharacterBase 引用
            if (_facingScorer == null)
            {
                _facingScorer = new FacingScorer();
            }
            
            // 【第三阶段重构】重置 AttackStrategy 状态
            if (_attackStrategy != null)
            {
                _attackStrategy.Reset();
            }
            
            // 创建或更新 CommandFactoryAdapter，传入角色 Transform 以支持移动命令
            if (self != null && self.transform != null)
            {
                // 如果已经存在，需要更新它（因为角色 Transform 可能已改变）
                // 为了简化，我们总是重新创建
                _commandFactory = new CommandFactoryAdapter(null, self.transform, _enableDebugLog);
                
                if (_enableDebugLog)
                {
                    Debug.Log($"[UtilityAIStrategy] ✅ CommandFactoryAdapter 已初始化，角色 Transform: {self.transform.name}");
                }
            }
            else
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[UtilityAIStrategy] ⚠️ 无法初始化 CommandFactoryAdapter：角色或 Transform 为空");
                }
            }
            
            // 初始化目标位置计算器和碰撞检测器
            if (self != null)
            {
                if (_collisionDetector == null)
                {
                    _collisionDetector = new MovementRegionCollisionDetector(self, _behaviorConfig, _enableDebugLog);
                }
                if (_targetPositionCalculator == null)
                {
                    _targetPositionCalculator = new TargetPositionCalculator(self, _behaviorConfig, _collisionDetector, _enableDebugLog);
                }
            }
            
            // 初始化决策层组件
            InitializeDecisionLayer(self, opponent);
            
            if (_enableDebugLog)
            {
                string aiType = _isPlayerAI ? "玩家AI" : "敌人AI";
                Debug.Log($"[UtilityAIStrategy] ✅ 初始化完成 - 类型: {aiType}, 可用动作数: {_availableActions.Count}, " +
                         $"性格参数 - 攻击: {_aggressiveness:F2}, 防御: {_defensiveness:F2}, 移动: {_mobility:F2}, 连击: {_comboTendency:F2}");
            }
        }
        
        /// <summary>
        /// 初始化决策层组件
        /// </summary>
        private void InitializeDecisionLayer(CharacterBase self, CharacterBase opponent)
        {
            if (self == null || opponent == null)
            {
                return;
            }
            
            SpatialSensor sensor = self.Sensor;
            
            // 初始化执行层组件
            InitializeExecutionLayer(self, opponent, sensor);
            
            // 初始化ActionPlanner
            _actionPlanner = new ActionPlanner(_blackboard, _behaviorConfig, _availableActions, _enableDebugLog);
            
            // 初始化AttackStrategy（传入执行层模块）
            _attackStrategy = new AttackStrategy(_blackboard, _behaviorConfig, _availableActions, 
                self, opponent, sensor, _enableDebugLog, _movementModule, _combatModule);
            
            // 初始化MovementStrategy
            _movementStrategy = new MovementStrategy(_blackboard, _behaviorConfig, 
                self, sensor, _targetPositionCalculator, _availableActions, _enableDebugLog);
            
            // 初始化DefenseStrategy
            _defenseStrategy = new DefenseStrategy(_blackboard, _behaviorConfig, _availableActions, 
                self, opponent, _enableDebugLog);
            
            // 初始化VoiceOverrideStrategy（仅用于玩家AI）
            if (_isPlayerAI)
            {
                _voiceOverrideStrategy = new VoiceOverrideStrategy(_blackboard, _availableActions, _enableDebugLog);
            }
            
            if (_enableDebugLog)
            {
                Debug.Log("[UtilityAIStrategy] ✅ 决策层组件初始化完成");
            }
        }
        
        /// <summary>
        /// 初始化执行层组件
        /// </summary>
        private void InitializeExecutionLayer(CharacterBase self, CharacterBase opponent, SpatialSensor sensor)
        {
            // 初始化MovementModule
            _movementModule = new MovementModule(_targetPositionCalculator, _enableDebugLog);
            
            // 初始化CombatModule（传入MovementModule用于距离校正）
            _combatModule = new CombatModule(_movementModule, _enableDebugLog);
            
            // 初始化DefenseModule（传入CombatModule和MovementModule）
            _defenseModule = new DefenseModule(_availableActions, _combatModule, _movementModule, _enableDebugLog);
            
            if (_enableDebugLog)
            {
                Debug.Log("[UtilityAIStrategy] ✅ 执行层组件初始化完成");
            }
        }
        
        /// <summary>
        /// AI 的核心决策方法
        /// 
        /// 决策流程：
        /// 1. 状态检查（KO/硬直状态不决策）
        /// 2. 决策计时器（防止每帧都决策）
        /// 3. 更新耐心值和玩家指令偏好
        /// 4. 距离优先检查（最高优先级）：如果距离不合适，直接创建移动命令
        /// 5. 环绕行为检查：距离合适时，30%概率选择侧移动作
        /// 6. ActionPlanner规划策略意图（攻击/防御/移动）
        /// 7. 根据意图执行对应策略
        /// 8. 降级方案：如果决策层未初始化，使用原有评分逻辑
        /// </summary>
        /// <param name="dt">时间增量</param>
        /// <returns>要执行的命令，如果当前不需要执行命令则返回 null</returns>
        public ICommand Decide(float dt)
        {
            if (_self == null || _opponent == null)
            {
                return null;
            }
            
            // ========== 【第二阶段重构】统一感知更新（The Eyes）==========
            // 确保 Sensors 先跑，填满 Blackboard
            if (_blackboard != null)
            {
                // 更新状态感知（自身状态）
                if (_stateSensor != null)
                {
                    _stateSensor.UpdateBlackboard(_blackboard, _self);
                }
                
                // 更新距离感知（距离、角度、墙壁）
                if (_distanceSensor != null)
                {
                    _distanceSensor.UpdateBlackboard(_blackboard, _self, _opponent);
                }
                
                // 更新体力感知
                if (_staminaSensor != null)
                {
                    _staminaSensor.UpdateBlackboard(_blackboard, _self);
                }
                
                // 更新威胁感知
                if (_threatSensor != null)
                {
                    _threatSensor.UpdateBlackboard(_blackboard, _self, _opponent);
                }
            }
            
            // 【第二阶段重构】使用 Blackboard 数据进行快速检查
            if (_blackboard != null && (_blackboard.isKO || _blackboard.isStunned))
            {
                // 角色处于KO或硬直状态，重置意图
                _currentIntent = ActionIntent.None;
                if (_attackStrategy != null)
                {
                    _attackStrategy.Reset();
                }
                return null;
            }
            
            // ========== 【第三阶段重构】动态闭环：处理持续性意图 ==========
            // 如果当前有正在进行的意图，直接进入对应策略，不经过 Planner
            if (_currentIntent != ActionIntent.None)
            {
                // 检查意图是否超时
                if (Time.time - _intentStartTime > MAX_INTENT_DURATION)
                {
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning($"[UtilityAIStrategy] ⚠️ 意图 {_currentIntent} 超时（{MAX_INTENT_DURATION}秒），重置意图");
                    }
                    _currentIntent = ActionIntent.None;
                    if (_attackStrategy != null)
                    {
                        _attackStrategy.Reset();
                    }
                }
                else
                {
                    // 继续当前意图
                    ICommand result = ExecuteCurrentIntent();
                    if (result != null)
                    {
                        return result;
                    }
                    // 如果返回 null，说明意图已完成或失败，继续后续流程
                }
            }
            
            // ========== 决策间隔控制（仅在空闲时生效）==========
            _decisionTimer -= dt;
            if (_decisionTimer > 0)
            {
                return null;
            }
            
            // 重置计时器（使用配置的决策间隔，加入随机性模拟人类反应）
            if (_behaviorConfig != null)
            {
                float baseInterval = _behaviorConfig.difficultyProfile.decisionInterval;
                float randomOffset = baseInterval * UnityEngine.Random.Range(-0.2f, 0.2f);
                _decisionInterval = Mathf.Max(0.1f, baseInterval + randomOffset);
            }
            else
            {
                _decisionInterval = UnityEngine.Random.Range(2f, 5f);
            }
            _decisionTimer = _decisionInterval;
            
            // 更新耐心值（僵局时增长）
            UpdatePatience(dt);
            _patienceScorer.UpdatePatience(_patience);
            
            // 衰减玩家指令偏好（模拟"听了一会儿就忘了"）
            _playerBiasScorer.DecayBiases(dt, _biasDecayRate);
            
            // 【第二阶段重构】感知层更新已移至 Decide 方法开始处
            // 这里不再需要更新，因为已经在方法开始处统一更新
            
            // 5. 获取感知数据（从Blackboard读取）
            // 【第二阶段重构】强制使用 Blackboard，不再从 CharacterBase 直接读取
            if (_blackboard == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[UtilityAIStrategy] ⚠️ Blackboard 未初始化");
                }
                return null;
            }
            
            // 【第三阶段重构】距离优先检查和环绕行为检查已整合到 ActionPlanner 和策略中
            // 不再需要单独的距离优先检查，因为 ActionPlanner 会根据距离选择意图
            
            // ========== 【第三阶段重构】规划新意图 ==========
            ActionIntent newIntent = ActionIntent.AttackIntent; // 默认意图
            if (_actionPlanner != null && _blackboard != null)
            {
                newIntent = _actionPlanner.PlanIntent(_blackboard);
            }
            
            // 如果新意图与当前意图不同，切换意图
            if (newIntent != _currentIntent)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[UtilityAIStrategy] 🔄 切换意图: {_currentIntent} → {newIntent}");
                }
                _currentIntent = newIntent;
                _intentStartTime = Time.time;
                
                // 重置之前的策略状态
                if (_attackStrategy != null)
                {
                    _attackStrategy.Reset();
                }
            }
            
            // ========== 意图启动（第一帧或继续执行）==========
            return ExecuteCurrentIntent();
        }
        
        /// <summary>
        /// 检查并执行环绕行为（统一方法）
        /// 【优化】将环绕检查逻辑提取为统一方法，避免重复代码
        /// </summary>
        /// <param name="reason">环绕原因（用于日志）</param>
        /// <returns>如果执行了环绕，返回命令；否则返回 null</returns>
        private ICommand TryExecuteCircling(string reason = "距离合适且满足环绕条件")
        {
            if (_movementStrategy == null || _commandFactory == null || _blackboard == null || _self == null || _opponent == null)
            {
                return null;
            }
            
            // 检查环绕冷却时间
            float circlingCooldown = _behaviorConfig != null ? _behaviorConfig.circlingCooldown : 2.0f;
            if (Time.time - _lastCirclingTime < circlingCooldown)
            {
                if (_enableDebugLog)
                {
                    float remainingCooldown = circlingCooldown - (Time.time - _lastCirclingTime);
                    Debug.Log($"[UtilityAIStrategy] ⏱️ 环绕冷却中，剩余 {remainingCooldown:F1}秒");
                }
                return null;
            }
            
            // 检查环绕条件
            float currentDist = _blackboard.enemyDistance;
            float staminaPercentage = _blackboard.stamina;
            
            Vector3 strafeDirection;
            float strafeDistance;
            if (_movementStrategy.CheckCirclingBehavior(currentDist, staminaPercentage, _self, _opponent, 
                out strafeDirection, out strafeDistance))
            {
                // 创建环绕移动命令
                ICommand command = new Commands.MoveCommand(strafeDirection, strafeDistance, isStrafe: true);
                if (command != null)
                {
                    // 记录环绕时间，开始冷却
                    _lastCirclingTime = Time.time;
                    
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[UtilityAIStrategy] 🔄 执行环绕行为（strafe）({reason}): 方向 {strafeDirection}, 距离 {strafeDistance:F2}m | 距离: {currentDist:F2}m, 体力: {staminaPercentage * 100f:F1}%");
                    }
                    
                    // 环绕是一次性动作，执行后重置意图
                    _currentIntent = ActionIntent.None;
                    return new CommandWrapper(command, overridePriority: 0);
                }
            }
            
            return null;
        }
        
        /// <summary>
        /// 执行当前意图
        /// 【第三阶段重构】根据当前意图调用对应的策略
        /// </summary>
        private ICommand ExecuteCurrentIntent()
        {
            if (_currentIntent == ActionIntent.None)
            {
                return null;
            }
            
            ICommand command = null;
            
            // 检查语音覆盖（仅用于玩家AI，最高优先级）
            if (_isPlayerAI && _voiceOverrideStrategy != null && _commandFactory != null)
            {
                ActionConfigSO voiceAction = _voiceOverrideStrategy.CheckVoiceOverride();
                if (voiceAction != null)
                {
                    command = _commandFactory.CreateCommand(voiceAction);
                    if (command != null)
                    {
                        if (_enableDebugLog)
                        {
                            Debug.Log($"[UtilityAIStrategy] 🎤 语音覆盖执行: {voiceAction.name}");
                        }
                        return new CommandWrapper(command, overridePriority: 0);
                    }
                }
            }
            
            // 根据意图执行对应策略
            switch (_currentIntent)
            {
                case ActionIntent.AttackIntent:
                    // 【优化】环绕行为检查：在攻击意图之前，如果距离合适，有一定概率选择环绕
                    // 使用统一的环绕检查方法
                    command = TryExecuteCircling("攻击意图前环绕");
                    if (command != null)
                    {
                        return command;
                    }
                    
                    // 【第三阶段重构】使用 AttackStrategy.Execute 方法
                    if (_attackStrategy != null && _commandFactory != null && _blackboard != null)
                    {
                        var result = _attackStrategy.Execute(_blackboard, _commandFactory, _patience);
                        
                        if (result.Success && result.Command != null)
                        {
                            if (result.IsPending)
                            {
                                // 正在调整距离，保持当前意图
                                if (_enableDebugLog)
                                {
                                    Debug.Log($"[UtilityAIStrategy] 📏 攻击策略：正在调整距离以执行 {result.Action?.name}");
                                }
                                return new CommandWrapper(result.Command, overridePriority: 0);
                            }
                            else
                            {
                                // 距离调整完毕或直接攻击，执行攻击命令
                                if (result.Action != null)
                                {
                                    // 如果选择了攻击动作，清空耐心值
                                    _patience = 0f;
                                    RecordAction(result.Action.name);
                                    
                                    if (_enableDebugLog)
                                    {
                                        Debug.Log($"[UtilityAIStrategy] 🥊 执行攻击: {result.Action.name}");
                                    }
                                    // 攻击执行完毕，重置意图
                                    _currentIntent = ActionIntent.None;
                                    return new CommandWrapper(result.Command, overridePriority: 0);
                                }
                            }
                        }
                        else
                        {
                            // 攻击策略执行失败，重置意图
                            _currentIntent = ActionIntent.None;
                        }
                    }
                    break;
                
                case ActionIntent.DefendIntent:
                    // 防御意图：选择防御动作
                    if (_defenseStrategy != null && _commandFactory != null)
                    {
                        ActionConfigSO defenseAction = _defenseStrategy.SelectDefenseAction();
                        if (defenseAction != null)
                        {
                            command = _commandFactory.CreateCommand(defenseAction);
                            if (command != null)
                            {
                                RecordAction(defenseAction.name);
                                if (_enableDebugLog)
                                {
                                    Debug.Log($"[UtilityAIStrategy] 🛡️ 执行防御: {defenseAction.name}");
                                }
                                return new CommandWrapper(command, overridePriority: 0);
                            }
                        }
                    }
                    break;
                
                case ActionIntent.CloseGap:
                case ActionIntent.KeepDistance:
                case ActionIntent.AdjustRange:
                case ActionIntent.Retreat:
                    // 【第一阶段重构】移动意图：使用 MovementModule 统一处理
                    if (_movementStrategy != null && _movementModule != null && _commandFactory != null && _blackboard != null)
                    {
                        float currentDist = _blackboard.enemyDistance;
                        float staminaPercentage = _blackboard.stamina;
                        
                        // 【新增】在所有移动意图中，都考虑环绕行为
                        // 1. 如果后面有墙且意图是远离敌人，优先执行环绕
                        bool shouldCircleDueToWall = (_currentIntent == ActionIntent.Retreat || _currentIntent == ActionIntent.KeepDistance) &&
                                                     _self.Sensor != null && _self.Sensor.IsWallBack;
                        
                        // 2. 如果距离合适，有一定概率选择环绕（增加战术多样性）
                        // 【优化】使用环绕专用范围，而非攻击范围
                        bool shouldConsiderCircling = false;
                        if (_behaviorConfig != null)
                        {
                            float minCirclingRange = _behaviorConfig.minCirclingRange;
                            float maxCirclingRange = _behaviorConfig.maxCirclingRange;
                            // 距离在环绕范围内时，考虑环绕
                            if (currentDist >= minCirclingRange && currentDist <= maxCirclingRange)
                            {
                                shouldConsiderCircling = true;
                            }
                        }
                        
                        // 【优化】检查是否应该执行环绕行为，使用统一的环绕检查方法
                        if (shouldCircleDueToWall || shouldConsiderCircling)
                        {
                            string reason = shouldCircleDueToWall ? "后面有墙且意图远离敌人" : "距离合适且满足环绕条件";
                            command = TryExecuteCircling(reason);
                            if (command != null)
                            {
                                return command;
                            }
                        }
                        
                        // 如果不执行环绕，继续正常的移动逻辑
                        Vector3? targetPos = _movementStrategy.CalculateMovementTargetForIntent(_currentIntent);
                        if (targetPos.HasValue)
                        {
                            // 使用 MovementModule 创建移动命令
                            command = _movementModule.MoveToPosition(targetPos.Value, _self, _commandFactory, _opponent);
                            if (command != null)
                            {
                                if (_enableDebugLog)
                                {
                                    Debug.Log($"[UtilityAIStrategy] 🚶 执行移动意图 {_currentIntent}: 通过 MovementModule 移动到目标位置");
                                }
                                // 移动意图通常是一次性的，执行后重置
                                _currentIntent = ActionIntent.None;
                                return new CommandWrapper(command, overridePriority: 0);
                            }
                        }
                    }
                    break;
                    
                case ActionIntent.Idle:
                    // 待机意图：不执行任何命令
                    if (_enableDebugLog)
                    {
                        Debug.Log("[UtilityAIStrategy] 😴 待机意图：不执行任何命令");
                    }
                    _currentIntent = ActionIntent.None;
                    break;
                    
                case ActionIntent.None:
                    // 无意图：不执行任何命令
                    break;
            }
            
            // 【第三阶段重构】如果没有合适的动作，重置意图
            if (command == null)
            {
                _currentIntent = ActionIntent.None;
            }
            
            return command;
        }
        
        #endregion
        
        #region 玩家指令接口（教练模式）
        
        /// <summary>
        /// 设置玩家指令偏好（教练模式）
        /// 当玩家喊话"多用左拳"时，调用此方法增加左勾拳的权重
        /// </summary>
        /// <param name="actionName">动作名称（需与 ActionConfigSO.name 匹配）</param>
        /// <param name="biasScore">额外加分</param>
        public void SetPlayerBias(string actionName, float biasScore)
        {
            _playerBiasScorer.SetPlayerBias(actionName, biasScore);
            
            // 保持向后兼容：同时更新旧的字典
            if (string.IsNullOrEmpty(actionName))
            {
                return;
            }
            
            if (_playerBiases.ContainsKey(actionName))
            {
                _playerBiases[actionName] = biasScore;
            }
            else
            {
                _playerBiases.Add(actionName, biasScore);
            }
            
            if (_enableDebugLog)
            {
                Debug.Log($"[UtilityAIStrategy] 🎯 教练指令: {actionName} 权重增加 {biasScore}!");
            }
        }
        
        /// <summary>
        /// 清除玩家指令偏好
        /// </summary>
        /// <param name="actionName">动作名称</param>
        public void ClearPlayerBias(string actionName)
        {
            _playerBiasScorer.ClearPlayerBias(actionName);
            
            // 保持向后兼容
            if (_playerBiases.ContainsKey(actionName))
            {
                _playerBiases.Remove(actionName);
            }
        }
        
        /// <summary>
        /// 清除所有玩家指令偏好
        /// </summary>
        public void ClearAllPlayerBiases()
        {
            _playerBiasScorer.ClearAllPlayerBiases();
            _playerBiases.Clear();
        }
        
        #endregion
        
        
        #region 私有辅助方法 - 系统更新
        
        /// <summary>
        /// 更新耐心值
        /// </summary>
        /// <param name="dt">时间增量</param>
        private void UpdatePatience(float dt)
        {
            _patience += dt * _patienceGrowthRate;
            
            // 限制最大耐心值
            _patience = Mathf.Min(_patience, _maxPatience);
        }
        
        // DecayBiases 方法已迁移到 PlayerBiasScorer.DecayBiases()
        
        #endregion
        
        #region 私有辅助方法 - 评分计算
        
        // MVP版本：所有评分方法已迁移到独立组件
        // - GetStateScore → StateScorer
        // - GetPatienceBonus → PatienceScorer
        // - GetPlayerBiasScore → PlayerBiasScorer
        // - GetRepetitionPenalty → RepetitionPenaltyScorer
        // - GetPersonalityScore → PersonalityScorer
        // - GetFacingScore → FacingScorer
        // - GetDistanceScore → DistanceScorer (已迁移)
        
        #endregion
        
        #region 私有辅助方法 - 距离优先检查
        
        // 以下方法已完全迁移到独立组件：
        // - CheckDistanceAndSelectMovement → DistanceController
        // - CalculateTargetPosition → TargetPositionCalculator
        // - GetOpponentTargetPosition → TargetPositionCalculator / MovementRegionCollisionDetector
        // - CheckMovementRegionOverlap → MovementRegionCollisionDetector
        // - TryFindAlternativeTargetPosition → MovementRegionCollisionDetector
        // - AdjustTargetPositionForObstacles → TargetPositionCalculator
        // - CalculateOptimalCombatRange → DistanceController
        // - CheckCirclingBehavior → MovementStrategy.CheckCirclingBehavior()（新版本返回方向和距离）
        
        #endregion
        
        #region 私有辅助方法 - 动作历史
        
        /// <summary>
        /// 记录动作到历史记录
        /// </summary>
        /// <param name="actionName">动作名称</param>
        private void RecordAction(string actionName)
        {
            if (string.IsNullOrEmpty(actionName))
            {
                return;
            }
            
            // 添加到队列
            _recentActionHistory.Enqueue(actionName);
            
            // 如果队列超过最大长度，移除最旧的
            while (_recentActionHistory.Count > _actionHistorySize)
            {
                _recentActionHistory.Dequeue();
            }
        }
        
        // MVP版本：CreateCommand、ExtractCommandID、CreateCommandByReflection 方法已迁移到 CommandFactoryAdapter 组件
        // 现在通过 _commandFactory.CreateCommand() 调用，内部使用场景中的 CommandFactory
        
        #endregion
    }
}