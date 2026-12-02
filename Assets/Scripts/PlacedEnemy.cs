using UnityEngine;

public class Enemy : MonoBehaviour
{
    
    public float speed = 2f;    
    public Transform[] points;

    private int i;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;
    [Header("DDA Variables")]
    private float baseSpeed;
    private Damage enemyDamage;
private int baseDamageAmount;

      void Start()
{
    spriteRenderer = GetComponent<SpriteRenderer>();
    rb = GetComponent<Rigidbody2D>();

    baseSpeed = speed;

    enemyDamage = GetComponentInChildren<Damage>();

    if (enemyDamage != null)
        baseDamageAmount = enemyDamage.damageAmount;

    ApplyDifficulty();
}

    void FixedUpdate()
    {
        if (Vector2.Distance(rb.position, points[i].position) < 0.25f)
        {
            i++;
            if (i == points.Length)
            {
                i = 0;
            }
        }
        Vector2 newPosition = Vector2.MoveTowards(rb.position, points[i].position, speed * Time.deltaTime);
        rb.MovePosition(newPosition);
       
        //spriteRenderer.flipX = (transform.position.x - points[i].position.x) < 0f;
    
    }
    private void ApplyDifficulty()
{
    if (DifficultyManager.Instance == null ||
        DifficultyManager.Instance.CurrentConfig == null)
        return;

    DifficultyConfig config = DifficultyManager.Instance.CurrentConfig;

    speed = baseSpeed * config.enemySpeedMultiplier;

    if (enemyDamage != null)
    {
        enemyDamage.damageAmount = Mathf.Max(
            1,
            Mathf.RoundToInt(baseDamageAmount * config.enemyDamageMultiplier)
        );
    }
}
}
