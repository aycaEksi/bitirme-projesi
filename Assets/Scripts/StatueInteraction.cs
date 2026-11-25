
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class StatueInteraction : MonoBehaviour
{
    [Header("Statue")]
    [SerializeField] private SpriteRenderer statueRenderer;
    [SerializeField] private Sprite brokenSprite;
    

    [Header("Interaction Prompt")]
    [SerializeField] private TextMeshProUGUI interactionPrompt;

    [Header("AI Data - Future Use")]
    [SerializeField] private float moralDelta = -0.5f;

    private bool playerNearby;
    private bool isBroken;

    public static event Action<StatueDecisionData> OnStatueBroken;

    [Serializable]
    public class StatueDecisionData
    {
        
        public string decision;
        public float moralDelta;
        public string timestamp;
    }

    private void Awake()
    {
        if (statueRenderer == null)
            statueRenderer = GetComponentInParent<SpriteRenderer>();

        ShowPrompt(false);
    }

    private void Update()
    {
        if (!playerNearby || isBroken)
            return;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            BreakStatue();
        }
    }

    private void BreakStatue()
    {
        if (isBroken || (DialogueManager.Instance != null &&
            (DialogueManager.Instance.IsDialogueActive || DialogueManager.Instance.WaitForERelease)))
            return;

        isBroken = true;

        if (statueRenderer != null && brokenSprite != null)
            statueRenderer.sprite = brokenSprite;

        StatueDecisionData data = new StatueDecisionData
        {
            
            decision = "statue_broken",
            moralDelta = moralDelta,
            timestamp = DateTime.UtcNow.ToString("o")
        };

        Debug.Log(
            
            $"Decision: {data.decision} | " +
            $"Moral Delta: {data.moralDelta}"
        );

        OnStatueBroken?.Invoke(data);

        ShowPrompt(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerNearby = true;

        if (!isBroken)
            ShowPrompt(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerNearby = false;
        ShowPrompt(false);
    }

    private void ShowPrompt(bool visible)
    {
        if (interactionPrompt != null)
            interactionPrompt.gameObject.SetActive(visible);
    }
}
