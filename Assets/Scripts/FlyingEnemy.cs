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
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogError("FlyingEnemy requires a NavMeshAgent component.", this);
            enabled = false;
            return;
        }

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
}
