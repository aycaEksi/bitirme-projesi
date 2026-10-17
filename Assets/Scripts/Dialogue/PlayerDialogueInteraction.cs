
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerDialogueInteraction : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private float interactionRange = 1.5f;
    [SerializeField] private LayerMask npcLayer;

    [Header("UI")]
    [SerializeField] private GameObject interactionPrompt;

    private NPCDialogue closestNPC;

    private void Start()
    {
        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);
    }

    private void Update()
    {
        // Diyalog açıksa etkileşim uyarısını gizle.
        if (DialogueManager.Instance == null ||
            DialogueManager.Instance.IsDialogueActive)
        {
            closestNPC = null;
            SetPromptVisible(false);
            return;
        }

        // Yakındaki en uygun NPC'yi bul.
        closestNPC = FindClosestNPC();

        // NPC varsa E - Konuş uyarısını göster.
        SetPromptVisible(closestNPC != null);

        // E tuşuyla konuş.
        if (closestNPC != null &&
            Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            DialogueManager.Instance.StartDialogue(
                closestNPC.Dialogue
            );

            SetPromptVisible(false);
        }
    }

    private NPCDialogue FindClosestNPC()
    {
        Collider2D[] colliders = Physics2D.OverlapCircleAll(
            transform.position,
            interactionRange,
            npcLayer
        );

        NPCDialogue nearest = null;
        float nearestDistance = Mathf.Infinity;

        foreach (Collider2D col in colliders)
        {
            NPCDialogue npc = col.GetComponentInParent<NPCDialogue>();

            if (npc == null)
                continue;

            float distance = Vector2.Distance(
                transform.position,
                npc.transform.position
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = npc;
            }
        }

        return nearest;
    }

    private void SetPromptVisible(bool visible)
    {
        if (interactionPrompt != null &&
            interactionPrompt.activeSelf != visible)
        {
            interactionPrompt.SetActive(visible);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            interactionRange
        );
    }
}
