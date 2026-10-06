using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerDialogueInteraction : MonoBehaviour
{
    [SerializeField] private float interactionRange = 1.5f;
    [SerializeField] private LayerMask npcLayer;

    private void Update()
    {
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            TryStartDialogue();
        }
    }

    private void TryStartDialogue()
    {
        if (DialogueManager.Instance == null)
            return;

        if (DialogueManager.Instance.IsDialogueActive)
            return;

        Collider2D[] colliders = Physics2D.OverlapCircleAll(
            transform.position,
            interactionRange,
            npcLayer
        );

        NPCDialogue closestNPC = null;
        float closestDistance = Mathf.Infinity;

        foreach (Collider2D collider in colliders)
        {
            NPCDialogue npc = collider.GetComponent<NPCDialogue>();

            if (npc == null)
                continue;

            float distance = Vector2.Distance(
                transform.position,
                npc.transform.position
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestNPC = npc;
            }
        }

        if (closestNPC != null)
        {
            DialogueManager.Instance.StartDialogue(
                closestNPC.Dialogue
            );
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(
            transform.position,
            interactionRange
        );
    }
}