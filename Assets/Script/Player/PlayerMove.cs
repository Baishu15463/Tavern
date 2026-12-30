using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMove : Character
{
    [Header("移动设置")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private bool useRigidbody = true;
    [SerializeField] private bool normalizeDiagonal = true;

    [SerializeField] private Animator animator;

    [Header("受击")]
    [Tooltip("受击硬直时间，期间不响应移动输入，只受击退力推动")]
    [SerializeField] private float hurtStunTime = 0.2f;
    [Tooltip("没有指定击退力时使用的默认击退速度")]
    [SerializeField] private float defaultKnockbackForce = 6f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private bool isHurt;
    private float hurtTimer;
    private Color originalColor = Color.white;
    private bool originalColorCached;
    private Coroutine hurtFlashCoroutine;

    // 当前帧的输入（每帧在 Update 里刷新，FixedUpdate 里使用）
    private Vector2 moveInput;


    // 最后朝向，用于静止时决定播放哪个方向的 Idle
    private Vector2 lastMoveDirection = Vector2.down;
    [Header("UI")]
    public GameObject myBag;
    [SerializeField] private GameObject cookUI;

    [Header("状态")]
    bool isBagOpen = false;
    private bool isMoving;

    public bool IsBagOpen => isBagOpen;
    public bool IsHurt => isHurt;

    protected override void Awake()
    {
        base.Awake();   // Character：初始化生命、耐力等

        rb = GetComponent<Rigidbody2D>();
        if (rb == null && useRigidbody)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }

        if (animator == null)
            animator = GetComponent<Animator>();

        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    protected override void Update()
    {
        base.Update();  // Character：受击无敌计时、耐力恢复
        UpdateHurt();
        OpenBag();
        //OpenCookUI();
        ReadInput();
    }

    void FixedUpdate()
    {
        if (IsDead || isHurt) return;   // 死亡或受击硬直期间跳过主动移动，让击退速度生效
        Move();
    }

    void OpenBag()
    {
        if (myBag != null && Input.GetKeyDown(KeyCode.E))
        {
            isBagOpen = !isBagOpen;
            myBag.SetActive(isBagOpen);
        }
    }//打开背包

    // 读取输入，判定 isMoving，更新动画参数
    void ReadInput()// 在 Update 中调用，检测输入，更新动画参数
    {
        if (isBagOpen)
        {
            moveInput = Vector2.zero;
        }
        else
        {
            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            moveInput = new Vector2(horizontal, vertical);

            if (normalizeDiagonal && moveInput.magnitude > 1f)
                moveInput.Normalize();
        }

        // 每帧重新判定：有输入就是 true，没输入就是 false
        isMoving = moveInput != Vector2.zero;

        // 记录最后朝向（仅在有输入时更新，保持朝向不变）
        if (isMoving)
            lastMoveDirection = moveInput;

        // 更新动画参数
        if (animator != null)
        {
            animator.SetBool("isMoving", isMoving);

            if (isMoving)
            {
                animator.SetFloat("moveX", moveInput.x);
                animator.SetFloat("moveY", moveInput.y);
            }
            else
            {
                animator.SetFloat("idleX", lastMoveDirection.x);
                animator.SetFloat("idleY", lastMoveDirection.y);
            }
        }
    }

    void Move()// 在 FixedUpdate 中调用，使用 Rigidbody 或 Transform 移动，与Move检测输入分开，避免在 Update 中直接移动
    {
        if (useRigidbody && rb != null)
        {
            rb.MovePosition(rb.position + moveInput * moveSpeed * Time.fixedDeltaTime);
        }
        else
        {
            transform.Translate(moveInput * moveSpeed * Time.deltaTime, Space.World);
        }
    }

    public Vector2 GetLastMoveDirection()
    {
        return lastMoveDirection;
    }

    #region 受击

    /// <summary>被敌人接触伤害 / 陷阱等命中时由 Character.OnTakeDamage 调用：击退 + 短硬直 + 无敌闪烁。</summary>
    protected override void OnHurt(DamageInfo info)
    {
        isHurt = true;
        hurtTimer = hurtStunTime;

        Vector2 dir = info.knockbackDir;
        if (dir.sqrMagnitude < 0.000001f && info.source != null)
            dir = (Vector2)transform.position - (Vector2)info.source.position;

        if (rb != null && dir.sqrMagnitude > 0.000001f)
        {
            float force = info.knockbackForce > 0f ? info.knockbackForce : defaultKnockbackForce;
            rb.velocity = Vector2.zero;
            rb.AddForce(dir.normalized * force, ForceMode2D.Impulse);
        }

        PlayHurtFlash();
    }

    private void UpdateHurt()
    {
        if (!isHurt) return;
        hurtTimer -= Time.deltaTime;
        if (hurtTimer <= 0f)
        {
            isHurt = false;
            if (rb != null) rb.velocity = Vector2.zero;
        }
    }

    private void PlayHurtFlash()
    {
        if (spriteRenderer == null) return;
        if (!originalColorCached)
        {
            originalColor = spriteRenderer.color;
            originalColorCached = true;
        }
        if (hurtFlashCoroutine != null) StopCoroutine(hurtFlashCoroutine);
        spriteRenderer.color = originalColor;
        hurtFlashCoroutine = StartCoroutine(HurtFlashRoutine());
    }

    /// <summary>无敌时间内红白闪烁，作为没有受击动画时的通用受击反馈。</summary>
    private IEnumerator HurtFlashRoutine()
    {
        Color hurtColor = new Color(1f, 0.4f, 0.4f, originalColor.a);
        while (IsInvincible && !IsDead)
        {
            spriteRenderer.color = hurtColor;
            yield return new WaitForSeconds(0.05f);
            spriteRenderer.color = originalColor;
            yield return new WaitForSeconds(0.05f);
        }
        spriteRenderer.color = originalColor;
        hurtFlashCoroutine = null;
    }

    #endregion

    private void OpenCookUI()// 打开厨房系统UI
    {
        if(cookUI != null && Input.GetKeyDown(KeyCode.C))
        {
            cookUI.SetActive(!cookUI.activeSelf);
        }
    }

    
}