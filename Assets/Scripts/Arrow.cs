using UnityEngine;

public class Arrow : MonoBehaviour
{
    public float speed = 10f;
    public float lifetime = 3f;
    public int damageAmount = 10;

    private Vector2 direction;
    private bool hasHit = false;

    public void SetDirection(Vector2 dir)
    {
        direction = dir;
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        transform.Translate(direction * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasHit) return;

        // Oyuncuya çarparsa bir şey yapma.
        if (collision.CompareTag("Player")) return;

        EnemyHealth enemy = collision.GetComponentInParent<EnemyHealth>();

        if (enemy != null)
        {
            hasHit = true;

            enemy.TakeDamage(damageAmount);

            PlayerDataCollector.Instance?.RegisterShotHit();
            PlayerDataCollector.Instance?.RegisterEnemyDamage(damageAmount);

            Destroy(gameObject);
            return;
        }

        // Ground, duvar veya başka bir objeye çarparsa yok ol.
        if (collision.CompareTag("Ground"))
        {
            hasHit = true;
            Destroy(gameObject);
        }
    }
}