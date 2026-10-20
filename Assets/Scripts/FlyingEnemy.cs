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
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        player = GameObject.FindGameObjectWithTag("Player").transform;
        spriteRenderer =GetComponentInChildren<SpriteRenderer>();
    }

    void Update()
    {
        float distance = Vector2.Distance(transform.position, player.position);
        if (distance <= detectionRange)
        {
            if (Time.time >= nextUpdateTime)
            {
                agent.SetDestination(player.position);
                nextUpdateTime = Time.time + updateRate;
            }
        }
        else
        {
            agent.ResetPath();
        }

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
