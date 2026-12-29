using System;
using UnityEngine;

/// <summary>
/// 一次伤害结算需要的全部信息。玩家攻击、敌人攻击、陷阱等统一构造它并调用 Character.OnTakeDamage。
/// </summary>
public struct DamageInfo
{
    public float damage;
    public Transform source;        // 攻击者，可为空
    public Vector2 hitPoint;
    public Vector2 knockbackDir;    // 击退方向（由攻击者指向受击者），零向量时由受击者按攻击者位置自行推算
    public float knockbackForce;    // 击退力，<= 0 时由受击者使用自己的默认击退力

    public DamageInfo(float damage, Transform source, Vector2 hitPoint, Vector2 knockbackDir = default, float knockbackForce = 0f)
    {
        this.damage = damage;
        this.source = source;
        this.hitPoint = hitPoint;
        this.knockbackDir = knockbackDir;
        this.knockbackForce = knockbackForce;
    }
}

/// <summary>
/// 所有可受伤角色的基类（玩家、敌人……）：负责生命、耐力、受击无敌时间和统一的受伤入口。
/// 子类重写 OnHurt 表现受击（击退、闪白、受击动画…），重写 Die 表现死亡。
/// </summary>
public abstract class Character : MonoBehaviour
{
    [Header("生命")]
    [SerializeField] protected float maxHealth = 10f;
    [SerializeField] protected float currentHealth;

    [Header("耐力")]
    [SerializeField] protected float maxStamina = 10f;
    [SerializeField] protected float currentStamina;
    [Tooltip("每秒自动恢复的耐力，0 表示不自动恢复")]
    [SerializeField] protected float staminaRegen = 0f;

    [Header("受击无敌")]
    [Tooltip("受到一次伤害后进入无敌的时间，防止同一次攻击 / 多段伤害重复结算")]
    [SerializeField] protected float invincibleDuration = 0.6f;

    protected float invincibleTimer;

    public bool IsDead { get; protected set; }
    public bool IsInvincible => invincibleTimer > 0f;
    public float Health => currentHealth;
    public float MaxHealth => maxHealth;
    public float Stamina => currentStamina;
    public float MaxStamina => maxStamina;

    /// <summary>生命变化时广播：(当前生命, 最大生命)，给血条 UI 用</summary>
    public event Action<float, float> OnHealthChanged;
    /// <summary>受到有效伤害时广播（死亡或无敌期间不会触发）</summary>
    public event Action<Character, DamageInfo> OnDamaged;
    public event Action<Character> OnDied;

    protected virtual void Awake()
    {
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        IsDead = false;
        invincibleTimer = 0f;
    }

    protected virtual void Update()
    {
        if (invincibleTimer > 0f) invincibleTimer -= Time.deltaTime;
        if (staminaRegen > 0f) RecoverStamina(staminaRegen * Time.deltaTime);
    }

    /// <summary>
    /// 统一受伤入口：以后玩家攻击只需要拿到对方的 Character / Enemy 调用它。
    /// 已死亡、处于无敌时间或伤害不为正时返回 false，否则扣血并触发对应回调。
    /// </summary>
    public virtual bool OnTakeDamage(DamageInfo info)
    {
        if (IsDead || IsInvincible || info.damage <= 0f) return false;

        currentHealth = Mathf.Max(0f, currentHealth - info.damage);
        invincibleTimer = invincibleDuration;

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnDamaged?.Invoke(this, info);

        if (currentHealth <= 0f) Die();
        else OnHurt(info);
        return true;
    }

    /// <summary>受到伤害但没死时的表现，由子类重写（击退、受击动画、闪白…）</summary>
    protected virtual void OnHurt(DamageInfo info) { }

    /// <summary>生命归零，子类重写时记得先调用 base.Die()</summary>
    protected virtual void Die()
    {
        IsDead = true;
        OnDied?.Invoke(this);
    }

    public virtual void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public bool HasEnoughStamina(float cost) => currentStamina >= cost;

    /// <summary>消耗耐力，不够则返回 false 且不消耗</summary>
    public bool TrySpendStamina(float cost)
    {
        if (cost <= 0f) return true;
        if (currentStamina < cost) return false;
        currentStamina = Mathf.Max(0f, currentStamina - cost);
        return true;
    }

    public void RecoverStamina(float amount)
    {
        if (amount <= 0f) return;
        currentStamina = Mathf.Min(maxStamina, currentStamina + amount);
    }

    /// <summary>复活 / 重开时重置为满状态</summary>
    public virtual void ResetCharacter()
    {
        IsDead = false;
        invincibleTimer = 0f;
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }
}
