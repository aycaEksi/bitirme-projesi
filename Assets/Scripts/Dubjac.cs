
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform pointA;
    [SerializeField] private Transform pointB;

    [SerializeField] private GameObject attackHitbox;

    [Header("Movement")]
    [SerializeField] private float patrolSpeed = 1.5f;
    [SerializeField] private float waitTime = 3f;

    [Header("Attack")]
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float attackCooldown = 1.2f;

    private Rigidbody2D rb;
    private Animator animator;
    private Transform player;
    private Transform currentTarget;
    private Vector2 pointAPosition;
    private Vector2 pointBPosition;

    private bool isWaiting;
    private bool isAttacking;

    private float waitTimer;
    private float nextAttackTime;
    private float basePatrolSpeed;
private float baseAttackCooldown;
private Damage attackDamage;
private int baseDamageAmount;

    private void Awake()
    {
        if (pointA == null || pointB == null)
        {
            Debug.LogError("EnemyController requires both patrol point references.", this);
            enabled = false;
            return;
        }

        pointAPosition = pointA.position;
        pointBPosition = pointB.position;
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        if (rb == null || animator == null)
        {
            Debug.LogError("EnemyController requires Rigidbody2D and Animator components.", this);
            enabled = false;
            return;
        }

        GameObject playerObject =
    GameObject.FindGameObjectWithTag("Player");

if (playerObject != null)
{
    player = playerObject.transform;
    //Debug.Log("PLAYER FOUND: " + player.name);
}
else
{
    Debug.LogError("PLAYER NOT FOUND! Player tag kontrol et.");
    enabled = false;
}
currentTarget = pointA;

basePatrolSpeed = patrolSpeed;
baseAttackCooldown = attackCooldown;

if (attackHitbox != null)
{
    attackDamage = attackHitbox.GetComponent<Damage>();

    if (attackDamage != null)
        baseDamageAmount = attackDamage.damageAmount;
    else
        Debug.LogWarning("AttackHitbox üzerinde Damage bulunamadı!", this);
}
    }

    private void Start()
{
    ApplyDifficulty();
}

public void ApplyDifficulty()
{
    if (DifficultyManager.Instance == null ||
        DifficultyManager.Instance.CurrentConfig == null)
        return;

    DifficultyConfig config = DifficultyManager.Instance.CurrentConfig;

    patrolSpeed = basePatrolSpeed * config.enemySpeedMultiplier;
    attackCooldown = baseAttackCooldown * config.attackCooldownMultiplier;

    if (attackDamage != null)
    {
        attackDamage.damageAmount = Mathf.Max(
            1,
            Mathf.RoundToInt(baseDamageAmount * config.enemyDamageMultiplier)
        );
    }

    Debug.Log(
        name + " zorluk uygulandı. Hız: " + patrolSpeed +
        " | Saldırı bekleme: " + attackCooldown
    );
}

    private void Update()
{
    if (player == null)
        return;

    float distance = Mathf.Abs(transform.position.x - player.position.x);

    // Oyuncu saldırı menziline girdiyse saldır
    if (distance <= attackRange)
    {
        FacePlayer();
        animator.SetBool("IsWalking", false);
        TryAttack();
        return;
    }

    // Bekleme süresi
    if (isWaiting)
    {
        waitTimer += Time.deltaTime;

        animator.SetBool("IsWalking", false);

        if (waitTimer >= waitTime)
        {
            isWaiting = false;
            waitTimer = 0f;
        }

        return;
    }

    if (isAttacking)
    {
        animator.SetBool("IsWalking", false);
        return;
    }
}

private void FixedUpdate()
{
    if (player == null)
        return;

    float distance = Mathf.Abs(transform.position.x - player.position.x);

    if (distance <= attackRange || isAttacking || isWaiting)
    {
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        return;
    }

    Patrol();
}

    private void Patrol()
{
    Vector2 targetPosition =
        currentTarget == pointA
        ? pointAPosition
        : pointBPosition;

    float distance = Mathf.Abs(
        rb.position.x - targetPosition.x
    );

    if (distance < 0.1f)
    {
        rb.linearVelocity = Vector2.zero;

        isWaiting = true;
        waitTimer = 0f;

        animator.SetBool("IsWalking", false);

        // Bekleme bittikten sonra gidilecek noktayı belirle
        currentTarget = currentTarget == pointA ? pointB : pointA;

        return;
    }

    float direction = Mathf.Sign(
        targetPosition.x - rb.position.x
    );

    FaceDirection(direction);

    Vector2 newPosition = Vector2.MoveTowards(
        rb.position,
        targetPosition,
        patrolSpeed * Time.fixedDeltaTime
    );

    rb.MovePosition(newPosition);

    animator.SetBool("IsWalking", true);
}

    private void FacePlayer()
    {
        float direction =
            player.position.x - transform.position.x;

        FaceDirection(direction);
    }

    private void FaceDirection(float direction)
    {
        if (Mathf.Abs(direction) < 0.01f)
            return;

        Vector3 scale = transform.localScale;

        scale.x = Mathf.Abs(scale.x) *
                  (direction > 0 ? 1 : -1);

        transform.localScale = scale;
    }

    private void TryAttack()
{
    if (isAttacking || Time.time < nextAttackTime)
        return;

    Debug.Log("ENEMY ATTACK!");

    isAttacking = true;

    nextAttackTime = Time.time + attackCooldown;

    animator.SetBool("IsWalking", false);
    animator.SetTrigger("Attack");
}

    public void RestoreDialogueCooldown(float pausedDuration)
    {
        nextAttackTime += pausedDuration;
    }

    // Animation Events

    public void EnableDamage()
    {
        if (attackHitbox != null)
            attackHitbox.SetActive(true);
    }

    public void DisableDamage()
    {
        if (attackHitbox != null)
            attackHitbox.SetActive(false);
    }

    public void AttackFinished()
    {
        DisableDamage();
        isAttacking = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            transform.position, attackRange
        );

        if (pointA != null && pointB != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(pointA.position, pointB.position);
        }
    }
}
