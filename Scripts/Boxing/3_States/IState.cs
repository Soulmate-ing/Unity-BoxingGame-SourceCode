using Boxing.Commands;

namespace Boxing.States
{
    /// <summary>
    /// 状态接口
    /// 
    /// IState 定义角色的单一行为生命周期和行为契约。
    /// 严格约束所有角色状态的行为入口、出口和更新逻辑。
    /// 
    /// IState 是一个纯接口，它本身不存储数据模型或变量。
    /// 它的实现类（如 AttackState）才会持有数据（如 ActionConfigSO）。
    /// </summary>
    public interface IState
    {
        // 核心方法 (对外契约)
        
        /// <summary>
        /// 状态被切换进来时执行，进行初始化和资源启动
        /// </summary>
        void Enter();
        
        /// <summary>
        /// 状态被切换出去时执行，进行清理和资源释放
        /// </summary>
        void Exit();
        
        /// <summary>
        /// 每帧持续执行的逻辑，用于计时、检测和状态退出
        /// </summary>
        void Update();
        
        /// <summary>
        /// 接收 ICommand，用于处理状态中途被打断或执行新命令的逻辑
        /// </summary>
        /// <param name="command">接收到的命令</param>
        void OnCommand(ICommand command);
    }
}

