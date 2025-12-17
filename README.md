# 🥊 VR 格斗游戏 - 项目源码 (Code Only)

⚠️ **说明**：本仓库仅包含项目核心脚本，不含美术资源与场景文件。本项目由双人开发，**我（chenziqiong）主要负责 AI 决策系统与语音交互模块**。

## 📋 项目简介

这是一个基于 Unity 开发的 VR 格斗游戏项目，核心特色包括：
- **Utility AI 决策系统**：基于效用评分的智能 AI 对手
- **混合语音指令系统**：本地规则引擎 + 云端 LLM 的混合解析方案
- **模块化架构**：采用组件化设计，便于扩展和维护

## 👨‍💻 我的核心贡献 (My Contributions)

面试官您好，请重点查阅以下目录，这些是我独立设计与实现的模块：

### 1. AI 决策系统 (Utility AI)

📂 **路径：** `Scripts/Boxing/7_AI/`

**核心类：**
- `UtilityAIStrategy.cs` - 基于效用评分的决策核心类，负责汇总所有 Scorer 的分数并选择最优 Action
- `Decision/ActionPlanner.cs` - 高层策略规划器，负责战术意图规划（攻击/防御/移动）
- `Decision/AttackStrategy.cs` - 攻击策略实现
- `Decision/MovementStrategy.cs` - 移动策略实现
- `Decision/DefenseStrategy.cs` - 防御策略实现
- `Decision/VoiceOverrideStrategy.cs` - 语音覆盖策略（用于玩家AI）
- `Scoring/*.cs` - 所有评分逻辑实现：
  - `DistanceScorer.cs` - 距离评分器
  - `StateScorer.cs` - 状态评分器（体力、血量等）
  - `PatienceScorer.cs` - 耐心值评分器（打破僵局机制）
  - `PersonalityScorer.cs` - AI性格评分器（差异化AI行为）
  - `FacingScorer.cs` - 朝向评分器
  - `RepetitionPenaltyScorer.cs` - 重复惩罚评分器
  - `PlayerBiasScorer.cs` - 玩家指令偏好评分器（教练模式）
- `Blackboard/AIBlackboard.cs` - AI 黑板（统一数据源）
- `Blackboard/Perception/*.cs` - 感知层组件（距离、体力、威胁、状态感知器）
- `Execution/*.cs` - 执行层模块（移动、战斗、防御模块）
- `Positioning/*.cs` - 位置计算与碰撞检测
- `Distance/DistanceController.cs` - 距离控制器

**技术亮点：**
- 采用三层架构：感知层（Sensors + Blackboard）→ 决策层（Planner + Strategies）→ 执行层（Modules）
- 组件化设计，每个评分器独立，便于调试和扩展
- 支持 AI 差异化（通过性格参数实现不同的 AI 行为倾向）
- 实现耐心值系统，防止 AI 陷入僵局
- 支持玩家指令偏好（教练模式），动态调整动作权重

### 2. 语音指令系统 (Voice Input)

📂 **路径：** `Scripts/Boxing/1_Input/`

**核心类：**
- `Orchestrator/SmartCommandParser.cs` - 本地/云端混合解析器，协调本地规则引擎和 LLM 服务
- `LLM/LLMService.cs` - OpenAI 接口封装与重试机制
- `LLM/LLMAdapter.cs` - LLM 适配器，处理 API 调用和响应解析
- `LLM/PromptBuilder.cs` - 提示词构建器
- `Local/LocalRuleEngine.cs` - 本地规则引擎（快速匹配常见指令）
- `Local/CommandMatcher.cs` - 命令匹配器
- `Local/CommandCache.cs` - 命令缓存（提升性能）

**技术亮点：**
- 混合解析策略：本地规则优先（低延迟），未命中或置信度低时回退到 LLM（高准确率）
- 异步非阻塞设计，不在主线程阻塞帧
- 实现重试机制和错误处理
- 支持命令缓存，减少重复的 LLM 调用

---

## 📁 项目结构

```
Scripts/
└── Boxing/
    ├── 1_Input/          # 输入系统（语音指令、本地规则、LLM）⭐ 我的核心贡献
    ├── 2_Commands/       # 命令系统（各种格斗动作命令）
    ├── 3_States/         # 状态机（攻击、防御、移动等状态）
    ├── 4_Character/      # 角色控制器（玩家、AI角色）
    ├── 5_Combat/         # 战斗系统（血量、体力、伤害计算）
    ├── 6_Physics/        # 物理系统（动画、布娃娃）
    ├── 7_AI/             # AI 决策系统 ⭐ 我的核心贡献
    ├── 7_Sensors/        # 空间感知器
    └── 8_Events/         # 事件系统
```

## 🔧 技术栈

- **Unity Engine** - 游戏引擎
- **C#** - 编程语言
- **OpenAI API** - 云端 LLM 服务（用于语音指令解析）
- **Utility AI** - AI 决策算法

## 📝 代码规范

- 遵循 Unity C# 编码规范
- 使用 PascalCase 命名公共成员
- 使用 camelCase 命名私有成员
- 采用组件化设计，职责分离
- 详细的 XML 注释文档

## ⚠️ 注意事项

- 本仓库仅包含脚本代码，不包含 Unity 场景文件、美术资源、配置文件等
- 部分模块（如 `Scripts/Boxing/UI`, `Scripts/Boxing/6_Physics`）主要由协作伙伴负责，我仅参与了部分接口对接
- 如需运行项目，需要完整的 Unity 项目文件（包括场景、资源、配置等）
- **配置说明**：`Scripts/Boxing/1_Input/Data/AINetConfigSO.cs` 中的服务器地址（`BASE_PATH`、`USERE_PATH`、`AI_PATH`）需要用户自行配置，代码中已清空默认值以避免暴露敏感信息

## 📄 许可证

本项目为个人作品展示，仅供面试官审阅代码质量使用。

---

*注：其余模块（如 `Scripts/Boxing/UI`, `Scripts/Boxing/6_Physics`）主要由协作伙伴负责，我仅参与了部分接口对接。*

