using System.Collections;
using UnityEngine;

public enum EnemyState
{
    Patrol,  // 巡逻：四处闲逛
    Attack, // 攻击：发现玩家，开枪战斗
    Normal // 归位：玩家跑太远了，回到原来的位置
}

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(Health))]
public class Enemy : MonoBehaviour
{
    public float detectRadius = 7f;
    public float loseRadius = 15f;
    public float minAttackDist = 2f;
    public float maxAttackDist = 5f;
    public float attackDuration = 1.2f;
    public float ceaseDuration = 3f;
    public float patrolSpeed = 3f;
    public float chaseSpeed = 5f;
    public float retreatSpeed = 4f;
    public float returnSpeed = 4f;
    public float patrolRadius = 3f;

    private EnemyState state = EnemyState.Patrol;
    private Vector2? anchorPoint;
    private float attackTimer;
    private bool isAttacking = true;
    private Vector2 patrolTarget;
    private float patrolWaitTimer;
    private Vector2 patrolCenter;

    private Health health;
    private EnemyGun enemyGun;
    private Rigidbody2D rigidbody2D;
    private Animator animator;
    private Transform playerTransform;
    private Collider2D[] colliders2D;
    private SpriteRenderer[] spriteRenderers;
    private Coroutine recycleCoroutine;
    private bool hasInitializedPatrolCenter;

    private void Awake()
    {
        CacheReferences();
        EnsureColliderConfig();
        health.Damaged += OnEnemyDamaged;
        health.Died += OnEnemyDie;
    }

    private void Start()
    {
        CacheReferences();
        EnsureColliderConfig();
        EnsureEnemyLayer();
        CachePlayer();

        if (!hasInitializedPatrolCenter)
        {
            patrolCenter = transform.position;
            hasInitializedPatrolCenter = true;
        }

        ResetEnemy();
    }

    private void OnEnable()
    {
        CacheReferences();
        EnsureColliderConfig();
        EnsureEnemyLayer();
        CachePlayer();

        if (!hasInitializedPatrolCenter)
        {
            patrolCenter = transform.position;
            hasInitializedPatrolCenter = true;
        }

        ResetEnemy();
    }

    private void OnDestroy()
    {
        if (health == null)
            return;

        health.Damaged -= OnEnemyDamaged;
        health.Died -= OnEnemyDie;
    }

    private void Update()
    {
        if (health == null || health.isDead)
            return;

        if (playerTransform == null)
            CachePlayer();

        if (playerTransform == null)
        {
            MoveToward(transform.position, 0f);
            SetMoving(false);
            enemyGun.TriggerFire(false);
            return;
        }

        switch (state)
        {
            case EnemyState.Patrol:
                UpdatePatrol();
                break;
            case EnemyState.Attack:
                UpdateAttack();
                break;
            case EnemyState.Normal:
                UpdateNormal();
                break;
        }
    }

    private void UpdatePatrol()
    {
        // 先检查：玩家是不是走进侦测范围了？
        CheckTransitionToAttack();
        if (state != EnemyState.Patrol)
            return;

        enemyGun.TriggerFire(false);
         // 如果还在"原地发呆计时"中
        if (patrolWaitTimer > 0f)
        {
            patrolWaitTimer -= Time.deltaTime;
            MoveToward(transform.position, 0f);
            SetMoving(false);
            return;
        }
        // 如果走到了目标点附近
        if (Vector2.Distance(transform.position, patrolTarget) < 0.25f)
        {
            patrolWaitTimer = Random.Range(1f, 3f);
            patrolTarget = GetRandomPatrolTarget();
            MoveToward(transform.position, 0f);
            SetMoving(false);
            return;
        }
        // 正常走向巡逻目标
        MoveToward(patrolTarget, patrolSpeed);
    }

    private void UpdateAttack()
    {
        // 检查：玩家是不是跑太远了？（超过15米）
        CheckTransitionToNormal();
        if (state != EnemyState.Attack)
            return;
         // 1. 计算方向：我在哪？玩家在哪？
        Vector2 playerPosition = playerTransform.position;
        Vector2 toPlayer = playerPosition - (Vector2)transform.position;
        float distanceToPlayer = toPlayer.magnitude; // 距离
        Vector2 normalizedToPlayer = distanceToPlayer > Mathf.Epsilon ? toPlayer / distanceToPlayer : Vector2.right; 

        // 2. 让枪瞄准玩家，让自己面朝玩家
        enemyGun.SetAimTarget(playerPosition);
        UpdateFacing(normalizedToPlayer);

        // 3. 控制"射击-停火"节奏（像呼吸一样有节奏地开枪）
        attackTimer += Time.deltaTime;
        enemyGun.TriggerFire(isAttacking);
        // 4. 根据距离决定走位：后退/追击/站撸
        HandleAttackMovement(distanceToPlayer, normalizedToPlayer);
        // 5. 控制攻击/停火循环
        if (isAttacking && attackTimer >= attackDuration)
        {
            isAttacking = false;
            attackTimer = 0f;
            enemyGun.TriggerFire(false);
        }
        else if (!isAttacking && attackTimer >= ceaseDuration)
        {
            isAttacking = true;
            attackTimer = 0f;
        }
    }

    private void UpdateNormal()
    {
        enemyGun.TriggerFire(false); // 不射击

        // 如果没有锚点（异常情况），回到巡逻
        if (anchorPoint == null)
        {
            state = EnemyState.Patrol;
            patrolTarget = GetRandomPatrolTarget();
            return;
        }

        // 朝锚点走
        MoveToward(anchorPoint.Value, returnSpeed);
        // 走到锚点附近了，恢复巡逻
        if (Vector2.Distance(transform.position, anchorPoint.Value) < 0.5f)
        {
            anchorPoint = null;
            patrolTarget = GetRandomPatrolTarget();
            patrolWaitTimer = Random.Range(1f, 3f);
            state = EnemyState.Patrol;
        }
    }

    private void CheckTransitionToAttack()
    {
        if (GetDistanceToPlayer() > detectRadius)
            return;

        state = EnemyState.Attack;
        anchorPoint = transform.position;
        isAttacking = true;
        attackTimer = 0f;
    }

    private void CheckTransitionToNormal()
    {
        if (anchorPoint == null || playerTransform == null)
            return;

        if (Vector2.Distance(playerTransform.position, anchorPoint.Value) > loseRadius)
        {
            state = EnemyState.Normal;
            enemyGun.TriggerFire(false);
            attackTimer = 0f;
        }
    }

    private void HandleAttackMovement(float distanceToPlayer, Vector2 normalizedToPlayer)
    {
        if (distanceToPlayer < minAttackDist)
        {
            MoveToward((Vector2)transform.position - normalizedToPlayer, retreatSpeed);
        }
        else if (distanceToPlayer > maxAttackDist)
        {
            MoveToward(playerTransform.position, chaseSpeed);
        }
        else
        {
            MoveToward(transform.position, 0f);
        }
    }

    private void MoveToward(Vector2 target, float moveSpeed)
    {
        // 计算"目标 - 当前位置"的方向
        Vector2 offset = target - (Vector2)transform.position;
        // 如果距离很小，速度设为0（防止鬼畜抖动）
        Vector2 velocity = offset.sqrMagnitude > 0.0001f 
            ? offset.normalized * moveSpeed  // 有距离：朝目标移动
            : Vector2.zero;                 // 没距离：停下
        // 直接设置刚体速度（和玩家移动方式一样）
        rigidbody2D.linearVelocity = velocity;

        // 面朝移动方向
        if (velocity != Vector2.zero)
            UpdateFacing(velocity);

        // 同步动画
        SetMoving(velocity != Vector2.zero);
    }

    private Vector2 GetRandomPatrolTarget()
    {
        return patrolCenter + Random.insideUnitCircle * patrolRadius;
    }

    private float GetDistanceToPlayer()
    {
        if (playerTransform == null)
            return float.MaxValue;

        return Vector2.Distance(transform.position, playerTransform.position);
    }

    private void OnEnemyDamaged(int currentHealth, int maxHealth)
    {
        Debug.Log($"{gameObject.name} HP: {currentHealth}/{maxHealth}");
    }

    // 敌人死亡时调用
    private void OnEnemyDie()
    {
        Debug.Log($"{gameObject.name}: 该敌人已死亡");
        enemyGun.TriggerFire(false); // 停火
        rigidbody2D.linearVelocity = Vector2.zero; // 停下
        animator.SetBool("isMoving", false); // 播放待机动画（或死亡动画）
        // 把自己"隐形"：关掉碰撞体和渲染
        foreach (Collider2D collider2D in colliders2D)
            collider2D.enabled = false; 

        foreach (SpriteRenderer renderer in spriteRenderers)
            renderer.enabled = false;

        if (enemyGun != null)
            enemyGun.enabled = false;  // 关闭武器

        if (recycleCoroutine != null)
            StopCoroutine(recycleCoroutine);
        // 0.5秒后回收到对象池
        recycleCoroutine = StartCoroutine(DelayRecycle());
    }

    private IEnumerator DelayRecycle()
    {
        yield return new WaitForSeconds(0.5f);
        recycleCoroutine = null;
        ObjectPool.Instance.PushObject(gameObject);
    }

    private void ResetEnemy()
    {
        if (health != null)
        {
            health.maxHealth = 50;
            health.invincibleDuration = 0.2f;
            health.ResetHealth();
        }

        if (recycleCoroutine != null)
        {
            StopCoroutine(recycleCoroutine);
            recycleCoroutine = null;
        }

        state = EnemyState.Patrol;
        anchorPoint = null;
        attackTimer = 0f;
        isAttacking = true;
        patrolWaitTimer = Random.Range(0.5f, 1.5f);
        patrolTarget = GetRandomPatrolTarget();

        rigidbody2D.linearVelocity = Vector2.zero;
        SetMoving(false);

        foreach (Collider2D collider2D in colliders2D)
            collider2D.enabled = true;

        foreach (SpriteRenderer renderer in spriteRenderers)
            renderer.enabled = true;

        if (enemyGun != null)
        {
            enemyGun.enabled = true;
            enemyGun.TriggerFire(false);
            enemyGun.SetAimTarget(transform.position + transform.right);
        }
    }

    private void CacheReferences()
    {
        health = GetComponent<Health>();
        enemyGun = GetComponentInChildren<EnemyGun>(true);
        rigidbody2D = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        colliders2D = GetComponentsInChildren<Collider2D>(true);
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
    }

    private void EnsureEnemyLayer()
    {
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0 && gameObject.layer != enemyLayer)
            gameObject.layer = enemyLayer;
    }

    private void EnsureColliderConfig()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
            return;

        if (col.isTrigger)
            col.isTrigger = false;

        if (rigidbody2D != null && rigidbody2D.bodyType != RigidbodyType2D.Dynamic)
            rigidbody2D.bodyType = RigidbodyType2D.Dynamic;

        if (rigidbody2D != null)
        {
            rigidbody2D.constraints = RigidbodyConstraints2D.FreezeRotation;
            rigidbody2D.gravityScale = 0f;
        }
    }

    private void CachePlayer()
    {
        GameObject player = GameObject.Find("Player");
        if (player != null)
            playerTransform = player.transform;
    }

    private void SetMoving(bool isMoving)
    {
        animator.SetBool("isMoving", isMoving);
    }

    private void UpdateFacing(Vector2 lookDirection)
    {
        if (lookDirection.x >= 0f)
            transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        else
            transform.rotation = Quaternion.Euler(0f, 180f, 0f);
    }
}
