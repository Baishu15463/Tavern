using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>敌人的状态枚举，SwitchState 用它 + switch 找到对应状态对象。</summary>
public enum EnemyState
{
    None,
    Idle,
    Walk,
    Run,
    Attack,   // 预留给以后会主动攻击的敌人（需要自己创建 attackState）
    Dead,
}

/// <summary>
/// 敌人基类：负责状态机骨架 + 所有敌人通用的能力
/// （移动与房间约束、朝向、扇形感知、受击击退与硬直、死亡、计时器、调试绘制）。
/// 攻击判定不在这里：需要攻击的敌人挂通用 Attack 组件（2D 触发器）并在自己的攻击状态里调用。
/// 某个敌人具体的玩法逻辑写在它自己的 BaseState 子类里，通过 SwitchState(枚举) 切换。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public abstract class Enemy : Character
{
    [Header("初始状态")]
    [SerializeField] protected EnemyState initialState = EnemyState.Walk;

    [Header("移动")]
    [SerializeField] protected float walkSpeed = 1.5f;
    [SerializeField] protected float runSpeed = 3.5f;

    [Header("感知")]
    [Tooltip("正前方扇形检测的距离")]
    [SerializeField] protected float viewDistance = 5f;
    [Tooltip("正前方扇形的总角度（以 facingDir 为中心左右各占一半）")]
    [SerializeField] protected float viewAngle = 90f;
    [Tooltip("检测起点相对敌人位置的偏移")]
    [SerializeField] protected Vector2 eyeOffset = new Vector2(0f, 0.3f);
    [Tooltip("会阻挡视线的层，通常是墙、障碍物所在的 Room 层")]
    [SerializeField] protected LayerMask obstacleMask;

    [Header("受击")]
    [Tooltip("受击硬直时间，期间不主动移动，只受击退力影响")]
    [SerializeField] protected float hurtTime = 0.25f;
    [Tooltip("受击者没有特别指定击退力时使用的默认击退力")]
    [SerializeField] protected float hurtForce = 4f;

    [Header("房间约束")]
    [Tooltip("巡逻 / 追击时与房间可行走边缘保持的距离")]
    [SerializeField] protected float roomEdgePadding = 1f;
    [Tooltip("不在任何房间下时使用的兜底巡逻范围（把敌人手动摆在场景里测试时用）")]
    [SerializeField] protected Vector2 fallbackRoomHalfSize = new Vector2(4f, 3f);

    [Header("接触伤害")]
    [Tooltip("子物体上的 Attack 组件（ContactAttack）。敌人存活期间保持常驻开启，碰到角色就扣血击退；留空自动取子物体")]
    [SerializeField] protected Attack contactAttack;

    [Header("掉落物")]
    [Tooltip("死亡时从列表里随机掉一种，列表填可掉落的物品预制体（比如各种肉）")]
    [SerializeField] protected List<GameObject> dropPrefabs = new List<GameObject>();
    [Tooltip("每次掉落的数量范围（含两端）")]
    [SerializeField] protected Vector2Int dropCountRange = new Vector2Int(1, 2);
    [Tooltip("掉落物相对死亡点的随机偏移半径，0 表示全部叠在同一点")]
    [SerializeField] protected float dropScatterRadius = 0.6f;

    [Header("调试")]
    [SerializeField] protected bool drawGizmos = true;

    // 组件
    protected Rigidbody2D rb;
    protected Animator anim;
    protected SpriteRenderer spriteRenderer;
    protected Collider2D bodyCollider;

    // 目标
    protected Transform target;
    protected Vector2 targetPosition;

    // 移动意图：状态在 LogicUpdate 里设置，FixedUpdate 统一执行
    protected Vector2 facingDir = Vector2.left;   // 素材默认朝左，所以初始朝左
    protected Vector2 moveDir;
    protected float currentSpeed;

    // 受击 / 计时
    protected Transform attacker;
    protected bool isHurt;
    protected float hurtTimer;

    // 状态
    protected BaseState currentState;
    protected BaseState idleState;
    protected BaseState walkState;
    protected BaseState runState;
    protected BaseState attackState;   // 预留，没有则为 null
    protected BaseState deadState;

    private Rect roomRect;
    private Color originalColor = Color.white;
    private bool originalColorCached;

    #region 只读属性（给状态类访问参数）
    public float WalkSpeed => walkSpeed;
    public float RunSpeed => runSpeed;
    public float ViewDistance => viewDistance;
    public float ViewAngle => viewAngle;
    public float HurtTime => hurtTime;
    public Rigidbody2D Body => rb;
    public Collider2D BodyCollider => bodyCollider;
    public Transform Target => target;
    public Vector2 TargetPosition => targetPosition;
    public bool IsHurt => isHurt;
    public Rect RoomRect => roomRect;
    #endregion

    protected override void Awake()
    {
        base.Awake();

        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        bodyCollider = GetComponent<Collider2D>();

        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        roomRect = BuildRoomRect();

        if (contactAttack == null) contactAttack = GetComponentInChildren<Attack>(true);

        InitStates();
    }

    protected virtual void Start()
    {
        // 接触伤害：子物体上的触发器从生成开始一直接触判定
        if (contactAttack != null) contactAttack.ActivatePersistent();

        FindTarget();
        SwitchState(initialState);
    }

    /// <summary>子类在这里 new 出各状态实例并赋给 idleState / walkState / runState / deadState（需要的话还有 attackState）。</summary>
    protected abstract void InitStates();

    protected override void Update()
    {
        base.Update();              // Character：无敌帧、耐力恢复
        UpdateTimers();
        currentState?.LogicUpdate();
    }

    protected virtual void FixedUpdate()
    {
        currentState?.PhysicsUpdate();

        if (IsDead)
        {
            rb.velocity = Vector2.zero;
            return;
        }
        if (isHurt) return;         // 受击硬直：不主动移动，让击退力生效
        if (moveDir == Vector2.zero || currentSpeed <= 0f) return;

        Vector2 next = ClampToRoom(rb.position + moveDir * currentSpeed * Time.fixedDeltaTime);
        rb.MovePosition(next);
    }

    #region 状态切换

    /// <summary>按枚举切换状态：先退出旧状态，再进入新状态。重复切到当前状态或死亡后切别的状态会被忽略。</summary>
    public void SwitchState(EnemyState state)
    {
        BaseState next = state switch
        {
            EnemyState.Idle => idleState,
            EnemyState.Walk => walkState,
            EnemyState.Run => runState,
            EnemyState.Attack => attackState,
            EnemyState.Dead => deadState,
            _ => null,
        };

        if (next == null || next == currentState) return;
        if (IsDead && state != EnemyState.Dead) return;

        currentState?.OnExit();
        currentState = next;
        currentState.OnEnter(this);
    }

    #endregion

    #region 移动与朝向

    /// <summary>设置本帧移动意图：FixedUpdate 会按方向和速度移动，并自动限制在房间内。</summary>
    public void MoveInDirection(Vector2 dir, float speed)
    {
        if (dir.sqrMagnitude < 0.000001f)
        {
            StopMoving();
            return;
        }
        moveDir = dir.normalized;
        currentSpeed = speed;
        SetFacing(moveDir);
    }

    public void StopMoving()
    {
        moveDir = Vector2.zero;
        currentSpeed = 0f;
    }

    /// <summary>
    /// 设置朝向。facingDir 用于正前方检测；野猪贴图只有左右两种，所以只按水平分量翻转 flipX。
    /// 这里不能改 localScale：Boar 生成进房间时 RoomRandomSpawner 会按父级缩放补偿 localScale。
    /// </summary>
    public void SetFacing(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.000001f) return;
        facingDir = dir.normalized;
        if (spriteRenderer != null && Mathf.Abs(dir.x) > 0.01f)
            spriteRenderer.flipX = dir.x > 0f;   // 素材默认朝左
    }

    #endregion

    #region 动画

    /// <summary>按 Animator 里的状态名切换动画（Idle / Walk / Run / Die…），用 CrossFade 不需要在 Controller 里连线。</summary>
    public void PlayAnimation(string stateName, float fade = 0.08f)
    {
        if (anim != null) anim.CrossFade(stateName, fade);
    }

    #endregion

    #region 感知

    protected virtual void FindTarget()
    {
        if (target != null) return;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            target = playerObject.transform;
            targetPosition = target.position;
        }
    }

    /// <summary>正前方扇形检测：在视野距离内、位于朝向扇形内，并且视线没有被障碍物层挡住时返回 true。</summary>
    public bool FoundPlayer()
    {
        if (target == null) FindTarget();
        if (target == null) return false;

        Vector2 eye = (Vector2)transform.position + eyeOffset;
        Vector2 toTarget = (Vector2)target.position - eye;
        float sqrDistance = toTarget.sqrMagnitude;

        if (sqrDistance > viewDistance * viewDistance || sqrDistance < 0.000001f) return false;
        if (Vector2.Angle(facingDir, toTarget) > viewAngle * 0.5f) return false;

        // 只检测障碍物层：中间有墙就看不见
        return Physics2D.Linecast(eye, target.position, obstacleMask).collider == null;
    }

    /// <summary>把目标当前位置记录到 targetPosition（追击中丢失视野时用来追最后看到的位置）。</summary>
    public void FoundPlayerPosition()
    {
        if (target != null) targetPosition = target.position;
    }

    public Vector2 GetDirectionToTarget()
    {
        if (target == null) return facingDir;
        Vector2 dir = (Vector2)target.position - (Vector2)transform.position;
        return dir.sqrMagnitude < 0.000001f ? facingDir : dir.normalized;
    }

    public float GetDistanceToTarget()
    {
        if (target == null) return float.PositiveInfinity;
        return Vector2.Distance(transform.position, target.position);
    }

    #endregion

    #region 计时器

    protected virtual void UpdateTimers()
    {
        if (isHurt)
        {
            hurtTimer -= Time.deltaTime;
            if (hurtTimer <= 0f) isHurt = false;
        }
    }

    #endregion

    #region 受击与死亡

    protected override void OnHurt(DamageInfo info)
    {
        attacker = info.source;
        isHurt = true;
        hurtTimer = hurtTime;

        Vector2 dir = info.knockbackDir;
        if (dir.sqrMagnitude < 0.000001f && info.source != null)
            dir = (Vector2)transform.position - (Vector2)info.source.position;

        if (dir.sqrMagnitude > 0.000001f)
        {
            dir.Normalize();
            float force = info.knockbackForce > 0f ? info.knockbackForce : hurtForce;
            rb.velocity = Vector2.zero;
            rb.AddForce(dir * force, ForceMode2D.Impulse);
        }

        if (info.source != null)
            SetFacing((Vector2)(info.source.position - transform.position));

        StartCoroutine(HurtFlashRoutine());
    }

    /// <summary>受击后在无敌时间内红白闪烁，作为没有受击动画时的通用受击反馈。</summary>
    private IEnumerator HurtFlashRoutine()
    {
        if (spriteRenderer == null) yield break;
        if (!originalColorCached)
        {
            originalColor = spriteRenderer.color;
            originalColorCached = true;
        }

        Color hurtColor = new Color(1f, 0.45f, 0.45f, originalColor.a);
        while (IsInvincible && !IsDead)
        {
            spriteRenderer.color = hurtColor;
            yield return new WaitForSeconds(0.05f);
            spriteRenderer.color = originalColor;
            yield return new WaitForSeconds(0.05f);
        }
        spriteRenderer.color = originalColor;
    }

    protected override void Die()
    {
        base.Die();                           // IsDead = true, 触发 OnDied
        SpawnDrops();                         // 死亡瞬间在死亡位置生成掉落物
        if (contactAttack != null) contactAttack.DeactivatePersistent();
        SwitchState(EnemyState.Dead);         // 死亡表现交给 DeadState
    }

    /// <summary>
    /// 掉落物生成：从 dropPrefabs 随机选一种，按 dropCountRange 随机数量，在死亡位置附近散开生成。
    /// 掉落物是独立对象（不是敌人的子物体），所以敌人随后被销毁不会影响它；
    /// 为了切换场景/卸载房间时不残留，会把它挂到敌人的父节点（房间根节点）下或移到敌人所在场景。
    /// </summary>
    protected virtual void SpawnDrops()
    {
        if (dropPrefabs == null || dropPrefabs.Count == 0) return;

        GameObject prefab = dropPrefabs[Random.Range(0, dropPrefabs.Count)];
        if (prefab == null) return;

        int count = Random.Range(dropCountRange.x, dropCountRange.y + 1);
        if (count <= 0) return;

        for (int i = 0; i < count; i++)
        {
            Vector2 offset = dropScatterRadius > 0f
                ? Random.insideUnitCircle * dropScatterRadius
                : Vector2.zero;
            Vector2 pos = (Vector2)transform.position + offset;

            GameObject drop = Instantiate(prefab, pos, Quaternion.identity);

            // Instantiate 出来的对象默认落在 active scene；挂到父节点 / 移到本对象所在场景，保证随房间一起卸载
            if (transform.parent != null)
                drop.transform.SetParent(transform.parent, true);
            else
                SceneManager.MoveGameObjectToScene(drop, gameObject.scene);
        }
    }

    #endregion

    #region 房间约束

    private Rect BuildRoomRect()
    {
        RoomRandomSpawner spawner = GetComponentInParent<RoomRandomSpawner>();
        Vector2 center;
        Vector2 halfSize;

        if (spawner != null && spawner.center != null)
        {
            center = spawner.center.position;
            halfSize = spawner.walkableHalfSize;
        }
        else
        {
            center = transform.position;
            halfSize = fallbackRoomHalfSize;
        }

        halfSize -= Vector2.one * roomEdgePadding;
        halfSize = Vector2.Max(halfSize, Vector2.zero);
        return new Rect(center - halfSize, halfSize * 2f);
    }

    /// <summary>把坐标限制在当前房间的可行走矩形内（敌人不会离开房间）。</summary>
    public Vector2 ClampToRoom(Vector2 position)
    {
        return new Vector2(
            Mathf.Clamp(position.x, roomRect.xMin, roomRect.xMax),
            Mathf.Clamp(position.y, roomRect.yMin, roomRect.yMax));
    }

    public bool IsInsideRoom(Vector2 position)
    {
        return roomRect.Contains(position);
    }

    /// <summary>在房间内随机取一个点：不压障碍物，且从当前位置到该点的直线不穿墙。成功返回 true。</summary>
    public bool TryGetRandomPointInRoom(out Vector2 point, float clearance = 0.5f, int maxTry = 60)
    {
        for (int i = 0; i < maxTry; i++)
        {
            Vector2 candidate = new Vector2(
                Random.Range(roomRect.xMin, roomRect.xMax),
                Random.Range(roomRect.yMin, roomRect.yMax));

            if (Physics2D.OverlapCircle(candidate, clearance, obstacleMask) != null) continue;
            if (Physics2D.Linecast(transform.position, candidate, obstacleMask).collider != null) continue;

            point = candidate;
            return true;
        }

        point = transform.position;
        return false;
    }

    #endregion

    #region 调试

    protected virtual void OnDrawGizmosSelected()
    {
        if (!drawGizmos) return;

        // 正前方扇形
        Vector3 eye = transform.position + (Vector3)eyeOffset;
        Gizmos.color = Color.yellow;
        int steps = 16;
        Vector3 previous = Vector3.zero;
        for (int i = 0; i <= steps; i++)
        {
            float angle = Mathf.Lerp(viewAngle * 0.5f, -viewAngle * 0.5f, i / (float)steps);
            Vector3 direction = Quaternion.Euler(0f, 0f, angle) * (Vector3)facingDir;
            Vector3 current = eye + direction * viewDistance;

            if (i > 0) Gizmos.DrawLine(previous, current);
            if (i == 0 || i == steps) Gizmos.DrawLine(eye, current);
            previous = current;
        }

        // 房间可行走矩形
        Rect rect = Application.isPlaying ? roomRect : BuildRoomRect();
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(new Vector3(rect.center.x, rect.center.y, 0f), new Vector3(rect.width, rect.height, 0f));
    }

    #endregion
}
