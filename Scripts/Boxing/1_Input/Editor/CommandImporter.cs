using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Text;
using BoxingAI.Input.Data;

namespace BoxingAI.Input.Editor
{
    /// <summary>
    /// 命令导入器（Editor 工具）
    /// 
    /// 职责：
    /// - 将 CSV/Excel 数据导入 ScriptableObject
    /// - 自动更新 MainCommandRegistry
    /// 
    /// 输入/输出：
    /// - 输入：CSV 文件
    /// - 输出：CommandDefinitionSO ScriptableObject, MainCommandRegistrySO
    /// 
    /// 限制：
    /// - 支持竖线分隔多关键词，中文编码注意
    /// - 仅 Editor 使用，不参与运行时逻辑
    /// </summary>
    public class CommandImporter : EditorWindow
    {
        private string csvFilePath = "";
        private CommandRegistrySO targetRegistry;
        private string importStatus = "";
        
        [MenuItem("BoxingAI/命令系统/导入命令 CSV")]
        public static void ShowWindow()
        {
            GetWindow<CommandImporter>("命令导入器");
        }
        
        private void OnGUI()
        {
            GUILayout.Label("命令导入器", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            
            // CSV 文件路径
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("CSV 文件路径:", GUILayout.Width(120));
            csvFilePath = EditorGUILayout.TextField(csvFilePath);
            if (GUILayout.Button("浏览", GUILayout.Width(60)))
            {
                string path = EditorUtility.OpenFilePanel("选择 CSV 文件", "", "csv");
                if (!string.IsNullOrEmpty(path))
                {
                    csvFilePath = path;
                }
            }
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.Space();
            
            // 目标注册表
            targetRegistry = EditorGUILayout.ObjectField("目标注册表:", targetRegistry, typeof(CommandRegistrySO), false) as CommandRegistrySO;
            
            if (targetRegistry == null)
            {
                EditorGUILayout.HelpBox("请先创建或选择一个 CommandRegistrySO ScriptableObject", MessageType.Warning);
                if (GUILayout.Button("创建新注册表"))
                {
                    CreateNewRegistry();
                }
            }
            
            EditorGUILayout.Space();
            
            // 导入按钮
            GUI.enabled = !string.IsNullOrEmpty(csvFilePath) && targetRegistry != null && File.Exists(csvFilePath);
            if (GUILayout.Button("导入 CSV", GUILayout.Height(30)))
            {
                ImportCSV();
            }
            GUI.enabled = true;
            
            EditorGUILayout.Space();
            
            // 状态显示
            if (!string.IsNullOrEmpty(importStatus))
            {
                EditorGUILayout.HelpBox(importStatus, MessageType.Info);
            }
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("CSV 格式说明:", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "CSV 格式要求：\n" +
                "第一行：表头（CommandID, Description, Keywords, PinyinPatterns, Priority, LocalOnly, ParameterDescription, Examples）\n" +
                "后续行：数据行\n" +
                "Keywords、PinyinPatterns 和 Examples 使用 | 分隔多个值\n" +
                "Priority 为 0-100 的整数\n" +
                "LocalOnly 为 true/false\n" +
                "Examples 为可选字段，如果为空则从 Keywords 自动生成\n" +
                "编码：UTF-8",
                MessageType.Info
            );
        }
        
        /// <summary>
        /// 创建新注册表
        /// </summary>
        private void CreateNewRegistry()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "创建命令注册表",
                "CommandRegistrySO",
                "asset",
                "选择保存位置"
            );
            
            if (!string.IsNullOrEmpty(path))
            {
                CommandRegistrySO registry = CreateInstance<CommandRegistrySO>();
                AssetDatabase.CreateAsset(registry, path);
                AssetDatabase.SaveAssets();
                targetRegistry = registry;
                EditorUtility.DisplayDialog("成功", "注册表已创建", "确定");
            }
        }
        
        /// <summary>
        /// 导入 CSV
        /// </summary>
        private void ImportCSV()
        {
            if (string.IsNullOrEmpty(csvFilePath) || !File.Exists(csvFilePath))
            {
                importStatus = "错误：CSV 文件不存在";
                return;
            }
            
            if (targetRegistry == null)
            {
                importStatus = "错误：未选择目标注册表";
                return;
            }
            
            try
            {
                // 检查文件是否被占用
                if (!IsFileAvailable(csvFilePath))
                {
                    importStatus = "错误：CSV 文件正在被其他程序使用（如 Excel、记事本等），请先关闭文件再重试";
                    EditorUtility.DisplayDialog("文件被占用", 
                        "CSV 文件正在被其他程序使用。\n\n请：\n1. 关闭所有打开该文件的程序（Excel、记事本等）\n2. 重新点击导入按钮", 
                        "确定");
                    return;
                }
                
                // 读取 CSV 文件（使用 FileShare.ReadWrite 允许其他程序读取）
                string[] lines;
                try
                {
                    lines = File.ReadAllLines(csvFilePath, Encoding.UTF8);
                }
                catch (System.IO.IOException ex)
                {
                    if (ex.Message.Contains("Sharing violation") || ex.Message.Contains("另一个程序"))
                    {
                        importStatus = "错误：CSV 文件正在被其他程序使用，请先关闭文件";
                        EditorUtility.DisplayDialog("文件被占用", 
                            "无法读取 CSV 文件，文件可能正在被其他程序使用。\n\n请：\n1. 关闭所有打开该文件的程序（Excel、记事本等）\n2. 确保文件没有被设置为只读\n3. 重新点击导入按钮", 
                            "确定");
                        return;
                    }
                    throw; // 重新抛出其他类型的 IOException
                }
                
                if (lines.Length < 2)
                {
                    importStatus = "错误：CSV 文件至少需要表头和数据行";
                    return;
                }
                
                // 解析表头
                string[] headers = ParseCSVLine(lines[0]);
                Dictionary<string, int> headerIndex = new Dictionary<string, int>();
                for (int i = 0; i < headers.Length; i++)
                {
                    headerIndex[headers[i].Trim()] = i;
                }
                
                // 验证必需字段
                string[] requiredFields = { "CommandID", "Description" };
                foreach (string field in requiredFields)
                {
                    if (!headerIndex.ContainsKey(field))
                    {
                        importStatus = $"错误：缺少必需字段 {field}";
                        return;
                    }
                }
                
                // 解析数据行
                List<CommandDefinitionSO> newCommands = new List<CommandDefinitionSO>();
                int successCount = 0;
                int errorCount = 0;
                
                for (int i = 1; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i]))
                    {
                        continue; // 跳过空行
                    }
                    
                    try
                    {
                        string[] values = ParseCSVLine(lines[i]);
                        
                        if (values.Length == 0)
                        {
                            continue;
                        }
                        
                        // 获取字段值
                        string commandID = GetFieldValue(values, headerIndex, "CommandID");
                        string description = GetFieldValue(values, headerIndex, "Description");
                        
                        if (string.IsNullOrEmpty(commandID) || string.IsNullOrEmpty(description))
                        {
                            errorCount++;
                            Debug.LogWarning($"[CommandImporter] 第 {i + 1} 行：CommandID 或 Description 为空，跳过");
                            continue;
                        }
                        
                        // 创建 CommandDefinitionSO
                        CommandDefinitionSO cmd = CreateInstance<CommandDefinitionSO>();
                        cmd.commandID = commandID;
                        cmd.descriptionForAI = description;
                        cmd.keywords = GetFieldValue(values, headerIndex, "Keywords", "");
                        cmd.pinyinPatterns = GetFieldValue(values, headerIndex, "PinyinPatterns", "");
                        
                        // 解析 Priority
                        string priorityStr = GetFieldValue(values, headerIndex, "Priority", "50");
                        if (int.TryParse(priorityStr, out int priority))
                        {
                            cmd.priority = Mathf.Clamp(priority, 0, 100);
                        }
                        else
                        {
                            cmd.priority = 50;
                        }
                        
                        // 解析 LocalOnly
                        string localOnlyStr = GetFieldValue(values, headerIndex, "LocalOnly", "false");
                        cmd.localOnly = localOnlyStr.Equals("true", System.StringComparison.OrdinalIgnoreCase);
                        
                        // 解析 ParameterDescription
                        cmd.parameterDescription = GetFieldValue(values, headerIndex, "ParameterDescription", "");
                        
                        // 解析 Examples（新增字段）
                        cmd.examples = GetFieldValue(values, headerIndex, "Examples", "");
                        
                        newCommands.Add(cmd);
                        successCount++;
                    }
                    catch (System.Exception ex)
                    {
                        errorCount++;
                        Debug.LogError($"[CommandImporter] 第 {i + 1} 行解析失败: {ex.Message}");
                    }
                }
                
                // 更新注册表
                Undo.RecordObject(targetRegistry, "Import Commands from CSV");
                targetRegistry.allCommands = newCommands;
                targetRegistry.lastUpdateTime = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                targetRegistry.MarkCacheDirty();
                
                // 保存资源
                EditorUtility.SetDirty(targetRegistry);
                
                // 保存每个 CommandDefinitionSO 为独立资源（可选）
                string registryPath = AssetDatabase.GetAssetPath(targetRegistry);
                string registryDir = Path.GetDirectoryName(registryPath);
                
                // 确保使用 Unity 资源路径格式（使用 '/' 分隔符）
                registryDir = registryDir.Replace('\\', '/');
                string commandsDir = $"{registryDir}/Commands";
                
                // 确保 Commands 文件夹存在
                if (!AssetDatabase.IsValidFolder(commandsDir))
                {
                    // 使用 AssetDatabase 创建文件夹（需要父文件夹和子文件夹名）
                    string parentFolder = registryDir;
                    string folderName = "Commands";
                    AssetDatabase.CreateFolder(parentFolder, folderName);
                }
                
                foreach (var cmd in newCommands)
                {
                    // 直接使用 Unity 资源路径格式
                    string cmdPath = $"{commandsDir}/{cmd.commandID}.asset";
                    
                    // 如果已存在，先删除
                    if (AssetDatabase.LoadAssetAtPath<CommandDefinitionSO>(cmdPath) != null)
                    {
                        AssetDatabase.DeleteAsset(cmdPath);
                    }
                    
                    AssetDatabase.CreateAsset(cmd, cmdPath);
                }
                
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                
                importStatus = $"导入完成！成功: {successCount}, 失败: {errorCount}";
                EditorUtility.DisplayDialog("导入完成", importStatus, "确定");
            }
            catch (System.Exception ex)
            {
                importStatus = $"导入失败: {ex.Message}";
                Debug.LogError($"[CommandImporter] {importStatus}\n{ex.StackTrace}");
            }
        }
        
        /// <summary>
        /// 解析 CSV 行（简单实现，支持引号内的逗号）
        /// </summary>
        private string[] ParseCSVLine(string line)
        {
            List<string> fields = new List<string>();
            bool inQuotes = false;
            StringBuilder currentField = new StringBuilder();
            
            foreach (char c in line)
            {
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes)
                {
                    fields.Add(currentField.ToString().Trim());
                    currentField.Clear();
                }
                else
                {
                    currentField.Append(c);
                }
            }
            
            // 添加最后一个字段
            fields.Add(currentField.ToString().Trim());
            
            return fields.ToArray();
        }
        
        /// <summary>
        /// 获取字段值
        /// </summary>
        private string GetFieldValue(string[] values, Dictionary<string, int> headerIndex, string fieldName, string defaultValue = "")
        {
            if (headerIndex.TryGetValue(fieldName, out int index) && index < values.Length)
            {
                return values[index];
            }
            return defaultValue;
        }
        
        /// <summary>
        /// 检查文件是否可用（未被其他程序占用）
        /// </summary>
        private bool IsFileAvailable(string filePath)
        {
            if (!File.Exists(filePath))
            {
                return false;
            }
            
            try
            {
                // 尝试以读写模式打开文件
                using (FileStream fs = File.Open(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    // 如果成功打开，说明文件可用
                    return true;
                }
            }
            catch (System.IO.IOException)
            {
                // 如果抛出 IOException，说明文件被占用
                return false;
            }
            catch (System.UnauthorizedAccessException)
            {
                // 如果抛出 UnauthorizedAccessException，说明文件是只读的或被保护
                return false;
            }
        }
    }
}

