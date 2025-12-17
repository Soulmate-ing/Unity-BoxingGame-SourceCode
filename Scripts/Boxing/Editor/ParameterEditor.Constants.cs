#if UNITY_EDITOR
namespace Boxing.Editor
{
    /// <summary>
    /// 参数编辑器常量类
    /// 统一管理硬编码字符串和魔法数字
    /// </summary>
    public static class ParameterEditorConstants
    {
        #region Window IDs

        public const string WINDOW_ID_CHARACTER_CONTROLLER = "角色控制器";
        public const string WINDOW_ID_PHYSICS_SYSTEM = "物理系统";
        public const string WINDOW_ID_FEEDBACK_SYSTEM = "反馈系统";
        public const string WINDOW_ID_VISUALIZATION_SYSTEM = "可视化系统";
        public const string WINDOW_ID_CONFIG_DATA = "配置数据";
        public const string WINDOW_ID_CONSTANT_CONFIG = "常量配置";

        #endregion

        #region Window Names

        public const string WINDOW_NAME_CHARACTER_CONTROLLER = "角色控制器";
        public const string WINDOW_NAME_PHYSICS_SYSTEM = "物理系统";
        public const string WINDOW_NAME_FEEDBACK_SYSTEM = "反馈系统";
        public const string WINDOW_NAME_VISUALIZATION_SYSTEM = "可视化系统";
        public const string WINDOW_NAME_CONFIG_DATA = "配置数据";
        public const string WINDOW_NAME_CONSTANT_CONFIG = "常量配置";

        #endregion

        #region Window Orders

        public const int WINDOW_ORDER_CHARACTER_CONTROLLER = 100;
        public const int WINDOW_ORDER_PHYSICS_SYSTEM = 200;
        public const int WINDOW_ORDER_FEEDBACK_SYSTEM = 300;
        public const int WINDOW_ORDER_VISUALIZATION_SYSTEM = 400;
        public const int WINDOW_ORDER_CONFIG_DATA = 500;
        public const int WINDOW_ORDER_CONSTANT_CONFIG = 600;

        #endregion

        #region Field Names - PlayerCharacterController

        public const string FIELD_PLAYER_STATS_CONFIG = "m_StatsConfig";
        public const string FIELD_PLAYER_ENABLE_AUTO_PILOT = "m_EnableAutoPilot";
        public const string FIELD_PLAYER_DISTANCE_CONFIG = "m_DistanceConfig";
        public const string FIELD_PLAYER_ENABLE_DEBUG_LOG = "m_EnableDebugLog";
        public const string FIELD_PLAYER_HYBRID_CONTROLLER = "m_HybridController";

        #endregion

        #region Field Names - AICharacterController

        public const string FIELD_AI_STATS_CONFIG = "m_StatsConfig";
        public const string FIELD_AI_AGGRESSIVENESS = "m_Aggressiveness";
        public const string FIELD_AI_DEFENSIVENESS = "m_Defensiveness";
        public const string FIELD_AI_MOBILITY = "m_Mobility";
        public const string FIELD_AI_COMBO_TENDENCY = "m_ComboTendency";
        public const string FIELD_AI_DISTANCE_CONFIG = "m_DistanceConfig";
        public const string FIELD_AI_ENABLE_DEBUG_LOG = "m_EnableDebugLog";

        #endregion

        #region Field Names - HybridAnimationPhysicsController

        public const string FIELD_HYBRID_RAGDOLL = "m_Ragdoll";
        public const string FIELD_HYBRID_TARGET_OPPONENT = "m_TargetOpponent";
        public const string FIELD_HYBRID_ENABLE_DEBUG_LOG = "m_EnableDebugLog";

        #endregion

        #region Field Names - RagdollCollisionReceiver

        public const string FIELD_COLLISION_CONFIG = "m_Config";
        public const string FIELD_COLLISION_ENABLE_DEBUG_LOG = "m_EnableDebugLog";

        #endregion

        #region Field Names - HitReactionFeedbackSystem

        public const string FIELD_HIT_REACTION_FORCE_THRESHOLD = "m_ForceThreshold";
        public const string FIELD_HIT_REACTION_RELAX_DURATION = "m_RelaxDuration";
        public const string FIELD_HIT_REACTION_RECOVER_DURATION = "m_RecoverDuration";
        public const string FIELD_HIT_REACTION_ENABLE_DEBUG_LOG = "m_EnableDebugLog";

        #endregion

        #region Field Names - TimeDilationSystem

        public const string FIELD_TIME_DILATION_DAMAGE_SENSITIVITY = "m_DamageSensitivity";
        public const string FIELD_TIME_DILATION_MAX_HIT_STOP = "m_MaxHitStop";
        public const string FIELD_TIME_DILATION_MIN_HIT_STOP = "m_MinHitStop";
        public const string FIELD_TIME_DILATION_MIN_IMPULSE_THRESHOLD = "m_MinImpulseThreshold";
        public const string FIELD_TIME_DILATION_ENABLE_DEBUG_LOG = "m_EnableDebugLog";

        #endregion

        #region Field Names - DamageFlashSystem

        public const string FIELD_DAMAGE_FLASH_COLOR = "m_FlashColor";
        public const string FIELD_DAMAGE_FLASH_DURATION = "m_FlashDuration";
        public const string FIELD_DAMAGE_FLASH_MIN_DAMAGE_THRESHOLD = "m_MinDamageThreshold";
        public const string FIELD_DAMAGE_FLASH_ENABLE_DEBUG_LOG = "m_EnableDebugLog";

        #endregion

        #region Property Names - GizmosVisualizationManager

        public const string PROPERTY_VISUALIZATION_ENABLE_ALL = "enableAllVisualizations";
        public const string PROPERTY_VISUALIZATION_SHOW_MOVE_TARGETS = "showMoveTargets";
        public const string PROPERTY_VISUALIZATION_SHOW_MOVE_PATHS = "showMovePaths";
        public const string PROPERTY_VISUALIZATION_SHOW_MOVEMENT_REGIONS = "showMovementRegions";
        public const string PROPERTY_VISUALIZATION_SHOW_ATTACK_RANGES = "showAttackRanges";
        public const string PROPERTY_VISUALIZATION_SHOW_SENSOR_RANGES = "showSensorRanges";
        public const string PROPERTY_VISUALIZATION_SHOW_WALL_RAYS = "showWallRays";
        public const string PROPERTY_VISUALIZATION_SHOW_OPPONENT_LINES = "showOpponentLines";
        public const string PROPERTY_VISUALIZATION_SHOW_AI_DECISION_INFO = "showAIDecisionInfo";

        #endregion

        #region Refresh Settings

        /// <summary>
        /// 场景对象刷新最小间隔（秒）
        /// </summary>
        public const float SCENE_REFRESH_MIN_INTERVAL = 0.5f;

        /// <summary>
        /// AssetDatabase 扫描缓存过期时间（秒）
        /// </summary>
        public const float ASSET_CACHE_EXPIRE_TIME = 5.0f;

        #endregion

        #region Window Settings

        public const float WINDOW_MIN_WIDTH = 800f;
        public const float WINDOW_MIN_HEIGHT = 600f;
        public const float WINDOW_MAX_WIDTH = 2000f;
        public const float WINDOW_MAX_HEIGHT = 2000f;

        #endregion

        #region Default Values

        public const float DEFAULT_AI_AGGRESSIVENESS = 0.7f;
        public const float DEFAULT_AI_DEFENSIVENESS = 0.3f;
        public const float DEFAULT_AI_MOBILITY = 0.4f;
        public const float DEFAULT_AI_COMBO_TENDENCY = 0.4f;
        public const float DEFAULT_HIT_REACTION_FORCE_THRESHOLD = 10.0f;
        public const float DEFAULT_HIT_REACTION_RELAX_DURATION = 0.1f;
        public const float DEFAULT_HIT_REACTION_RECOVER_DURATION = 0.25f;
        public const float DEFAULT_TIME_DILATION_DAMAGE_SENSITIVITY = 0.01f;
        public const float DEFAULT_TIME_DILATION_MAX_HIT_STOP = 0.2f;
        public const float DEFAULT_TIME_DILATION_MIN_HIT_STOP = 0.02f;
        public const float DEFAULT_TIME_DILATION_MIN_IMPULSE_THRESHOLD = 5.0f;
        public const float DEFAULT_DAMAGE_FLASH_DURATION = 0.15f;
        public const float DEFAULT_DAMAGE_FLASH_MIN_DAMAGE_THRESHOLD = 1.0f;

        #endregion
    }
}
#endif


