using UnityEngine;

public class Damage : MonoBehaviour
{
    public int damageAmount = 10;
    public Transform damageSource;

    [Header("Knockback")]
    public bool knockbackUp = false;
    public float knockbackForce = 5f;
}