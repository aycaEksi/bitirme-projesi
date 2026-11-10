using UnityEngine;

public class Arrow : MonoBehaviour
{
    public float speed = 10f;
    public float lifetime = 3f;
    public int damageAmount = 10;

    private Vector2 direction;
    public void SetDirection(Vector2 dir)
    {
        direction = dir;
        Destroy(gameObject, lifetime);
    }
    // Update is called once per frame
    void Update()
    {
        transform.Translate(direction * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.tag == "Player") return;
        EnemyHealth enemy = collision.GetComponentInParent<EnemyHealth>();
        if (enemy != null)
        {
            enemy.TakeDamage(damageAmount);
            PlayerDataCollector.Instance?.RegisterShotHit();
PlayerDataCollector.Instance?.RegisterEnemyDamage(damageAmount);
            Destroy(gameObject);
        }
        

    }
}
