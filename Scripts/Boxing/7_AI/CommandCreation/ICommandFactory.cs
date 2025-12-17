using Boxing.Commands;
using Boxing.Data;

namespace Boxing.AI.CommandCreation
{
    /// <summary>
    /// 命令工厂接口
    /// 
    /// 职责：
    /// - 根据动作配置创建命令对象
    /// - 提供统一的命令创建接口
    /// 
    /// MVP版本：从 UtilityAIStrategy 中拆分出的命令创建系统
    /// </summary>
    public interface ICommandFactory
    {
        /// <summary>
        /// 根据动作配置创建命令
        /// </summary>
        /// <param name="action">动作配置</param>
        /// <returns>命令对象，如果创建失败返回 null</returns>
        ICommand CreateCommand(ActionConfigSO action);
    }
}
