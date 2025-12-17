using UnityEngine;
using UnityEditor;
using System.IO;
using Boxing.Combat;

namespace Boxing.Editor
{
    /// <summary>
    /// 角色属性预设生成器
    /// 一键生成多个不同类型的角色属性配置（攻击型、防御型、平衡型等）
    /// </summary>
    public class CharacterStatsPresetGenerator : EditorWindow
    {
        private string m_OutputPath = "Assets/Resources/Character_Presets";
        private bool m_GenerateAllPresets = true;
        private bool m_GenerateAttacker = true;
        private bool m_GenerateDefender = true;
        private bool m_GenerateBalanced = true;
        private bool m_GenerateTank = true;
        private bool m_GenerateSpeedster = true;
        private bool m_GenerateGlassCannon = true;
        private bool m_GenerateBeginner = true;
        private bool m_GenerateAdvanced = true;

        [MenuItem("Boxing/角色/生成角色属性预设")]
        public static void ShowWindow()
        {
            CharacterStatsPresetGenerator window = GetWindow<CharacterStatsPresetGenerator>("角色属性预设生成器");
            window.minSize = new Vector2(400, 600);
            window.Show();
        }

        private void OnGUI()
        {
            GUILayout.Label("角色属性预设生成器", EditorStyles.boldLabel);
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
                m_GenerateAttacker = true;
                m_GenerateDefender = true;
                m_GenerateBalanced = true;
                m_GenerateTank = true;
                m_GenerateSpeedster = true;
                m_GenerateGlassCannon = true;
                m_GenerateBeginner = true;
                m_GenerateAdvanced = true;
            }

            EditorGUILayout.Space();
            m_GenerateAttacker = EditorGUILayout.Toggle("攻击型 (Attacker)", m_GenerateAttacker);
            m_GenerateDefender = EditorGUILayout.Toggle("防御型 (Defender)", m_GenerateDefender);
            m_GenerateBalanced = EditorGUILayout.Toggle("平衡型 (Balanced)", m_GenerateBalanced);
            m_GenerateTank = EditorGUILayout.Toggle("坦克型 (Tank)", m_GenerateTank);
            m_GenerateSpeedster = EditorGUILayout.Toggle("速度型 (Speedster)", m_GenerateSpeedster);
            m_GenerateGlassCannon = EditorGUILayout.Toggle("玻璃大炮型 (Glass Cannon)", m_GenerateGlassCannon);
            m_GenerateBeginner = EditorGUILayout.Toggle("新手型 (Beginner)", m_GenerateBeginner);
            m_GenerateAdvanced = EditorGUILayout.Toggle("高手型 (Advanced)", m_GenerateAdvanced);

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("点击下方按钮生成选中的角色属性预设配置。\n预设将保存在指定的输出路径中。", MessageType.Info);

            if (GUILayout.Button("生成角色属性预设", GUILayout.Height(40)))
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

            if (m_GenerateAttacker)
            {
                CreatePreset("AttackerStats", "攻击型角色", CreateAttackerProfile());
                generatedCount++;
            }

            if (m_GenerateDefender)
            {
                CreatePreset("DefenderStats", "防御型角色", CreateDefenderProfile());
                generatedCount++;
            }

            if (m_GenerateBalanced)
            {
                CreatePreset("BalancedStats", "平衡型角色", CreateBalancedProfile());
                generatedCount++;
            }

            if (m_GenerateTank)
            {
                CreatePreset("TankStats", "坦克型角色", CreateTankProfile());
                generatedCount++;
            }

            if (m_GenerateSpeedster)
            {
                CreatePreset("SpeedsterStats", "速度型角色", CreateSpeedsterProfile());
                generatedCount++;
            }

            if (m_GenerateGlassCannon)
            {
                CreatePreset("GlassCannonStats", "玻璃大炮型角色", CreateGlassCannonProfile());
                generatedCount++;
            }

            if (m_GenerateBeginner)
            {
                CreatePreset("BeginnerStats", "新手型角色", CreateBeginnerProfile());
                generatedCount++;
            }

            if (m_GenerateAdvanced)
            {
                CreatePreset("AdvancedStats", "高手型角色", CreateAdvancedProfile());
                generatedCount++;
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("完成", $"成功生成 {generatedCount} 个角色属性预设配置！", "确定");
        }

        private void CreatePreset(string fileName, string displayName, CharacterStatsData data)
        {
            CharacterStatsConfigSO config = ScriptableObject.CreateInstance<CharacterStatsConfigSO>();
            
            // 设置所有属性
            config.MaxStamina = data.MaxStamina;
            config.StaminaRecoveryRate = data.StaminaRecoveryRate;
            config.MaxHealth = data.MaxHealth;
            config.BaseAttack = data.BaseAttack;
            config.BaseDefense = data.BaseDefense;
            config.AttackSpeed = data.AttackSpeed;
            config.MoveSpeed = data.MoveSpeed;
            config.RotationSpeed = data.RotationSpeed;
            config.MoveStaminaCost = data.MoveStaminaCost;
            config.StunResistance = data.StunResistance;
            config.KnockdownResistance = data.KnockdownResistance;
            config.CriticalChance = data.CriticalChance;
            config.CriticalMultiplier = data.CriticalMultiplier;

            string path = Path.Combine(m_OutputPath, $"{fileName}.asset");
            AssetDatabase.CreateAsset(config, path);
            
            Debug.Log($"[CharacterStatsPresetGenerator] ✅ 已生成: {displayName} -> {path}");
        }

        #region 预设配置数据结构

        private struct CharacterStatsData
        {
            public float MaxStamina;
            public float StaminaRecoveryRate;
            public float MaxHealth;
            public float BaseAttack;
            public float BaseDefense;
            public float AttackSpeed;
            public float MoveSpeed;
            public float RotationSpeed;
            public float MoveStaminaCost;
            public float StunResistance;
            public float KnockdownResistance;
            public float CriticalChance;
            public float CriticalMultiplier;
        }

        #endregion

        #region 预设配置创建方法

        private CharacterStatsData CreateAttackerProfile()
        {
            return new CharacterStatsData
            {
                MaxStamina = 120f,
                StaminaRecoveryRate = 12f,
                MaxHealth = 80f,
                BaseAttack = 18f,
                BaseDefense = 3f,
                AttackSpeed = 1.2f,
                MoveSpeed = 3.0f,
                RotationSpeed = 400f,
                MoveStaminaCost = 6f,
                StunResistance = 0.1f,
                KnockdownResistance = 0.1f,
                CriticalChance = 0.2f,
                CriticalMultiplier = 2.5f
            };
        }

        private CharacterStatsData CreateDefenderProfile()
        {
            return new CharacterStatsData
            {
                MaxStamina = 100f,
                StaminaRecoveryRate = 10f,
                MaxHealth = 150f,
                BaseAttack = 8f,
                BaseDefense = 12f,
                AttackSpeed = 0.9f,
                MoveSpeed = 2.0f,
                RotationSpeed = 300f,
                MoveStaminaCost = 4f,
                StunResistance = 0.5f,
                KnockdownResistance = 0.6f,
                CriticalChance = 0.05f,
                CriticalMultiplier = 2.0f
            };
        }

        private CharacterStatsData CreateBalancedProfile()
        {
            return new CharacterStatsData
            {
                MaxStamina = 100f,
                StaminaRecoveryRate = 10f,
                MaxHealth = 100f,
                BaseAttack = 10f,
                BaseDefense = 5f,
                AttackSpeed = 1.0f,
                MoveSpeed = 2.5f,
                RotationSpeed = 360f,
                MoveStaminaCost = 5f,
                StunResistance = 0.0f,
                KnockdownResistance = 0.0f,
                CriticalChance = 0.1f,
                CriticalMultiplier = 2.0f
            };
        }

        private CharacterStatsData CreateTankProfile()
        {
            return new CharacterStatsData
            {
                MaxStamina = 150f,
                StaminaRecoveryRate = 8f,
                MaxHealth = 200f,
                BaseAttack = 6f,
                BaseDefense = 15f,
                AttackSpeed = 0.8f,
                MoveSpeed = 1.8f,
                RotationSpeed = 250f,
                MoveStaminaCost = 3f,
                StunResistance = 0.8f,
                KnockdownResistance = 0.9f,
                CriticalChance = 0.03f,
                CriticalMultiplier = 1.8f
            };
        }

        private CharacterStatsData CreateSpeedsterProfile()
        {
            return new CharacterStatsData
            {
                MaxStamina = 80f,
                StaminaRecoveryRate = 15f,
                MaxHealth = 70f,
                BaseAttack = 12f,
                BaseDefense = 4f,
                AttackSpeed = 1.5f,
                MoveSpeed = 4.5f,
                RotationSpeed = 500f,
                MoveStaminaCost = 8f,
                StunResistance = 0.2f,
                KnockdownResistance = 0.1f,
                CriticalChance = 0.15f,
                CriticalMultiplier = 2.2f
            };
        }

        private CharacterStatsData CreateGlassCannonProfile()
        {
            return new CharacterStatsData
            {
                MaxStamina = 90f,
                StaminaRecoveryRate = 11f,
                MaxHealth = 50f,
                BaseAttack = 25f,
                BaseDefense = 2f,
                AttackSpeed = 1.3f,
                MoveSpeed = 3.5f,
                RotationSpeed = 450f,
                MoveStaminaCost = 7f,
                StunResistance = 0.0f,
                KnockdownResistance = 0.0f,
                CriticalChance = 0.3f,
                CriticalMultiplier = 3.0f
            };
        }

        private CharacterStatsData CreateBeginnerProfile()
        {
            return new CharacterStatsData
            {
                MaxStamina = 80f,
                StaminaRecoveryRate = 8f,
                MaxHealth = 80f,
                BaseAttack = 8f,
                BaseDefense = 4f,
                AttackSpeed = 0.9f,
                MoveSpeed = 2.0f,
                RotationSpeed = 300f,
                MoveStaminaCost = 6f,
                StunResistance = 0.0f,
                KnockdownResistance = 0.0f,
                CriticalChance = 0.05f,
                CriticalMultiplier = 1.8f
            };
        }

        private CharacterStatsData CreateAdvancedProfile()
        {
            return new CharacterStatsData
            {
                MaxStamina = 130f,
                StaminaRecoveryRate = 14f,
                MaxHealth = 120f,
                BaseAttack = 15f,
                BaseDefense = 8f,
                AttackSpeed = 1.3f,
                MoveSpeed = 3.5f,
                RotationSpeed = 500f,
                MoveStaminaCost = 5f,
                StunResistance = 0.3f,
                KnockdownResistance = 0.3f,
                CriticalChance = 0.2f,
                CriticalMultiplier = 2.8f
            };
        }

        #endregion
    }
}

