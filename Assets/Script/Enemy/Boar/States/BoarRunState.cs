using UnityEngine;

/// <summary>
/// Run：追击玩家。目标点始终会被限制在房间内（玩家跑出房间时只追到房间边缘），
/// 丢失视野后继续追最后看到的位置，超过 loseSightTime 放弃并回到 Walk 巡逻。
/// </summary>
public class BoarRunState : BaseState
{
    private Boar boar;
    private float lostTimer;
    private Vector2 chasePoint;

    public override void OnEnter(Enemy enemy)
    {
        boar = (Boar)enemy;
        boar.PlayAnimation("Run");
        lostTimer = 0f;

        if (boar.Target != null)
        {
            boar.FoundPlayerPosition();
            chasePoint = boar.TargetPosition;
        }
        else
        {
            chasePoint = boar.transform.position;
        }
    }

    public override void LogicUpdate()
    {
        if (boar.FoundPlayer())
        {
            lostTimer = 0f;
            boar.FoundPlayerPosition();
            chasePoint = boar.TargetPosition;
        }
        else
        {
            lostTimer += Time.deltaTime;
            if (lostTimer >= boar.LoseSightTime)
            {
                boar.SwitchState(EnemyState.Walk);
                return;
            }
        }

        Vector2 targetInRoom = boar.ClampToRoom(chasePoint);
        Vector2 toTarget = targetInRoom - (Vector2)boar.transform.position;
        float stopDistance = Mathf.Max(boar.StopChaseDistance, 0.05f);

        if (toTarget.magnitude > stopDistance)
        {
            boar.MoveInDirection(toTarget, boar.RunSpeed);
        }
        else
        {
            boar.StopMoving();
            boar.SetFacing(toTarget);   // 停下时也面向目标；toTarget 接近零时 SetFacing 会忽略
        }
    }

    public override void PhysicsUpdate() { }

    public override void OnExit()
    {
        boar.StopMoving();
    }
}
