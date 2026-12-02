
using System.Runtime.InteropServices.WindowsRuntime;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections;

public class Player : MonoBehaviour
{
    [Header("Components")]
    public Rigidbody2D rb;
    private CapsuleCollider2D cc;

    [Header("Player Stats")]
    public int health = 100;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private bool canTakeDamage = true;
    private bool isDead = false;

    [Header("Movement")]
    public float moveSpeed = 5f;
    float horizontalMovement;
    private bool isKnockedBack;

    [Header("Jump")]
    public float jumpPower = 7f;
    float verticalMovement;
    private bool isJumping;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;
    private bool isGrounded;

    [Header("Shooting")]
    public GameObject arrowPrefab;
    public float arrowRate;

    private float arrowTimer;

    [Header("Coins")]
    public int coins;

    [Header("UI")]
    public Image healthImage;

    [Header("Variables")]
    private Vector2 colliderSize;
    [SerializeField] private float slopeCheckDistance;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        cc = GetComponent<CapsuleCollider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        colliderSize = cc.size;
    }

    void Update()
    {
        if (transform.position.y < -10f)
        {
            Die();
        }

        if (horizontalMovement > 0)
            spriteRenderer.flipX = false;
        else if (horizontalMovement < 0)
            spriteRenderer.flipX = true;

        SetAnimation(horizontalMovement);
        if (healthImage != null)
            healthImage.fillAmount = health / 100f;
        //HandleArrowShooting();
        if (arrowTimer > 0)
{
    arrowTimer -= Time.deltaTime;
}
    }

    private void FixedUpdate()
    {
        isGrounded = Physics2D.OverlapCircle(
            groundCheck.position,
            groundCheckRadius,
            groundLayer
        );

        if (rb.linearVelocityY < 0)
        {
            isJumping = false;
        }

        // Knockback sırasında normal hareketi uygulama
        if (!isKnockedBack)
        {
            rb.linearVelocity = new Vector2(
                horizontalMovement * moveSpeed,
                rb.linearVelocityY
            );
        }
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
                animator.Play("player_run");
            }
        }
        else
        {
            if (rb.linearVelocityY > 0)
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
        horizontalMovement = DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive
            ? 0f : context.ReadValue<Vector2>().x;
    }


    public void Jump(InputAction.CallbackContext context)
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
            return;

        if (context.performed && isGrounded)
        {
            isJumping = true;

            rb.AddForce(Vector2.up * jumpPower, ForceMode2D.Impulse);

            //Debug.Log(rb.position);
            //Debug.Log("JUMP CALLBACK ÇALIŞTI");

           // PlayerDataCollector.Instance?.RegisterJump();
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        Damage damage = collision.gameObject.GetComponent<Damage>();

        if (damage != null)
            TakeDamage(damage);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Damage damage = collision.GetComponent<Damage>();

        if (damage != null)
            TakeDamage(damage);
    }
    private void TakeDamage(Damage damage)
    {
        if (!canTakeDamage || (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive))
            return;

        canTakeDamage = false;

        health -= damage.damageAmount;

        PlayerDataCollector.Instance?.RegisterDamage(damage.damageAmount);

        Debug.Log("PLAYER DAMAGED: " + damage.name);
        Debug.Log("Player Health: " + health.ToString());

        isKnockedBack = true;

        if (damage.knockbackUp)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                0f
            );

            rb.AddForce(
                Vector2.up * damage.knockbackForce,
                ForceMode2D.Impulse
            );
        }
        else
        {
            Transform source = damage.damageSource != null
                ? damage.damageSource
                : damage.transform;

            float direction = Mathf.Sign(
                transform.position.x - source.position.x
            );

            if (direction == 0)
                direction = 1f;

            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );

            rb.AddForce(
                new Vector2(direction, 0.35f) * damage.knockbackForce,
                ForceMode2D.Impulse
            );
        }

        StartCoroutine(KnockbackDuration());
        StartCoroutine(DamageCooldown());
        StartCoroutine(BlinkRed());

        if (health <= 0)
        {
            Die();
        }
    }
    private IEnumerator WaitForGameplaySeconds(float seconds)
    {
        float remaining = seconds;
        while (remaining > 0f)
        {
            yield return null;
            if (DialogueManager.Instance == null || !DialogueManager.Instance.IsDialogueActive)
                remaining -= Time.deltaTime;
        }
    }

    private IEnumerator KnockbackDuration()
    {
        yield return WaitForGameplaySeconds(0.25f);

        isKnockedBack = false;
    }
    private IEnumerator DamageCooldown()
    {
        canTakeDamage = false;

        yield return WaitForGameplaySeconds(1f);

        canTakeDamage = true;
    }

    private IEnumerator BlinkRed()
    {
        spriteRenderer.color = Color.red;
        yield return WaitForGameplaySeconds(0.1f);
        spriteRenderer.color = Color.white;
    }


    private void Die()
{
    if (isDead)
        return;

    isDead = true;

    PlayerDataCollector.Instance?.RegisterDeath();

    UnityEngine.SceneManagement.SceneManager.LoadScene(
        UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
    );
}

    public void HandleArrowShooting(InputAction.CallbackContext context)
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
            return;

        if(context.performed && arrowTimer <= 0f)
        {
            ShootArrow();
            PlayerDataCollector.Instance?.RegisterShotFired();
            arrowTimer = arrowRate;
        }
    }

    private void ShootArrow()
    {
        GameObject arrow = Instantiate(arrowPrefab, transform.position, Quaternion.identity);
        Arrow arrowScript = arrow.GetComponent<Arrow>();
        if (spriteRenderer.flipX)
        {
            arrowScript.SetDirection(Vector2.left);
        }
        else
        {
            arrowScript.SetDirection(Vector2.right);
        }
        
    }
}
