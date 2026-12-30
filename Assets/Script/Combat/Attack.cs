using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 通用攻击判定组件：挂在带 2D 触发器（Collider2D，勾 Is Trigger）的子物体上，父级需要有 Character。
/// 攻击时调用 StartAttack() 打开触发器，由 OnTriggerEnter2D / OnTriggerStay2D 检测范围内的 Character
/// 并调用其 OnTakeDamage 扣血；冷却、同一次判定的重复命中去重都在这里处理。
/// 玩家武器、敌人近战、陷阱等都可以复用同一个组件。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Attack : MonoBehaviour
{
    [Header("伤害")]
    [SerializeField] private float damage = 1f;
    [Tooltip("击退力度，0 表示不击退")]
    [SerializeField] private float knockbackForce = 3f;

    [Header("目标")]
    [Tooltip("能被打到的层；默认 Everything，此时只排除自己所属的 Character")]
    [SerializeField] private LayerMask targetMask = ~0;

    [Header("节奏")]
    [Tooltip("一次判定开启后多久自动关闭；<= 0 表示需要手动调用 StopAttack")]
    [SerializeField] private float activeDuration = 0.15f;
    [Tooltip("判定关闭后多久才能再次开启")]
    [SerializeField] private float cooldown = 0.5f;
    [Tooltip("同一次判定中每个目标只结算一次")]
    [SerializeField] private bool hitEachTargetOnce = true;

    [Header("调试")]
    [SerializeField] private bool showGizmos = true;

    private Collider2D hitbox;
    private Character owner;
    private Transform ownerTransform;
    private readonly HashSet<Character> hitTargets = new HashSet<Character>();
    private float cooldownTimer;
    private float activeTimer;
    private bool isActive;
    private bool persistentActive;

    public bool IsActive => isActive;
    public bool CanAttack => cooldownTimer <= 0f && !isActive;
    public float CooldownRemaining => Mathf.Max(0f, cooldownTimer);

    /// <summary>一次判定成功命中某个 Character 时触发，用于播放音效 / 特效</summary>
    public event Action<Attack, Character> OnHit;

    private void Awake()
    {
        hitbox = GetComponent<Collider2D>();
        hitbox.isTrigger = true;
        hitbox.enabled = false;

        owner = GetComponentInParent<Character>();
        ownerTransform = owner != null ? owner.transform : transform.root;
        if (owner == null)
            Debug.LogWarning($"[{name}] Attack 没有找到父级的 Character，伤害来源将使用根节点。", this);
    }

    private void OnDisable()
    {
        persistentActive = false;
        if (!isActive) return;
        isActive = false;
        if (hitbox != null) hitbox.enabled = false;
    }

    private void Update()
    {
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        // 常驻判定不会自动关闭
        if (isActive && !persistentActive && activeDuration > 0f)
        {
            activeTimer -= Time.deltaTime;
            if (activeTimer <= 0f) StopAttack();
        }
    }

    /// <summary>
    /// 开启一次攻击判定。冷却中或已经在判定中返回 false。
    /// activeDuration > 0 时会自动在时间到后调用 StopAttack 并进入冷却。
    /// </summary>
    public bool StartAttack()
    {
        if (isActive || cooldownTimer > 0f) return false;

        hitTargets.Clear();
        isActive = true;
        activeTimer = activeDuration;
        hitbox.enabled = true;
        return true;
    }

    /// <summary>立刻关闭判定并进入冷却。</summary>
    public void StopAttack()
    {
        if (!isActive && !persistentActive) return;
        persistentActive = false;
        isActive = false;
        hitbox.enabled = false;
        cooldownTimer = cooldown;
    }

    /// <summary>
    /// 常驻判定（例如敌人的接触伤害）：一直保持触发器开启，不会自动关闭、也不进入冷却。
    /// 同一目标能否再次受伤交给目标的受击无敌时间控制；死亡或需要关闭时调用 StopAttack。
    /// </summary>
    public void ActivatePersistent()
    {
        hitTargets.Clear();
        persistentActive = true;
        isActive = true;
        hitbox.enabled = true;
    }

    /// <summary>关闭常驻判定（不进入冷却）。</summary>
    public void DeactivatePersistent()
    {
        if (!persistentActive) return;
        persistentActive = false;
        isActive = false;
        hitbox.enabled = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHit(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        // 判定开启时目标已经在范围内，靠 Stay 补上；已命中的目标由 hitTargets 拦截
        TryHit(other);
    }

    private void TryHit(Collider2D other)
    {
        if (!isActive || other == null) return;

        Character target = other.GetComponentInParent<Character>();
        if (target == null || target == owner || target.IsDead) return;
        if ((targetMask.value & (1 << other.gameObject.layer)) == 0) return;
        if (!persistentActive && hitEachTargetOnce && hitTargets.Contains(target)) return;

        Vector2 origin = ownerTransform.position;
        Vector2 hitPoint = other.ClosestPoint(origin);
        Vector2 dir = (Vector2)target.transform.position - origin;
        dir = dir.sqrMagnitude < 0.000001f ? Vector2.zero : dir.normalized;

        DamageInfo info = new DamageInfo(damage, ownerTransform, hitPoint, dir, knockbackForce);
        if (target.OnTakeDamage(info))
        {
            hitTargets.Add(target);
            OnHit?.Invoke(this, target);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos) return;

        Collider2D col = GetComponent<Collider2D>();
        if (col == null) return;

        Gizmos.color = Application.isPlaying && isActive ? Color.red : new Color(1f, 0.55f, 0f, 0.8f);
        Matrix4x4 oldMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;

        if (col is BoxCollider2D box)
            Gizmos.DrawWireCube(box.offset, box.size);
        else if (col is CircleCollider2D circle)
            Gizmos.DrawWireSphere(circle.offset, circle.radius);
        else if (col is CapsuleCollider2D capsule)
            Gizmos.DrawWireCube(capsule.offset, capsule.size);

        Gizmos.matrix = oldMatrix;
    }
}
