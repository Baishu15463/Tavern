using UnityEngine;

/// <summary>
/// 野猪：在房间内 Walk 巡逻、随机停下 Idle、正前方发现玩家后 Run 追击。
/// 这里只放野猪自己的可调参数和状态实例；各状态的具体逻辑在 States 文件夹下的四个状态类里。
/// </summary>
public class Boar : Enemy
{
    [Header("Boar 巡逻")]
    [Tooltip("Idle 停留时间范围（秒）")]
    [SerializeField] private float idleTimeMin = 1f;
    [SerializeField] private float idleTimeMax = 2.5f;
    [Tooltip("走到巡逻点后进入 Idle 的概率")]
    [Range(0f, 1f)] [SerializeField] private float idleChanceOnArrive = 0.55f;
    [Tooltip("行走途中每次判定时停下来 Idle 的概率")]
    [Range(0f, 1f)] [SerializeField] private float idleChanceWhileWalking = 0.15f;
    [Tooltip("行走途中多久判定一次要不要停下")]
    [SerializeField] private float walkDecisionInterval = 1.2f;
    [Tooltip("离巡逻点小于这个距离算到达")]
    [SerializeField] private float arriveDistance = 0.15f;
    [Tooltip("超过这个时间几乎没有位移就认为被挡住，重新选点")]
    [SerializeField] private float stuckCheckTime = 0.5f;
    [SerializeField] private float stuckMoveThreshold = 0.05f;

    [Header("Boar 追击")]
    [Tooltip("追击中丢失玩家视野多久后放弃，回到巡逻")]
    [SerializeField] private float loseSightTime = 2f;
    [Tooltip("追到离目标这个距离以内就停下（0 表示一直贴上去）")]
    [SerializeField] private float stopChaseDistance = 0f;

    [Header("Boar 死亡")]
    [Tooltip("死亡动画播放多久后销毁对象")]
    [SerializeField] private float dieDestroyDelay = 0.5f;

    // 给状态类读取的参数
    public float IdleTimeMin => idleTimeMin;
    public float IdleTimeMax => idleTimeMax;
    public float IdleChanceOnArrive => idleChanceOnArrive;
    public float IdleChanceWhileWalking => idleChanceWhileWalking;
    public float WalkDecisionInterval => walkDecisionInterval;
    public float ArriveDistance => arriveDistance;
    public float StuckCheckTime => stuckCheckTime;
    public float StuckMoveThreshold => stuckMoveThreshold;
    public float LoseSightTime => loseSightTime;
    public float StopChaseDistance => stopChaseDistance;
    public float DieDestroyDelay => dieDestroyDelay;

    protected override void InitStates()
    {
        idleState = new BoarIdleState();
        walkState = new BoarWalkState();
        runState = new BoarRunState();
        deadState = new BoarDeadState();
    }
}
