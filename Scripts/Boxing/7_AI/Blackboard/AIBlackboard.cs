using UnityEngine;
using System.Collections.Generic;
using Boxing.Character;

namespace Boxing.AI.Blackboard
{
    /// <summary>
    /// AI 黑板（统一数据源）
    /// 
    /// 职责：
    /// - 统一存储所有感知数据
    /// - 作为感知层、决策层、执行层之间的数据桥梁
    /// - 降低系统耦合度，便于测试和维护
    /// 
    /// 设计原则：
    /// - Sensor负责更新Blackboard，不负责判断
    /// - 决策层和执行层从Blackboard读取数据，不直接访问CharacterBase
    /// - 所有感知数据统一存储在Blackboard中
    /// </summary>
    public class AIBlackboard
    {
        // ========== 距离相关数据 ==========
        /// <summary>
        /// 敌人距离（米）
        /// </summary>
        public float enemyDistance { get; set; }
        
        /// <summary>
        /// 最佳攻击距离（米）
        /// </summary>
        public float bestAttackRange { get; set; }
        
        // ========== 状态相关数据 ==========
        /// <summary>
        /// 体力百分比（0-1）
        /// </summary>
        public float stamina { get; set; }
        
        /// <summary>
        /// 血量百分比（0-1）
        /// </summary>
        public float healthPercentage { get; set; }
        
        // ========== 朝向相关数据 ==========
        /// <summary>
        /// 朝向评分（0-1，1表示完全朝向敌人）
        /// </summary>
        public float facingScore { get; set; }
        
        /// <summary>
        /// 与对手的角度偏差（0度=正对，180度=背对）
        /// </summary>
        public float angleToOpponent { get; set; }
        
        // ========== 自身状态 ==========
        /// <summary>
        /// 是否处于硬直状态
        /// </summary>
        public bool isStunned { get; set; }
        
        /// <summary>
        /// 是否被击倒
        /// </summary>
        public bool isKO { get; set; }
        
        /// <summary>
        /// 是否正在格挡
        /// </summary>
        public bool isBlocking { get; set; }
        
        // ========== 环境感知（墙壁检测）==========
        /// <summary>
        /// 前方是否有墙
        /// </summary>
        public bool hasWallFwd { get; set; }
        
        /// <summary>
        /// 后方是否有墙
        /// </summary>
        public bool hasWallBack { get; set; }
        
        /// <summary>
        /// 左侧是否有墙
        /// </summary>
        public bool hasWallLeft { get; set; }
        
        /// <summary>
        /// 右侧是否有墙
        /// </summary>
        public bool hasWallRight { get; set; }
        
        // ========== 时间记录 ==========
        /// <summary>
        /// 上一次动作结束的时间点（用于计算空闲时长）
        /// </summary>
        public float lastActionTime { get; set; }
        
        /// <summary>
        /// 上一次受击的时间点
        /// </summary>
        public float lastHitTime { get; set; }
        
        /// <summary>
        /// 当前状态进入的时间点
        /// </summary>
        public float stateEnterTime { get; set; }
        
        // ========== 动作相关 ==========
        /// <summary>
        /// 当前正在执行的动作名称
        /// </summary>
        public string currentAction { get; set; }
        
        /// <summary>
        /// 上一个执行的动作名称
        /// </summary>
        public string previousAction { get; set; }
        
        // ========== 移动相关 ==========
        /// <summary>
        /// 是否正在移动
        /// </summary>
        public bool isMoving { get; set; }
        
        /// <summary>
        /// 当前目标位置（如果正在移动）
        /// </summary>
        public Vector3? currentTargetPosition { get; set; }
        
        /// <summary>
        /// 移动开始的时间点
        /// </summary>
        public float movementStartTime { get; set; }
        
        // ========== 距离调整状态 ==========
        /// <summary>
        /// 是否正在调整距离
        /// </summary>
        public bool isAdjustingRange { get; set; }
        
        /// <summary>
        /// 距离调整开始的时间点
        /// </summary>
        public float rangeAdjustmentStartTime { get; set; }
        
        // ========== 动作历史 ==========
        /// <summary>
        /// 最近动作历史记录
        /// </summary>
        public Queue<string> lastActions { get; set; }
        
        // ========== 玩家AI专属 ==========
        /// <summary>
        /// 玩家AI语音意图
        /// </summary>
        public string playerVoiceIntent { get; set; }
        
        // ========== 威胁相关数据 ==========
        /// <summary>
        /// 威胁等级（0-1，1表示极高威胁）
        /// </summary>
        public float threatLevel { get; set; }
        
        /// <summary>
        /// 目标速度（对手移动速度）
        /// </summary>
        public Vector3 targetVelocity { get; set; }
        
        // ========== 控制标志 ==========
        /// <summary>
        /// 是否被打断（用于中断距离调整等操作）
        /// </summary>
        public bool interrupted { get; set; }
        
        /// <summary>
        /// 上一帧是否命中敌人
        /// </summary>
        public bool didHitEnemyLastFrame { get; set; }
        
        /// <summary>
        /// 构造函数
        /// </summary>
        public AIBlackboard()
        {
            lastActions = new Queue<string>();
            Reset();
        }
        
        /// <summary>
        /// 重置所有数据
        /// </summary>
        public void Reset()
        {
            enemyDistance = 0f;
            bestAttackRange = 0.85f;
            stamina = 1f;
            healthPercentage = 1f;
            facingScore = 0f;
            angleToOpponent = 0f;
            isStunned = false;
            isKO = false;
            isBlocking = false;
            hasWallFwd = false;
            hasWallBack = false;
            hasWallLeft = false;
            hasWallRight = false;
            lastActionTime = 0f;
            lastHitTime = 0f;
            stateEnterTime = 0f;
            currentAction = null;
            previousAction = null;
            isMoving = false;
            currentTargetPosition = null;
            movementStartTime = 0f;
            isAdjustingRange = false;
            rangeAdjustmentStartTime = 0f;
            lastActions.Clear();
            playerVoiceIntent = null;
            threatLevel = 0f;
            targetVelocity = Vector3.zero;
            interrupted = false;
            didHitEnemyLastFrame = false;
        }
        
    }
}
