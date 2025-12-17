using UnityEngine;
using UnityEditor;
using System.IO;
using Boxing.AI.Config;

namespace Boxing.Editor
{
    /// <summary>
    /// AI预设生成器
    /// 一键生成多个不同类型的AI配置（攻击型、防御型、闪避型等）
    /// </summary>
    public class AIPresetGenerator : EditorWindow
    {
        private string m_OutputPath = "Assets/Resources/AI_Presets";
        private bool m_GenerateAllPresets = true;
        private bool m_GenerateAggressive = true;
        private bool m_GenerateDefensive = true;
        private bool m_GenerateEvasive = true;
        private bool m_GenerateBalanced = true;
        private bool m_GenerateBeginner = true;
        private bool m_GenerateAdvanced = true;

        [MenuItem("Boxing/AI/生成AI预设配置")]
        public static void ShowWindow()
        {
            AIPresetGenerator window = GetWindow<AIPresetGenerator>("AI预设生成器");
            window.minSize = new Vector2(400, 500);
            window.Show();
        }

        private void OnGUI()
        {
            GUILayout.Label("AI预设生成器", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            // 输出路径
            EditorGUILayout.LabelField("输出路径:", m_OutputPath);
            if (GUILayout.Button("选择输出路径"))
            {
                string selectedPath = EditorUtility.SaveFolderPanel("选择输出路径", m_OutputPath, "");
                if (!string.IsNullOrEmpty(selectedPath))
                {
                    // 转换为相对路径
                    if (selectedPath.StartsWith(Application.dataPath))
                    {
                        m_OutputPath = "Assets" + selectedPath.Substring(Application.dataPath.Length);
                    }
                    else
                    {
                        EditorUtility.DisplayDialog("错误", "请选择Assets文件夹内的路径", "确定");
                    }
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("预设类型选择:", EditorStyles.boldLabel);

            // 全选/取消全选
            m_GenerateAllPresets = EditorGUILayout.Toggle("全选", m_GenerateAllPresets);
            if (m_GenerateAllPresets)
            {
                m_GenerateAggressive = true;
                m_GenerateDefensive = true;
                m_GenerateEvasive = true;
                m_GenerateBalanced = true;
                m_GenerateBeginner = true;
                m_GenerateAdvanced = true;
            }

            EditorGUILayout.Space();
            m_GenerateAggressive = EditorGUILayout.Toggle("攻击型 (Aggressive)", m_GenerateAggressive);
            m_GenerateDefensive = EditorGUILayout.Toggle("防御型 (Defensive)", m_GenerateDefensive);
            m_GenerateEvasive = EditorGUILayout.Toggle("闪避型 (Evasive)", m_GenerateEvasive);
            m_GenerateBalanced = EditorGUILayout.Toggle("平衡型 (Balanced)", m_GenerateBalanced);
            m_GenerateBeginner = EditorGUILayout.Toggle("新手型 (Beginner)", m_GenerateBeginner);
            m_GenerateAdvanced = EditorGUILayout.Toggle("高手型 (Advanced)", m_GenerateAdvanced);

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("点击下方按钮生成选中的AI预设配置。\n预设将保存在指定的输出路径中。", MessageType.Info);

            if (GUILayout.Button("生成AI预设", GUILayout.Height(40)))
            {
                GeneratePresets();
            }
        }

        private void GeneratePresets()
        {
            // 确保输出目录存在
            if (!Directory.Exists(m_OutputPath))
            {
                Directory.CreateDirectory(m_OutputPath);
            }

            int generatedCount = 0;

            if (m_GenerateAggressive)
            {
                CreatePreset("AggressiveAI", "攻击型AI", CreateAggressiveProfile());
                generatedCount++;
            }

            if (m_GenerateDefensive)
            {
                CreatePreset("DefensiveAI", "防御型AI", CreateDefensiveProfile());
                generatedCount++;
            }

            if (m_GenerateEvasive)
            {
                CreatePreset("EvasiveAI", "闪避型AI", CreateEvasiveProfile());
                generatedCount++;
            }

            if (m_GenerateBalanced)
            {
                CreatePreset("BalancedAI", "平衡型AI", CreateBalancedProfile());
                generatedCount++;
            }

            if (m_GenerateBeginner)
            {
                CreatePreset("BeginnerAI", "新手型AI", CreateBeginnerProfile());
                generatedCount++;
            }

            if (m_GenerateAdvanced)
            {
                CreatePreset("AdvancedAI", "高手型AI", CreateAdvancedProfile());
                generatedCount++;
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("完成", $"成功生成 {generatedCount} 个AI预设配置！", "确定");
        }

        private void CreatePreset(string fileName, string displayName, DifficultyProfile profile)
        {
            AIBehaviorConfigSO config = ScriptableObject.CreateInstance<AIBehaviorConfigSO>();
            
            // 设置基础距离参数
            config.targetAttackRange = 0.85f;
            config.minAttackRange = 0.7f;
            config.maxAttackRange = 1.0f;
            config.minSeparationDistance = 0.6f;

            // 设置难度配置
            config.difficultyProfile = profile;

            // 设置环绕行为参数
            config.circlingProbability = 0.3f;
            config.minCirclingRange = 0.6f;
            config.maxCirclingRange = 1.2f;
            config.circlingDistance = 1.0f;
            config.circlingCooldown = 2.0f;

            // 设置其他参数
            config.patienceGrowthRate = 2.0f;
            config.maxPatience = 20f;
            config.actionHistorySize = 5;

            string path = Path.Combine(m_OutputPath, $"{fileName}.asset");
            AssetDatabase.CreateAsset(config, path);
            
            Debug.Log($"[AIPresetGenerator] ✅ 已生成: {displayName} -> {path}");
        }

        #region 预设配置创建方法

        private DifficultyProfile CreateAggressiveProfile()
        {
            return new DifficultyProfile
            {
                // 基础机能：高旋转速度，快速决策
                rotationSpeed = 6.0f,
                decisionInterval = 2.0f,
                executionTolerance = new Vector2(0.15f, 0.25f),

                // 战术智商：高确认能力，低防御精度
                hitConfirmChance = 0.7f,
                defensePrecision = 0.3f,
                staminaConservation = 0.2f,

                // 性格倾向：高攻击，低防御，中等移动
                aggressiveness = 0.9f,
                defensiveness = 0.1f,
                movementTendency = 0.5f,
                comboTendency = 0.8f,
                feintFrequency = 0.3f,
                panicThreshold = 0.15f
            };
        }

        private DifficultyProfile CreateDefensiveProfile()
        {
            return new DifficultyProfile
            {
                // 基础机能：中等旋转速度，较慢决策
                rotationSpeed = 4.0f,
                decisionInterval = 3.5f,
                executionTolerance = new Vector2(0.25f, 0.35f),

                // 战术智商：中等确认能力，高防御精度
                hitConfirmChance = 0.5f,
                defensePrecision = 0.8f,
                staminaConservation = 0.5f,

                // 性格倾向：低攻击，高防御，低移动
                aggressiveness = 0.3f,
                defensiveness = 0.9f,
                movementTendency = 0.2f,
                comboTendency = 0.2f,
                feintFrequency = 0.1f,
                panicThreshold = 0.3f
            };
        }

        private DifficultyProfile CreateEvasiveProfile()
        {
            return new DifficultyProfile
            {
                // 基础机能：高旋转速度，快速决策
                rotationSpeed = 7.0f,
                decisionInterval = 2.5f,
                executionTolerance = new Vector2(0.2f, 0.3f),

                // 战术智商：中等确认能力，中等防御精度
                hitConfirmChance = 0.5f,
                defensePrecision = 0.5f,
                staminaConservation = 0.4f,

                // 性格倾向：中等攻击，中等防御，高移动
                aggressiveness = 0.5f,
                defensiveness = 0.5f,
                movementTendency = 0.9f,
                comboTendency = 0.4f,
                feintFrequency = 0.4f,
                panicThreshold = 0.2f
            };
        }

        private DifficultyProfile CreateBalancedProfile()
        {
            return new DifficultyProfile
            {
                // 基础机能：标准配置
                rotationSpeed = 5.0f,
                decisionInterval = 3.0f,
                executionTolerance = new Vector2(0.2f, 0.3f),

                // 战术智商：平衡配置
                hitConfirmChance = 0.5f,
                defensePrecision = 0.5f,
                staminaConservation = 0.3f,

                // 性格倾向：平衡配置
                aggressiveness = 0.6f,
                defensiveness = 0.4f,
                movementTendency = 0.5f,
                comboTendency = 0.5f,
                feintFrequency = 0.2f,
                panicThreshold = 0.2f
            };
        }

        private DifficultyProfile CreateBeginnerProfile()
        {
            return new DifficultyProfile
            {
                // 基础机能：低旋转速度，慢决策
                rotationSpeed = 3.0f,
                decisionInterval = 4.0f,
                executionTolerance = new Vector2(0.3f, 0.4f),

                // 战术智商：低确认能力，低防御精度
                hitConfirmChance = 0.3f,
                defensePrecision = 0.3f,
                staminaConservation = 0.4f,

                // 性格倾向：低攻击，低防御，低移动
                aggressiveness = 0.4f,
                defensiveness = 0.3f,
                movementTendency = 0.3f,
                comboTendency = 0.2f,
                feintFrequency = 0.1f,
                panicThreshold = 0.3f
            };
        }

        private DifficultyProfile CreateAdvancedProfile()
        {
            return new DifficultyProfile
            {
                // 基础机能：极高旋转速度，极快决策
                rotationSpeed = 8.0f,
                decisionInterval = 1.5f,
                executionTolerance = new Vector2(0.1f, 0.2f),

                // 战术智商：高确认能力，高防御精度
                hitConfirmChance = 0.9f,
                defensePrecision = 0.9f,
                staminaConservation = 0.2f,

                // 性格倾向：高攻击，高防御，高移动
                aggressiveness = 0.8f,
                defensiveness = 0.7f,
                movementTendency = 0.8f,
                comboTendency = 0.9f,
                feintFrequency = 0.5f,
                panicThreshold = 0.1f
            };
        }

        #endregion
    }
}

