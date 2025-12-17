using System;
using UnityEngine;
using Boxing.Data;

namespace Boxing.Animation
{
    /// <summary>
    /// 动画时间线管理器 (纯逻辑类)
    ///
    /// 这是物理系统的**"权威时钟"**。它解决了 Unity 中动画（Update）和物理（FixedUpdate）不同步的核心难题。
    ///
    /// 职责：
    /// - 计时：记录动作执行了多少秒 (_elapsedTime)
    /// - 翻译：读取 ActionConfigSO 里的百分比数据（如 ActiveStartRatio），算出当前是哪个 PhaseType
    /// - 计算归一化时间：提供 NormalizedTime (0.0-1.0) 用于采样 MusclePowerCurve
    /// - 通知：通过事件告诉 AttackState 何时结束，告诉 HitDetector 何时开启
    ///
    /// 它连接了什么：
    /// - 输入：ActionConfigSO (数据), Time.deltaTime (时间)
    /// - 输出：PhaseType, NormalizedTime, Events (OnActionCompleted, OnPhaseChanged)
    ///
    /// 【当前使用的系统】：
    /// - 物理混合控制：通过 MusclesPower 控制（在 HybridAnimationPhysicsController 中）
    /// - 采样曲线：使用 NormalizedTime 采样 MusclePowerCurve
    /// - RagdollBlend：始终保持 1.0（确保碰撞体始终有效）
    /// </summary>
    public class AnimationTimelineManager
    {
        #region 核心输出与事件

        /// <summary>
        /// 当前阶段
        /// </summary>
        public PhaseType CurrentPhase { get; private set; } = PhaseType.None;

        /// <summary>
        /// 物理权重 (0.0 ~ 1.0)
        /// 
        /// 【已弃用】此属性已不再用于控制物理混合系统。
        /// 
        /// 【当前使用的系统】：
        /// - 物理混合通过 MusclesPower 控制（在 HybridAnimationPhysicsController 中）
        /// - RagdollBlend 始终保持 1.0（确保碰撞体始终有效）
        /// - 使用 NormalizedTime 采样 MusclePowerCurve 来动态调整 MusclesPower
        /// 
        /// 【保留原因】：向后兼容，部分编辑器工具可能仍在使用
        /// </summary>
        [System.Obsolete("PhysicsWeight 已弃用。当前使用 MusclesPower 系统控制物理混合。请使用 NormalizedTime 采样 MusclePowerCurve。")]
        public float PhysicsWeight { get; private set; } = 0.0f;
        
        /// <summary>
        /// 归一化时间 (0.0 ~ 1.0)，表示当前动作的进度
        /// 用于采样 MusclePowerCurve 等时间曲线
        /// </summary>
        public float NormalizedTime { get; private set; } = 0.0f;

        /// <summary>
        /// 当阶段切换时触发 (如: Startup -> Active)
        /// </summary>
        public event Action<PhaseType> OnPhaseChanged;

        /// <summary>
        /// 当动作彻底结束时触发 (通知 AttackState 退出)
        /// </summary>
        public event Action OnActionCompleted;

        #endregion

        #region 内部状态

        /// <summary>
        /// 当前动作配置
        /// </summary>
        private ActionConfigSO _currentConfig;

        /// <summary>
        /// 已流逝的时间
        /// </summary>
        private float _elapsedTime;

        #endregion

        #region 控制方法 (供 HybridController 调用)

        /// <summary>
        /// 启动动作
        /// </summary>
        /// <param name="config">动作配置</param>
        public void StartAction(ActionConfigSO config)
        {
            if (config == null) return;

            _currentConfig = config;
            _elapsedTime = 0f;
            NormalizedTime = 0f;

            // 立即进入启动阶段
            SetPhase(PhaseType.Startup);
            // 【已弃用】PhysicsWeight 不再使用，保留仅用于向后兼容
            #pragma warning disable CS0618 // 忽略弃用警告
            PhysicsWeight = 0f;
            #pragma warning restore CS0618
        }

        /// <summary>
        /// 停止动作
        /// </summary>
        public void StopAction()
        {
            _currentConfig = null;
            _elapsedTime = 0f;
            NormalizedTime = 0f;
            SetPhase(PhaseType.None);
            // 【已弃用】PhysicsWeight 不再使用，保留仅用于向后兼容
            #pragma warning disable CS0618 // 忽略弃用警告
            PhysicsWeight = 1f;
            #pragma warning restore CS0618
        }

        /// <summary>
        /// 更新时间线（在 HybridController 的 Update 中每帧调用）
        /// </summary>
        /// <param name="deltaTime">时间增量</param>
        public void UpdateTimeline(float deltaTime)
        {
            if (CurrentPhase == PhaseType.None || _currentConfig == null) return;

            _elapsedTime += deltaTime;
            float duration = _currentConfig.ActionDuration;

            // 防止配置错误导致的除以零
            if (duration <= 0.001f)
            {
                CompleteAction();
                return;
            }

            // 计算进度 (0.0 ~ 1.0)
            float progress = Mathf.Clamp01(_elapsedTime / duration);
            
            // 更新归一化时间（供外部采样曲线使用）
            NormalizedTime = progress;

            // --- 核心逻辑：计算阶段与权重 ---
            UpdatePhaseAndWeight(progress);

            // --- 结束检查 ---
            if (_elapsedTime >= duration)
            {
                CompleteAction();
            }
        }

        #endregion

        #region 计算逻辑 (私有)

        /// <summary>
        /// 更新阶段（物理权重计算已弃用）
        /// 
        /// 【当前实现】：
        /// - 根据 ActiveStartRatio 和 ActiveEndRatio 划分阶段（Startup/Active/Recovery）
        /// - 阶段信息通过 CurrentPhase 和 OnPhaseChanged 事件提供
        /// - 物理混合控制由 HybridAnimationPhysicsController 通过 MusclesPower 实现
        /// 
        /// 【已弃用】：
        /// - PhysicsWeight 计算（保留仅用于向后兼容）
        /// </summary>
        /// <param name="progress">动作进度 (0.0 ~ 1.0)</param>
        private void UpdatePhaseAndWeight(float progress)
        {
            // 从配置读取关键时间点
            float startRatio = _currentConfig.ActiveStartRatio; // e.g. 0.3
            float endRatio = _currentConfig.ActiveEndRatio;     // e.g. 0.7

            PhaseType nextPhase = CurrentPhase;
            
            // 【已弃用】PhysicsWeight 计算（保留仅用于向后兼容）
            float nextWeight = 0f;

            // A. 阶段判定（当前使用的逻辑）
            if (progress < startRatio)
            {
                nextPhase = PhaseType.Startup;
                // 【已弃用】权重计算保留用于向后兼容
                nextWeight = (startRatio > 0) ? (progress / startRatio) : 1f;
            }
            else if (progress < endRatio)
            {
                nextPhase = PhaseType.Active;
                // 【已弃用】权重计算保留用于向后兼容
                nextWeight = 1.0f;
            }
            else
            {
                nextPhase = PhaseType.Recovery;
                // 【已弃用】权重计算保留用于向后兼容
                float recoveryLen = 1.0f - endRatio;
                float recoveryProg = (recoveryLen > 0) ? (progress - endRatio) / recoveryLen : 1f;
                nextWeight = 1.0f - recoveryProg;
            }

            // B. 应用变化
            if (nextPhase != CurrentPhase)
            {
                SetPhase(nextPhase);
            }
            
            // 【已弃用】PhysicsWeight 设置（保留仅用于向后兼容）
            #pragma warning disable CS0618 // 忽略弃用警告
            PhysicsWeight = Mathf.Clamp01(nextWeight);
            #pragma warning restore CS0618
        }

        /// <summary>
        /// 设置阶段并触发事件
        /// </summary>
        /// <param name="phase">新阶段</param>
        private void SetPhase(PhaseType phase)
        {
            CurrentPhase = phase;
            OnPhaseChanged?.Invoke(phase);
        }

        /// <summary>
        /// 完成动作
        /// </summary>
        private void CompleteAction()
        {
            SetPhase(PhaseType.None);
            OnActionCompleted?.Invoke();
        }

        #endregion
    }
}
