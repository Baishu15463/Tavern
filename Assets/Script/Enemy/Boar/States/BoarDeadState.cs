using System.Collections;
using UnityEngine;

/// <summary>Dead：停止移动与碰撞，播放 Die 动画，延时销毁对象。</summary>
public class BoarDeadState : BaseState
{
    private Boar boar;

    public override void OnEnter(Enemy enemy)
    {
        boar = (Boar)enemy;
        boar.StopMoving();

        if (boar.BodyCollider != null) boar.BodyCollider.enabled = false;
        if (boar.Body != null)
        {
            boar.Body.velocity = Vector2.zero;
            boar.Body.simulated = false;
        }

        boar.PlayAnimation("Die", 0.05f);
        boar.StartCoroutine(DestroyRoutine());
    }

    public override void LogicUpdate() { }
    public override void PhysicsUpdate() { }
    public override void OnExit() { }

    private IEnumerator DestroyRoutine()
    {
        yield return new WaitForSeconds(boar.DieDestroyDelay);
        Object.Destroy(boar.gameObject);
    }
}
