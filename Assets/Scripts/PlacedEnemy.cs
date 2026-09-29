using UnityEngine;

public class Enemy : MonoBehaviour
{
    
    public float speed = 2f;    
    public Transform[] points;

    private int i;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;

       void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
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
}
