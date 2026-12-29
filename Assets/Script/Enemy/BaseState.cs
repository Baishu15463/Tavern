using UnityEngine;

/// <summary>
/// 状态基类。每个状态单独一个类，继承它并实现四个方法：
/// OnEnter 做进入时的初始化（切动画、重置计时器），LogicUpdate 处理逐帧逻辑（Update），
/// PhysicsUpdate 处理物理相关（FixedUpdate），OnExit 做离开时的清理。
/// </summary>
public abstract class BaseState
{
    protected Enemy currentEnemy;

    public abstract void OnEnter(Enemy enemy);
    public abstract void LogicUpdate();
    public abstract void PhysicsUpdate();
    public abstract void OnExit();
}
