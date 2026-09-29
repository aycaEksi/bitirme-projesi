
using System.Runtime.InteropServices.WindowsRuntime;
using Unity.VisualScripting;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections;

public class Player : MonoBehaviour
{
    public Rigidbody2D rb;

    [Header("Player Stats")]
    public int health = 100;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private bool canTakeDamage = true;

    [Header("Movement")]    
    public float moveSpeed = 5f;
    float horizontalMovement;
    
    [Header("Jump")]
    public float jumpPower = 7f;
    float verticalMovement;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;
    private bool isGrounded;

    [Header("Coins")]
    public int coins;

    [Header("UI")]
    public Image healthImage;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        rb.linearVelocity = new Vector2(horizontalMovement * moveSpeed, rb.linearVelocityY);
        healthImage.fillAmount = health / 100f;

        if (transform.position.y < -10f)
        {
            Die();
        }
        if (horizontalMovement > 0)
        {
            spriteRenderer.flipX = false;
        }
        else if (horizontalMovement < 0)
        {
            spriteRenderer.flipX = true;
        }
        SetAnimation(horizontalMovement);
    }

    private void FixedUpdate()
    {
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }

    private void SetAnimation(float horizontalMovement)
    {
        if (isGrounded)
        {
            if (horizontalMovement == 0)
            {
                animator.Play("player_idle");
            }
            else 
            {
                animator.Play("player_idle");
            }
        }
        else
        {
            if(rb.linearVelocityY > 0)
            {
                animator.Play("player_jump");
            }
            else
            {
                animator.Play("player_fall");
            }
        }
    }

    public void Move(InputAction.CallbackContext context)
    {
        horizontalMovement = context.ReadValue<Vector2>().x;
    }

    public void Jump(InputAction.CallbackContext context)
    {
    if(context.performed && isGrounded)
    {
       rb.AddForce(Vector2.up * jumpPower, ForceMode2D.Impulse);
       Debug.Log(rb.position);
    }
    

    }
    private void OnCollisionEnter2D(Collision2D collision)
{
    Damage damage = collision.gameObject.GetComponent<Damage>();

    if (damage != null && canTakeDamage)
    {
        health -= damage.damageAmount;
        Debug.Log("COLLISION: " + collision.gameObject.name);
        Debug.Log("Player Health: " + health);

        rb.AddForce(Vector2.up * jumpPower, ForceMode2D.Impulse);
        StartCoroutine(BlinkRed());

        if (health <= 0)
        {
            Die();
        }
    }
}
private IEnumerator DamageCooldown()
{
    canTakeDamage = false;

    yield return new WaitForSeconds(1f);

    canTakeDamage = true;
}

    private IEnumerator BlinkRed()
        {
            spriteRenderer.color = Color.red;
            yield return new WaitForSeconds(0.1f);
            spriteRenderer.color = Color.white;
        }

    private void Die()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }
}
