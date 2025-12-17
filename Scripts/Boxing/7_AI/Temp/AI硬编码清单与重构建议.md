# AI 硬编码清单与重构建议

> **文档版本**: 1.0  
> **创建时间**: 2025年1月  
> **状态**: 重构建议文档  
> **维护者**: BoxingAI 开发团队

## 📋 文档说明

本文档详细列出了当前 AI 策略系统中的所有硬编码，并提供了将这些硬编码移出到配置文件的建议方案。

**目标**:
- 提高 AI 行为的可配置性
- 支持不同 AI 角色的差异化行为
- 便于游戏平衡调整，无需修改代码
- 符合架构设计文档中的配置模式

---

## 📊 硬编码清单

### 1. UtilityAIStrategy.cs 中的硬编码

#### 1.1 决策控制相关

| 硬编码 | 位置 | 当前值 | 说明 | 建议配置项 |
|--------|------|--------|------|-----------|
| 决策间隔范围 | `Random.Range(2f, 5f)` | 2-5秒 | AI决策的随机间隔时间 | `decisionIntervalMin`, `decisionIntervalMax` |
| 耐心值增长速度 | `_patienceGrowthRate = 2.0f` | 2.0/秒 | 耐心值每秒增长量 | `patienceGrowthRate` |
| 耐心值阈值 | `_patienceThreshold = 5.0f` | 5.0 | 超过此值后强制攻击 | `patienceThreshold` |
| 最大耐心值 | `Mathf.Min(_patience, 20f)` | 20.0 | 耐心值的上限 | `maxPatience` |
| 玩家指令衰减速率 | `_biasDecayRate = 5.0f` | 5.0/秒 | 玩家指令偏好的衰减速度 | `biasDecayRate` |
| 动作历史记录大小 | `_actionHistorySize = 5` | 5 | 记录最近多少个动作 | `actionHistorySize` |
| 重复惩罚系数 | `_repetitionPenalty = 20f` | 20.0 | 重复使用动作的扣分 | `repetitionPenalty` |

**代码位置**:
```csharp
// 第402行
_decisionInterval = UnityEngine.Random.Range(2f, 5f);

// 第72行
private float _patienceGrowthRate = 2.0f;

// 第77行
private float _patienceThreshold = 5.0f;

// 第669行
_patience = Mathf.Min(_patience, 20f);

// 第88行
private float _biasDecayRate = 5.0f;

// 第99行
private int _actionHistorySize = 5;

// 第104行
private float _repetitionPenalty = 20f;
```

#### 1.2 环绕行为相关

| 硬编码 | 位置 | 当前值 | 说明 | 建议配置项 |
|--------|------|--------|------|-----------|
| 环绕概率 | `Random.Range(0f, 1f) > 0.3f` | 30% | 选择环绕移动的概率 | `circlingProbability` |
| 体力阈值（环绕） | `staminaPercentage < 0.3f` | 0.3 | 体力低于此值时不环绕 | `circlingMinStamina` |
| 体力充足阈值 | `staminaPercentage > 0.7f` | 0.7 | 体力高于此值时环绕加分 | `circlingHighStaminaThreshold` |
| 侧移方向判断阈值 | `localDir.x < -0.5f` / `> 0.5f` | 0.5 | 判断是否为侧移的阈值 | `sideMoveDirectionThreshold` |
| 侧移随机分数范围 | `Random.Range(0f, 100f)` | 0-100 | 侧移动作的随机分数范围 | `sideMoveScoreRangeMin`, `sideMoveScoreRangeMax` |
| 体力充足时侧移加分 | `sideScore += 50f` | 50.0 | 体力充足时侧移的额外加分 | `highStaminaSideMoveBonus` |

**代码位置**:
```csharp
// 第724行
if (staminaPercentage < 0.3f)

// 第730行
if (UnityEngine.Random.Range(0f, 1f) > 0.3f)

// 第749-750行
bool isLeftMove = localDir.x < -0.5f;
bool isRightMove = localDir.x > 0.5f;

// 第767行
float sideScore = UnityEngine.Random.Range(0f, 100f);

// 第770-772行
if (staminaPercentage > 0.7f)
{
    sideScore += 50f;
}
```

#### 1.3 命令优先级

| 硬编码 | 位置 | 当前值 | 说明 | 建议配置项 |
|--------|------|--------|------|-----------|
| AI命令优先级 | `overridePriority: 0` | 0 | AI命令的优先级（低优先级） | `aiCommandPriority` |

**代码位置**:
```csharp
// 第457行、第474行、第501行、第588行
return new CommandWrapper(moveCommand, overridePriority: 0);
```

---

### 2. DistanceController.cs 中的硬编码

| 硬编码 | 位置 | 当前值 | 说明 | 建议配置项 |
|--------|------|--------|------|-----------|
| 距离容差 | `distanceTolerance = 0.4f` | 0.4m | 距离偏差的容差范围 | `distanceTolerance` |
| 容差倍数（允许攻击） | `distanceTolerance * 1.5f` | 1.5倍 | 在攻击范围内允许的容差倍数 | `distanceToleranceMultiplier` |
| 移动方向判断阈值 | `moveDir.z > 0.1f` / `< -0.1f` | 0.1 | 判断前进/后退的阈值 | `moveDirectionThreshold` |
| 最小预测距离 | `Mathf.Max(0.1f, predictedDist)` | 0.1m | 预测距离的最小值 | `minPredictedDistance` |
| 距离改善阈值 | `improvement > 0.1f` | 0.1m | 移动后至少改善多少才加分 | `distanceImprovementThreshold` |
| 后撤移动基础分数 | `1000f + improvement * 100f` | 1000, 100 | 距离太近时后撤的基础分数和系数 | `backwardMoveUrgentBaseScore`, `backwardMoveUrgentCoefficient` |
| 前进移动基础分数 | `800f + improvement * 100f` | 800, 100 | 距离太远时前进的基础分数和系数 | `forwardMoveUrgentBaseScore`, `forwardMoveUrgentCoefficient` |
| 一般移动改善系数 | `improvement * 50f` | 50.0 | 一般情况下的移动改善系数 | `normalMoveImprovementCoefficient` |

**代码位置**:
```csharp
// 第71行
float distanceTolerance = 0.4f; // 40cm 容差

// 第120行
if (distanceError <= distanceTolerance * 1.5f)

// 第93行、第156-157行
bool isMovingBackward = moveDir.z < -0.1f;
bool isMovingForward = moveDir.z > 0.1f;

// 第161行
predictedDist = Mathf.Max(0.1f, predictedDist);

// 第197行
else if (improvement > 0.1f) // 至少改善 10cm

// 第179行
float moveScore = 1000f + improvement * 100f; // 大幅加分

// 第189行
float moveScore = 800f + improvement * 100f; // 大幅加分

// 第199行
float moveScore = improvement * 50f; // 改善程度越大，分数越高
```

---

### 3. DistanceScorer.cs 中的硬编码

#### 3.1 攻击距离评分

| 硬编码 | 位置 | 当前值 | 说明 | 建议配置项 |
|--------|------|--------|------|-----------|
| 高斯曲线系数 | `normalizedError * 3f` | 3.0 | 高斯曲线的σ系数（3σ范围） | `gaussianCurveSigma` |
| 完美区间最高分 | `100f` | 100.0 | 完美距离区间的最高分数 | `perfectRangeMaxScore` |
| 超出范围最高分 | `50f` | 50.0 | 超出范围时的最高分数 | `outOfRangeMaxScore` |
| 指数衰减系数 | `Mathf.Exp(-excess * 2f)` | 2.0 | 距离超出时的指数衰减系数 | `distanceDecayFactor` |

**代码位置**:
```csharp
// 第80行
float gaussianScore = Mathf.Exp(-0.5f * Mathf.Pow(normalizedError * 3f, 2f)); // 3σ 范围

// 第81行
return gaussianScore * 100f; // 最高 100 分

// 第96行
return decayFactor * 50f; // 最高 50 分，快速衰减

// 第95行
float decayFactor = Mathf.Exp(-excess * 2f); // 每超出 0.5 米衰减一半
```

#### 3.2 移动距离评分

| 硬编码 | 位置 | 当前值 | 说明 | 建议配置项 |
|--------|------|--------|------|-----------|
| 移动方向判断阈值 | `> 0.1f` / `< -0.1f` | 0.1 | 判断移动方向的阈值 | `moveDirectionThreshold` |
| 最佳位置判断阈值 | `distFromOptimal < 0.05f` | 0.05m | 判断是否已在最佳位置的阈值 | `optimalPositionThreshold` |
| 已在最佳位置扣分 | `-100f` | -100.0 | 已在最佳位置时的扣分 | `alreadyOptimalPenalty` |
| 偏离最佳位置扣分 | `-50f` | -50.0 | 偏离最佳位置时的扣分 | `deviateFromOptimalPenalty` |
| 其他情况扣分基础 | `-30f` | -30.0 | 其他情况的扣分基础值 | `otherCaseBasePenalty` |
| 其他情况扣分系数 | `* 30f` | 30.0 | 其他情况的扣分系数 | `otherCasePenaltyCoefficient` |

**代码位置**:
```csharp
// 第116行、第122行、第128行、第134行、第141-142行
if (moveDir.z > 0.1f && sensor.IsWallFwd)
if (moveDir.z < -0.1f && sensor.IsWallBack)
if (moveDir.x < -0.1f && sensor.IsWallLeft)
if (moveDir.x > 0.1f && sensor.IsWallRight)
bool isMovingForward = action.MoveDirectionVector.z > 0.1f;
bool isMovingBackward = action.MoveDirectionVector.z < -0.1f;

// 第172行
else if (distFromOptimal < 0.05f)

// 第174行
return -100f; // 已经在最佳位置，不需要移动

// 第179行
return -50f;

// 第212行
return -30f - (distFromTarget * 30f); // 降低扣分幅度
```

---

### 4. PatienceScorer.cs 中的硬编码

| 硬编码 | 位置 | 当前值 | 说明 | 建议配置项 |
|--------|------|--------|------|-----------|
| 耐心值阈值（默认） | `patienceThreshold = 5.0f` | 5.0 | 耐心值的阈值（已在构造函数参数） | 建议移到配置 |
| 攻击动作加分系数 | `_patience * 20f` | 20.0 | 耐心值高时攻击动作的加分系数 | `patienceAttackBonusCoefficient` |
| 移动/防御动作扣分 | `-50f` | -50.0 | 耐心值高时移动/防御动作的扣分 | `patienceMovementPenalty` |

**代码位置**:
```csharp
// 第23行
public PatienceScorer(float patienceThreshold = 5.0f)

// 第49行
return _patience * 20f;

// 第54行
return -50f;
```

---

### 5. PersonalityScorer.cs 中的硬编码

| 硬编码 | 位置 | 当前值 | 说明 | 建议配置项 |
|--------|------|--------|------|-----------|
| 攻击倾向系数 | `_aggressiveness * 50f` | 50.0 | 攻击倾向的分数系数 | `aggressivenessScoreMultiplier` |
| 连击倾向阈值 | `_comboTendency > 0.3f` | 0.3 | 触发连击倾向的阈值 | `comboTendencyThreshold` |
| 连击倾向加分系数 | `_comboTendency * 30f` | 30.0 | 连击倾向的加分系数 | `comboTendencyScoreMultiplier` |
| 防御倾向系数 | `_defensiveness * 40f` | 40.0 | 防御倾向的分数系数 | `defensivenessScoreMultiplier` |
| 移动倾向系数 | `_mobility * 30f` | 30.0 | 移动倾向的分数系数 | `mobilityScoreMultiplier` |
| 玩家AI防御加分 | `score += 20f` | 20.0 | 玩家AI防御动作的额外加分 | `playerAIDefenseBonus` |
| 玩家AI移动加分 | `score += 15f` | 15.0 | 玩家AI移动动作的额外加分 | `playerAIMovementBonus` |
| 敌人AI攻击加分 | `score += 25f` | 25.0 | 敌人AI攻击动作的额外加分 | `enemyAIAttackBonus` |

**代码位置**:
```csharp
// 第71行
score += _aggressiveness * 50f; // 最高50分

// 第74行
if (_comboTendency > 0.3f && _recentActionHistory.Count > 0)

// 第88行
score += _comboTendency * 30f; // 连击倾向加分

// 第96行
score += _defensiveness * 40f; // 最高40分

// 第102行
score += _mobility * 30f; // 最高30分

// 第111行
score += 20f; // 玩家AI更倾向于防御

// 第115行
score += 15f; // 玩家AI更倾向于移动

// 第123行
score += 25f; // 敌人AI更倾向于攻击
```

---

### 6. StateScorer.cs 中的硬编码

| 硬编码 | 位置 | 当前值 | 说明 | 建议配置项 |
|--------|------|--------|------|-----------|
| 体力低阈值 | `staminaPercentage < 0.3f` | 0.3 | 判断体力低的阈值 | `lowStaminaThreshold` |
| 体力低时移动加分 | `score += 30f` | 30.0 | 体力低时移动动作的加分 | `lowStaminaMovementBonus` |
| 体力低时攻击扣分 | `score -= 200f` | -200.0 | 体力低时攻击动作的扣分 | `lowStaminaAttackPenalty` |
| 体力充足阈值 | `staminaPercentage > 0.7f` | 0.7 | 判断体力充足的阈值 | `highStaminaThreshold` |
| 体力充足时攻击加分 | `score += 20f` | 20.0 | 体力充足时攻击动作的加分 | `highStaminaAttackBonus` |

**代码位置**:
```csharp
// 第28行
if (staminaPercentage < 0.3f)

// 第33行
score += 30f;

// 第38行
score -= 200f;

// 第43行
if (staminaPercentage > 0.7f && !action.IsMovement)

// 第45行
score += 20f;
```

---

### 7. TargetPositionCalculator.cs 中的硬编码

| 硬编码 | 位置 | 当前值 | 说明 | 建议配置项 |
|--------|------|--------|------|-----------|
| 距离容差 | `distanceTolerance = 0.4f` | 0.4m | 目标位置的距离容差 | `targetPositionDistanceTolerance` |
| 侧向偏移系数 | `optimalRange * 0.3f` | 0.3 | 侧向偏移的系数 | `lateralOffsetMultiplier` |
| 随机偏移符号概率 | `Random.Range(0f, 1f) > 0.5f` | 50% | 随机偏移的方向概率 | 可保留（随机性） |
| 障碍检测侧向偏移 | `obstacleCheckDist * 0.5f` | 0.5 | 障碍检测时的侧向偏移系数 | `obstacleCheckLateralOffset` |
| 障碍检测后撤偏移 | `obstacleCheckDist * 0.3f` | 0.3 | 障碍检测时的后撤偏移系数 | `obstacleCheckBackwardOffset` |
| 目标位置调整系数 | `optimalRange * 0.5f` | 0.5 | 目标位置调整的系数 | `targetPositionAdjustmentMultiplier` |

**代码位置**:
```csharp
// 第56行
float distanceTolerance = 0.4f; // 容差

// 第99行
Vector3 lateralOffset = rightDir * lateralSign * lateralWeight * optimalRange * 0.3f;

// 第98行
float lateralSign = Random.Range(0f, 1f) > 0.5f ? 1f : -1f;

// 第227行
Vector3 rightOffset = rightDir * obstacleCheckDist * 0.5f;

// 第269行
Vector3 backOffset = -toTargetDir * obstacleCheckDist * 0.3f;

// 第320行
Vector3 forwardOffset = selfForward * optimalRange * 0.5f;
```

---

## 🎯 建议移出的硬编码（按优先级）

### 高优先级（影响游戏平衡和AI行为）

这些硬编码直接影响AI的核心行为，应该优先移出：

1. **决策间隔范围**（2-5秒）- 影响AI反应速度
2. **耐心值系统参数**（增长速度、阈值、最大值）- 影响AI打破僵局的行为
3. **体力阈值**（0.3, 0.7）- 影响AI在不同体力下的行为
4. **评分系数**（所有 `* 20f`, `* 50f`, `* 100f` 等）- 影响动作选择的权重
5. **距离容差**（0.4m）- 影响距离判断的精确度
6. **环绕行为概率**（30%）- 影响AI的战术多样性

### 中优先级（影响AI战术多样性）

这些硬编码影响AI的战术表现，建议移出：

1. **重复惩罚系数** - 影响动作多样性
2. **动作历史记录大小** - 影响重复判断的准确性
3. **移动方向判断阈值** - 影响移动方向的判断
4. **距离改善阈值** - 影响移动动作的选择
5. **各种扣分/加分系数** - 影响评分系统的平衡

### 低优先级（可保留或简化）

这些硬编码可以保留或简化：

1. **随机性相关的硬编码**（如随机偏移符号）- 保留随机性
2. **数学计算中的固定系数**（如高斯曲线的3σ）- 可保留或简化
3. **极小的判断阈值**（如0.01f用于向量判断）- 技术性阈值，可保留

---

## 📝 建议的配置扩展方案

### 在 AIBehaviorConfigSO.cs 中添加以下配置组

```csharp
[Header("决策控制参数")]
[Tooltip("AI决策的最小间隔时间（秒）")]
public float decisionIntervalMin = 2f;

[Tooltip("AI决策的最大间隔时间（秒）")]
public float decisionIntervalMax = 5f;

[Tooltip("耐心值增长速度（每秒）")]
public float patienceGrowthRate = 2.0f;

[Tooltip("耐心值阈值。超过此值后，AI会强制选择攻击动作")]
public float patienceThreshold = 5.0f;

[Tooltip("最大耐心值上限")]
public float maxPatience = 20f;

[Tooltip("玩家指令偏好的衰减速率（每秒）")]
public float biasDecayRate = 5.0f;

[Header("动作历史参数")]
[Tooltip("动作历史记录的最大长度（记录最近多少个动作）")]
public int actionHistorySize = 5;

[Tooltip("重复使用动作的惩罚分数")]
public float repetitionPenalty = 20f;

[Header("环绕行为参数")]
[Tooltip("选择环绕移动的概率（0.0-1.0）")]
[Range(0f, 1f)]
public float circlingProbability = 0.3f;

[Tooltip("体力低于此值时，不进行环绕移动")]
[Range(0f, 1f)]
public float circlingMinStamina = 0.3f;

[Tooltip("体力高于此值时，环绕移动的额外加分")]
[Range(0f, 1f)]
public float circlingHighStaminaThreshold = 0.7f;

[Tooltip("体力充足时侧移的额外加分")]
public float highStaminaSideMoveBonus = 50f;

[Tooltip("侧移方向判断阈值（绝对值）")]
public float sideMoveDirectionThreshold = 0.5f;

[Header("距离判断参数")]
[Tooltip("距离偏差的容差范围（米）")]
public float distanceTolerance = 0.4f;

[Tooltip("在攻击范围内允许的容差倍数")]
public float distanceToleranceMultiplier = 1.5f;

[Tooltip("移动方向判断阈值（绝对值）")]
public float moveDirectionThreshold = 0.1f;

[Tooltip("预测距离的最小值（米）")]
public float minPredictedDistance = 0.1f;

[Tooltip("移动后至少改善多少距离才加分（米）")]
public float distanceImprovementThreshold = 0.1f;

[Header("紧急移动评分参数")]
[Tooltip("距离太近时后撤的基础分数")]
public float backwardMoveUrgentBaseScore = 1000f;

[Tooltip("距离太近时后撤的改善系数")]
public float backwardMoveUrgentCoefficient = 100f;

[Tooltip("距离太远时前进的基础分数")]
public float forwardMoveUrgentBaseScore = 800f;

[Tooltip("距离太远时前进的改善系数")]
public float forwardMoveUrgentCoefficient = 100f;

[Tooltip("一般情况下的移动改善系数")]
public float normalMoveImprovementCoefficient = 50f;

[Header("距离评分参数")]
[Tooltip("高斯曲线的σ系数（3σ范围）")]
public float gaussianCurveSigma = 3f;

[Tooltip("完美距离区间的最高分数")]
public float perfectRangeMaxScore = 100f;

[Tooltip("超出范围时的最高分数")]
public float outOfRangeMaxScore = 50f;

[Tooltip("距离超出时的指数衰减系数")]
public float distanceDecayFactor = 2f;

[Tooltip("判断是否已在最佳位置的阈值（米）")]
public float optimalPositionThreshold = 0.05f;

[Tooltip("已在最佳位置时的扣分")]
public float alreadyOptimalPenalty = -100f;

[Tooltip("偏离最佳位置时的扣分")]
public float deviateFromOptimalPenalty = -50f;

[Tooltip("其他情况的扣分基础值")]
public float otherCaseBasePenalty = -30f;

[Tooltip("其他情况的扣分系数")]
public float otherCasePenaltyCoefficient = 30f;

[Header("耐心值评分参数")]
[Tooltip("耐心值高时攻击动作的加分系数")]
public float patienceAttackBonusCoefficient = 20f;

[Tooltip("耐心值高时移动/防御动作的扣分")]
public float patienceMovementPenalty = -50f;

[Header("性格评分参数")]
[Tooltip("攻击倾向的分数系数")]
public float aggressivenessScoreMultiplier = 50f;

[Tooltip("防御倾向的分数系数")]
public float defensivenessScoreMultiplier = 40f;

[Tooltip("移动倾向的分数系数")]
public float mobilityScoreMultiplier = 30f;

[Tooltip("连击倾向的阈值（0.0-1.0）")]
[Range(0f, 1f)]
public float comboTendencyThreshold = 0.3f;

[Tooltip("连击倾向的加分系数")]
public float comboTendencyScoreMultiplier = 30f;

[Tooltip("玩家AI防御动作的额外加分")]
public float playerAIDefenseBonus = 20f;

[Tooltip("玩家AI移动动作的额外加分")]
public float playerAIMovementBonus = 15f;

[Tooltip("敌人AI攻击动作的额外加分")]
public float enemyAIAttackBonus = 25f;

[Header("状态评分参数")]
[Tooltip("判断体力低的阈值（0.0-1.0）")]
[Range(0f, 1f)]
public float lowStaminaThreshold = 0.3f;

[Tooltip("判断体力充足的阈值（0.0-1.0）")]
[Range(0f, 1f)]
public float highStaminaThreshold = 0.7f;

[Tooltip("体力低时移动动作的加分")]
public float lowStaminaMovementBonus = 30f;

[Tooltip("体力低时攻击动作的扣分")]
public float lowStaminaAttackPenalty = -200f;

[Tooltip("体力充足时攻击动作的加分")]
public float highStaminaAttackBonus = 20f;

[Header("目标位置计算参数")]
[Tooltip("目标位置的距离容差（米）")]
public float targetPositionDistanceTolerance = 0.4f;

[Tooltip("侧向偏移的系数")]
public float lateralOffsetMultiplier = 0.3f;

[Tooltip("障碍检测时的侧向偏移系数")]
public float obstacleCheckLateralOffset = 0.5f;

[Tooltip("障碍检测时的后撤偏移系数")]
public float obstacleCheckBackwardOffset = 0.3f;

[Tooltip("目标位置调整的系数")]
public float targetPositionAdjustmentMultiplier = 0.5f;

[Header("命令优先级")]
[Tooltip("AI命令的优先级（低优先级，玩家命令可以打断）")]
public int aiCommandPriority = 0;
```

---

## 🔄 重构实施步骤

### 阶段1：扩展配置类
1. 在 `AIBehaviorConfigSO.cs` 中添加上述所有配置项
2. 为每个配置项添加 `[Tooltip]` 说明
3. 设置合理的默认值（使用当前硬编码的值）

### 阶段2：修改各个组件
1. **UtilityAIStrategy.cs**
   - 从配置读取决策间隔、耐心值参数、动作历史参数
   - 从配置读取环绕行为参数
   - 从配置读取命令优先级

2. **DistanceController.cs**
   - 从配置读取距离判断参数
   - 从配置读取紧急移动评分参数

3. **DistanceScorer.cs**
   - 从配置读取距离评分参数

4. **PatienceScorer.cs**
   - 从配置读取耐心值阈值和评分参数

5. **PersonalityScorer.cs**
   - 从配置读取性格评分参数

6. **StateScorer.cs**
   - 从配置读取状态评分参数

7. **TargetPositionCalculator.cs**
   - 从配置读取目标位置计算参数

### 阶段3：测试与验证
1. 创建多个测试配置（攻击型、防御型、闪避型）
2. 验证不同配置下AI行为的差异
3. 调整配置值，验证游戏平衡

---

## 📚 相关文档

- `AI系统架构设计文档.md` - 架构设计文档
- `AIBehaviorConfigSO.cs` - 行为配置类（需要扩展）

---

**最后更新**: 2025年1月  
**文档状态**: 待实施
