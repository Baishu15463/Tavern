using UnityEngine;

/// <summary>
/// Walk：在房间内随机选点巡逻。到达巡逻点或途中都可能随机停下来进入 Idle；
/// 正前方发现玩家立刻转 Run；被障碍物顶住（卡住）时重新选点。
/// </summary>
public class BoarWalkState : BaseState
{
    private Boar boar;
    private Vector2 patrolPoint;
    private bool hasPatrolPoint;
    private float decisionTimer;
    private float stuckTimer;
    private Vector2 lastCheckPosition;

    public override void OnEnter(Enemy enemy)
    {
        boar = (Boar)enemy;
        boar.StopMoving();
        boar.PlayAnimation("Walk");

        decisionTimer = boar.WalkDecisionInterval;
        PickNewPoint();
        ResetStuckCheck();
    }

    public override void LogicUpdate()
    {
        if (boar.FoundPlayer())
        {
            boar.SwitchState(EnemyState.Run);
            return;
        }

        if (!hasPatrolPoint)
        {
            boar.SwitchState(EnemyState.Idle);
            return;
        }

        // 走着走着随机停下来 Idle
        decisionTimer -= Time.deltaTime;
        if (decisionTimer <= 0f)
        {
            decisionTimer = boar.WalkDecisionInterval;
            if (Random.value < boar.IdleChanceWhileWalking)
            {
                boar.SwitchState(EnemyState.Idle);
                return;
            }
        }

        Vector2 position = boar.transform.position;
        Vector2 toPoint = patrolPoint - position;

        if (toPoint.magnitude <= boar.ArriveDistance)
        {
            if (Random.value < boar.IdleChanceOnArrive)
            {
                boar.SwitchState(EnemyState.Idle);
                return;
            }

            PickNewPoint();
            ResetStuckCheck();
            return;
        }

        boar.MoveInDirection(toPoint, boar.WalkSpeed);

        // 卡住检测：一段时间内几乎没有位移就重新选点
        stuckTimer += Time.deltaTime;
        if (stuckTimer >= boar.StuckCheckTime)
        {
            if (Vector2.Distance(position, lastCheckPosition) < boar.StuckMoveThreshold)
                PickNewPoint();
            ResetStuckCheck();
        }
    }

    public override void PhysicsUpdate() { }

    public override void OnExit()
    {
        boar.StopMoving();
    }

    private void PickNewPoint()
    {
        hasPatrolPoint = boar.TryGetRandomPointInRoom(out patrolPoint);
    }

    private void ResetStuckCheck()
    {
        stuckTimer = 0f;
        lastCheckPosition = boar.transform.position;
    }
}
