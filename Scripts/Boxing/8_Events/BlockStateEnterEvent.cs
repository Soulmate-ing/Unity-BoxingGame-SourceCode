using Boxing.Character;

namespace Boxing.Events
{
    /// <summary>
    /// 防御状态进入事件
    /// 
    /// 职责：当 BlockState.Enter() 被调用时，通过 EventBus 发布此事件。
    /// PlayerCharacterController 订阅此事件并执行相应的操作（如降低移动速度）。
    /// </summary>
    public class BlockStateEnterEvent
    {
        #region Public Properties

        /// <summary>
        /// 需要进入防御状态的角色
        /// </summary>
        public CharacterBase Character { get; set; }

        /// <summary>
        /// 防御伤害减免倍率（0.0-1.0）
        /// </summary>
        public float DamageReduction { get; set; }

        /// <summary>
        /// 移动速度倍率（防御状态下移动速度会降低）
        /// </summary>
        public float MovementSpeedMultiplier { get; set; }

        #endregion

        #region Constructor

        /// <summary>
        /// 创建防御状态进入事件
        /// </summary>
        /// <param name="character">角色</param>
        /// <param name="damageReduction">伤害减免倍率</param>
        /// <param name="movementSpeedMultiplier">移动速度倍率</param>
        public BlockStateEnterEvent(CharacterBase character, float damageReduction = 0.5f, float movementSpeedMultiplier = 0.3f)
        {
            Character = character;
            DamageReduction = damageReduction;
            MovementSpeedMultiplier = movementSpeedMultiplier;
        }

        #endregion
    }
}

