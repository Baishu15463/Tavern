using UnityEngine;

/// <summary>Idle：原地停一会儿，期间仍会观察正前方；时间到后回到 Walk。</summary>
public class BoarIdleState : BaseState
{
    private Boar boar;
    private float idleTimer;

    public override void OnEnter(Enemy enemy)
    {
        boar = (Boar)enemy;
        boar.StopMoving();
        boar.PlayAnimation("Idle");

        float min = Mathf.Min(boar.IdleTimeMin, boar.IdleTimeMax);
        float max = Mathf.Max(boar.IdleTimeMin, boar.IdleTimeMax);
        idleTimer = Random.Range(min, max);
    }

    public override void LogicUpdate()
    {
        if (boar.FoundPlayer())
        {
            boar.SwitchState(EnemyState.Run);
            return;
        }

        idleTimer -= Time.deltaTime;
        if (idleTimer <= 0f) boar.SwitchState(EnemyState.Walk);
    }

    public override void PhysicsUpdate() { }
    public override void OnExit() { }
}
