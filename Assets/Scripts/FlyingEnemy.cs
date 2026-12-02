using UnityEngine;
using UnityEngine.AI;

public class FlyingEnemy : MonoBehaviour
{
    [Header("Parameters")]
    public float detectionRange = 6f;
    public float updateRate = 0.2f;

    [Header("Private Variables")]
    private Transform player;
    private NavMeshAgent agent;
    private float nextUpdateTime;
    private SpriteRenderer spriteRenderer;
     [Header("DDA Variables")]
    private float baseAgentSpeed;
    private Damage enemyDamage;
private int baseDamageAmount;
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogError("FlyingEnemy requires a NavMeshAgent component.", this);
            enabled = false;
            return;
        }
        baseAgentSpeed = agent.speed;
enemyDamage = GetComponentInChildren<Damage>();

if (enemyDamage != null)
    baseDamageAmount = enemyDamage.damageAmount;

ApplyDifficulty();

        agent.updateRotation = false;
        agent.updateUpAxis = false;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null)
        {
            Debug.LogError("FlyingEnemy could not find a GameObject tagged 'Player'.", this);
            enabled = false;
            return;
        }

        player = playerObject.transform;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    void Update()
    {
        if (player == null || agent == null)
            return;

        float distance = Vector2.Distance(transform.position, player.position);
        if (distance <= detectionRange)
        {
            if (agent.isOnNavMesh && Time.time >= nextUpdateTime)
            {
                agent.SetDestination(player.position);
                nextUpdateTime = Time.time + updateRate;
            }
        }
        else if (agent.isOnNavMesh)
        {
            agent.ResetPath();
        }

        if (spriteRenderer == null)
            return;

        if (agent.velocity.x > 0)
        {
            spriteRenderer.flipX = true;
        }
        else if (agent.velocity.x < 0)
        {
            spriteRenderer.flipX = false;
        }
    }
    private void ApplyDifficulty()
{
    if (DifficultyManager.Instance == null ||
        DifficultyManager.Instance.CurrentConfig == null)
        return;

    DifficultyConfig config = DifficultyManager.Instance.CurrentConfig;

    agent.speed = baseAgentSpeed * config.enemySpeedMultiplier;

    if (enemyDamage != null)
    {
        enemyDamage.damageAmount = Mathf.Max(
            1,
            Mathf.RoundToInt(baseDamageAmount * config.enemyDamageMultiplier)
        );
    }
}
}
