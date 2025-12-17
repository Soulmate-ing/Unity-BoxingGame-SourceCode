using UnityEngine;

namespace Boxing.Temp
{
    /// <summary>
    /// 相机稳定器
    /// 
    /// 功能：
    /// - 减少相机摇摆幅度
    /// - 保持相机尽量水平
    /// - 平滑相机运动
    /// - 保持相机水平朝向与角色一致（忽略Y轴位置）
    /// 
    /// 使用方法：
    /// 1. 将此脚本挂载到主摄像头上
    /// 2. 在Inspector中指定角色Transform（或自动从父物体查找）
    /// 3. 调整参数以获得理想的稳定效果
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraStabilizer : MonoBehaviour
    {
        #region 配置参数
        
        [Header("稳定设置")]
        [Tooltip("【已禁用】位置完全跟随父物体，不做修正")]
        [Range(0f, 1f)]
        [SerializeField] private float horizontalStabilization = 0.8f;
        
        [Tooltip("【已禁用】位置完全跟随父物体，不做修正")]
        [Range(0f, 1f)]
        [SerializeField] private float verticalStabilization = 0.9f;
        
        [Tooltip("旋转稳定强度（0-1，值越大越稳定，但响应越慢）")]
        [Range(0f, 1f)]
        [SerializeField] private float rotationStabilization = 0.85f;
        
        [Header("角色对齐")]
        [Tooltip("角色Transform引用（如果为空，将自动从父物体查找）")]
        [SerializeField] private Transform m_CharacterTransform;
        
        [Tooltip("是否启用角色朝向对齐（相机Y轴旋转与角色保持一致）")]
        [SerializeField] private bool enableCharacterAlignment = true;
        
        [Header("水平保持")]
        [Tooltip("是否启用水平保持（强制相机保持水平）")]
        [SerializeField] private bool enableHorizontalLock = true;
        
        [Tooltip("目标水平角度（通常为 0，表示完全水平）")]
        [Range(-10f, 10f)]
        [SerializeField] private float targetHorizontalAngle = 0f;
        
        [Tooltip("水平角度容差（在此范围内不进行修正）")]
        [Range(0f, 5f)]
        [SerializeField] private float horizontalAngleTolerance = 1f;
        
        [Header("平滑设置")]
        [Tooltip("【已禁用】位置完全跟随父物体，不做修正")]
        [Range(0.1f, 50f)]
        [SerializeField] private float positionSmoothSpeed = 10f;
        
        [Tooltip("旋转平滑速度（值越大响应越快）")]
        [Range(0.1f, 50f)]
        [SerializeField] private float rotationSmoothSpeed = 10f;
        
        [Header("限制设置")]
        [Tooltip("【已禁用】位置完全跟随父物体，不做修正")]
        [Range(0f, 5f)]
        [SerializeField] private float maxPositionOffset = 2f;
        
        [Tooltip("最大旋转偏移（限制相机旋转变化幅度，单位：度）")]
        [Range(0f, 30f)]
        [SerializeField] private float maxRotationOffset = 10f;
        
        [Header("调试")]
        [Tooltip("是否启用调试信息")]
        [SerializeField] private bool enableDebugLog = false;
        
        [Tooltip("是否显示调试线（显示稳定前后的位置/旋转）")]
        [SerializeField] private bool showDebugLines = false;
        
        #endregion
        
        #region 私有字段
        
        /// <summary>
        /// 相机组件引用
        /// </summary>
        private Camera m_Camera;
        
        /// <summary>
        /// 上一帧的位置（用于计算速度）
        /// </summary>
        private Vector3 m_PreviousPosition;
        
        /// <summary>
        /// 上一帧的旋转（用于计算角速度）
        /// </summary>
        private Quaternion m_PreviousRotation;
        
        /// <summary>
        /// 平滑后的旋转
        /// </summary>
        private Quaternion m_SmoothedRotation;
        
        /// <summary>
        /// 目标水平旋转（用于水平保持）
        /// </summary>
        private Quaternion m_TargetHorizontalRotation;
        
        /// <summary>
        /// 初始旋转（用于限制偏移）
        /// </summary>
        private Quaternion m_InitialRotation;
        
        /// <summary>
        /// 是否已初始化
        /// </summary>
        private bool m_IsInitialized = false;
        
        #endregion
        
        #region Unity 生命周期
        
        private void Awake()
        {
            // 获取相机组件
            m_Camera = GetComponent<Camera>();
            if (m_Camera == null)
            {
                Debug.LogError("[CameraStabilizer] ❌ 未找到 Camera 组件！");
                enabled = false;
                return;
            }
        }
        
        private void Start()
        {
            Initialize();
        }
        
        private void LateUpdate()
        {
            if (!m_IsInitialized) return;
            
            // 稳定相机
            StabilizeCamera();
        }
        
        private void OnDrawGizmos()
        {
            if (!showDebugLines || !m_IsInitialized) return;
            
            // 绘制当前位置（位置完全跟随父物体）
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, 0.1f);
            
            // 绘制旋转方向（显示相机朝向）
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(transform.position, transform.forward * 2f);
        }
        
        #endregion
        
        #region 初始化
        
        /// <summary>
        /// 初始化稳定器
        /// </summary>
        private void Initialize()
        {
            // 自动查找角色Transform（如果未指定）
            if (m_CharacterTransform == null)
            {
                // 尝试从父物体查找
                Transform parent = transform.parent;
                if (parent != null)
                {
                    m_CharacterTransform = parent;
                }
                else
                {
                    // 如果父物体为空，尝试查找场景中的角色
                    GameObject character = GameObject.FindGameObjectWithTag("Player");
                    if (character != null)
                    {
                        m_CharacterTransform = character.transform;
                    }
                }
                
                if (m_CharacterTransform == null && enableCharacterAlignment)
                {
                    Debug.LogWarning("[CameraStabilizer] ⚠️ 未找到角色Transform，角色朝向对齐功能将不可用！");
                }
            }
            
            // 记录初始旋转状态（仅用于旋转限制）
            m_InitialRotation = transform.rotation;
            
            // 初始化平滑值
            m_SmoothedRotation = transform.rotation;
            m_PreviousPosition = transform.position;
            m_PreviousRotation = transform.rotation;
            
            // 计算目标水平旋转
            CalculateTargetHorizontalRotation();
            
            m_IsInitialized = true;
            
            if (enableDebugLog)
            {
                string characterInfo = m_CharacterTransform != null ? $"角色: {m_CharacterTransform.name}" : "未找到角色";
                Debug.Log($"[CameraStabilizer] ✅ 初始化完成 - 位置完全跟随父物体，旋转: {m_InitialRotation.eulerAngles}, {characterInfo}");
            }
        }
        
        /// <summary>
        /// 计算目标水平旋转
        /// </summary>
        private void CalculateTargetHorizontalRotation()
        {
            // 获取当前旋转的欧拉角
            Vector3 currentEuler = transform.rotation.eulerAngles;
            
            // 保持 Y 轴旋转（水平旋转），将 X 和 Z 设为 0（或目标角度）
            m_TargetHorizontalRotation = Quaternion.Euler(
                targetHorizontalAngle,  // X 轴（俯仰角）
                currentEuler.y,          // Y 轴（水平旋转）
                0f                       // Z 轴（滚转角）
            );
        }
        
        #endregion
        
        #region 稳定逻辑
        
        /// <summary>
        /// 稳定相机
        /// </summary>
        private void StabilizeCamera()
        {
            // 1. 获取当前状态
            Vector3 currentPosition = transform.position;
            Quaternion currentRotation = transform.rotation;
            
            // 2. 位置完全跟随父物体，不做修正
            // 直接使用当前位置，不进行任何稳定化处理
            transform.position = currentPosition;
            
            // 3. 应用角色朝向对齐（Y轴旋转与角色保持一致）
            Quaternion stabilizedRotation = currentRotation;
            if (enableCharacterAlignment && m_CharacterTransform != null)
            {
                stabilizedRotation = ApplyCharacterAlignment(stabilizedRotation);
            }
            
            // 4. 应用旋转稳定
            stabilizedRotation = ApplyRotationStabilization(stabilizedRotation);
            
            // 5. 应用水平保持
            if (enableHorizontalLock)
            {
                stabilizedRotation = ApplyHorizontalLock(stabilizedRotation);
            }
            
            // 6. 应用旋转限制
            stabilizedRotation = ApplyRotationLimits(stabilizedRotation);
            
            // 7. 平滑旋转
            m_SmoothedRotation = Quaternion.Slerp(
                m_SmoothedRotation,
                stabilizedRotation,
                Time.deltaTime * rotationSmoothSpeed
            );
            
            // 8. 应用稳定后的旋转值
            transform.rotation = m_SmoothedRotation;
            
            // 9. 更新上一帧状态（仅用于旋转计算）
            m_PreviousPosition = currentPosition;
            m_PreviousRotation = currentRotation;
            
            // 10. 调试信息
            if (enableDebugLog && Time.frameCount % 60 == 0)
            {
                Vector3 euler = m_SmoothedRotation.eulerAngles;
                Debug.Log($"[CameraStabilizer] 位置: {currentPosition}, " +
                         $"旋转: ({euler.x:F1}, {euler.y:F1}, {euler.z:F1})");
            }
        }
        
        // 【已移除】位置稳定和限制方法 - 位置完全跟随父物体，不做修正
        
        /// <summary>
        /// 应用角色朝向对齐（相机Y轴旋转与角色保持一致，忽略Y轴位置）
        /// </summary>
        private Quaternion ApplyCharacterAlignment(Quaternion currentRotation)
        {
            if (m_CharacterTransform == null) return currentRotation;
            
            // 获取角色和相机的欧拉角
            Vector3 characterEuler = m_CharacterTransform.rotation.eulerAngles;
            Vector3 cameraEuler = currentRotation.eulerAngles;
            
            // 只同步Y轴旋转（水平旋转），保持X轴和Z轴不变
            Vector3 alignedEuler = new Vector3(
                cameraEuler.x,      // 保持相机的俯仰角
                characterEuler.y,    // 使用角色的Y轴旋转（水平旋转）
                cameraEuler.z        // 保持相机的滚转角
            );
            
            return Quaternion.Euler(alignedEuler);
        }
        
        /// <summary>
        /// 应用旋转稳定（减少旋转摇摆）
        /// </summary>
        private Quaternion ApplyRotationStabilization(Quaternion currentRotation)
        {
            // 计算旋转变化
            Quaternion rotationDelta = currentRotation * Quaternion.Inverse(m_PreviousRotation);
            
            // 转换为欧拉角
            Vector3 eulerDelta = rotationDelta.eulerAngles;
            
            // 规范化角度到 -180 到 180 范围
            eulerDelta.x = NormalizeAngle(eulerDelta.x);
            eulerDelta.y = NormalizeAngle(eulerDelta.y);
            eulerDelta.z = NormalizeAngle(eulerDelta.z);
            
            // 应用稳定系数
            eulerDelta *= (1f - rotationStabilization);
            
            // 计算稳定后的旋转
            Vector3 previousEuler = m_PreviousRotation.eulerAngles;
            Vector3 stabilizedEuler = new Vector3(
                previousEuler.x + eulerDelta.x,
                previousEuler.y + eulerDelta.y,
                previousEuler.z + eulerDelta.z
            );
            
            return Quaternion.Euler(stabilizedEuler);
        }
        
        /// <summary>
        /// 应用水平保持（强制保持水平）
        /// </summary>
        private Quaternion ApplyHorizontalLock(Quaternion rotation)
        {
            Vector3 euler = rotation.eulerAngles;
            
            // 检查是否需要修正
            float pitchAngle = NormalizeAngle(euler.x);
            float rollAngle = NormalizeAngle(euler.z);
            
            // 如果俯仰角或滚转角超出容差，进行修正
            if (Mathf.Abs(pitchAngle - targetHorizontalAngle) > horizontalAngleTolerance ||
                Mathf.Abs(rollAngle) > horizontalAngleTolerance)
            {
                // 计算目标旋转（保持 Y 轴旋转）
                Vector3 targetEuler = new Vector3(
                    targetHorizontalAngle,
                    euler.y,
                    0f
                );
                
                // 平滑过渡到目标旋转
                Quaternion targetRotation = Quaternion.Euler(targetEuler);
                return Quaternion.Slerp(rotation, targetRotation, Time.deltaTime * rotationSmoothSpeed);
            }
            
            return rotation;
        }
        
        /// <summary>
        /// 应用旋转限制（防止旋转过大）
        /// </summary>
        private Quaternion ApplyRotationLimits(Quaternion rotation)
        {
            Vector3 euler = rotation.eulerAngles;
            Vector3 initialEuler = m_InitialRotation.eulerAngles;
            
            // 计算旋转偏移
            Vector3 offset = new Vector3(
                NormalizeAngle(euler.x - initialEuler.x),
                NormalizeAngle(euler.y - initialEuler.y),
                NormalizeAngle(euler.z - initialEuler.z)
            );
            
            // 限制偏移幅度
            if (Mathf.Abs(offset.x) > maxRotationOffset)
            {
                offset.x = Mathf.Sign(offset.x) * maxRotationOffset;
            }
            if (Mathf.Abs(offset.y) > maxRotationOffset)
            {
                offset.y = Mathf.Sign(offset.y) * maxRotationOffset;
            }
            if (Mathf.Abs(offset.z) > maxRotationOffset)
            {
                offset.z = Mathf.Sign(offset.z) * maxRotationOffset;
            }
            
            // 计算限制后的旋转
            Vector3 limitedEuler = new Vector3(
                initialEuler.x + offset.x,
                initialEuler.y + offset.y,
                initialEuler.z + offset.z
            );
            
            return Quaternion.Euler(limitedEuler);
        }
        
        /// <summary>
        /// 规范化角度到 -180 到 180 范围
        /// </summary>
        private float NormalizeAngle(float angle)
        {
            while (angle > 180f) angle -= 360f;
            while (angle < -180f) angle += 360f;
            return angle;
        }
        
        #endregion
        
        #region 公共方法
        
        /// <summary>
        /// 重置稳定器（恢复到初始状态）
        /// </summary>
        public void ResetStabilizer()
        {
            m_SmoothedRotation = m_InitialRotation;
            m_PreviousPosition = transform.position;
            m_PreviousRotation = m_InitialRotation;
            CalculateTargetHorizontalRotation();
            
            if (enableDebugLog)
            {
                Debug.Log("[CameraStabilizer] 🔄 稳定器已重置（位置完全跟随父物体）");
            }
        }
        
        /// <summary>
        /// 设置目标水平角度
        /// </summary>
        public void SetTargetHorizontalAngle(float angle)
        {
            targetHorizontalAngle = Mathf.Clamp(angle, -10f, 10f);
            CalculateTargetHorizontalRotation();
        }
        
        #endregion
    }
}

