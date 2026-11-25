
using UnityEngine;
using TMPro;
using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    public bool IsDialogueActive { get; private set; }

    // E tuşu bırakılana kadar yeni etkileşimi engeller.
    public bool WaitForERelease { get; private set; }

    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Transform choicesContainer;
    [SerializeField] private GameObject choiceButtonPrefab;

    private DialogueData currentDialogue;
    private int currentNodeIndex;
    private bool waitingForClose;

    [Header("Player References")]
    [SerializeField] private Player playerMovement;
    [SerializeField] private UnityEngine.InputSystem.PlayerInput playerInput;

    private readonly System.Collections.Generic.Dictionary<Behaviour, bool> pausedBehaviours =
        new System.Collections.Generic.Dictionary<Behaviour, bool>();
    private readonly System.Collections.Generic.Dictionary<Rigidbody2D, (RigidbodyConstraints2D constraints, Vector2 velocity, float angularVelocity)> pausedBodies =
        new System.Collections.Generic.Dictionary<Rigidbody2D, (RigidbodyConstraints2D, Vector2, float)>();
    private readonly System.Collections.Generic.Dictionary<Animator, float> pausedAnimators =
        new System.Collections.Generic.Dictionary<Animator, float>();
    private readonly System.Collections.Generic.Dictionary<UnityEngine.AI.NavMeshAgent, bool> pausedAgents =
        new System.Collections.Generic.Dictionary<UnityEngine.AI.NavMeshAgent, bool>();
    private readonly System.Collections.Generic.List<UnityEngine.InputSystem.InputAction> pausedActions =
        new System.Collections.Generic.List<UnityEngine.InputSystem.InputAction>();
    private float gameplayPauseStarted;

    private void Awake()
    {
        Instance = this;

        // Resolve only a unique Player in this scene; never choose an arbitrary PlayerInput.
        if (playerMovement == null)
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                foreach (Player candidate in root.GetComponentsInChildren<Player>(true))
                {
                    if (playerMovement != null)
                    {
                        Debug.LogError("DialogueManager requires an explicit Player reference when multiple players exist.", this);
                        playerMovement = null;
                        return;
                    }
                    playerMovement = candidate;
                }
            }
        }

        if (playerMovement != null)
            playerInput = playerMovement.GetComponent<UnityEngine.InputSystem.PlayerInput>();

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
    }

    private Keyboard DialogueKeyboard
    {
        get
        {
            if (playerInput != null)
            {
                foreach (UnityEngine.InputSystem.InputDevice device in playerInput.devices)
                    if (device is Keyboard keyboard)
                        return keyboard;
            }
            return Keyboard.current;
        }
    }

    private void FreezeGameplay()
    {
        gameplayPauseStarted = Time.time;

        // Disable only enabled gameplay actions on the player's input, not PauseMenu or UI.
        UnityEngine.InputSystem.InputActionMap map = playerInput.actions.FindActionMap("Player", false);
        if (map != null)
        {
            foreach (UnityEngine.InputSystem.InputAction action in map.actions)
                if (action.enabled)
                    pausedActions.Add(action);
            foreach (UnityEngine.InputSystem.InputAction action in pausedActions)
                action.Disable();
        }

        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!(behaviour is Player || behaviour is Enemy || behaviour is FlyingEnemy ||
                    behaviour is EnemyController || behaviour is MovingPlatform || behaviour is Arrow ||
                    behaviour is StatueInteraction))
                    continue;

                pausedBehaviours.Add(behaviour, behaviour.enabled);
                behaviour.enabled = false;

                // Enemy animation events must not advance an attack while gameplay is frozen.
                if (behaviour is EnemyController)
                {
                    Animator animator = behaviour.GetComponent<Animator>();
                    if (animator != null && !pausedAnimators.ContainsKey(animator))
                    {
                        pausedAnimators.Add(animator, animator.speed);
                        animator.speed = 0f;
                    }
                }
            }

            foreach (Rigidbody2D body in root.GetComponentsInChildren<Rigidbody2D>(true))
            {
                if (body.bodyType == RigidbodyType2D.Static || !body.simulated)
                    continue;
                pausedBodies.Add(body, (body.constraints, body.linearVelocity, body.angularVelocity));
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.constraints = RigidbodyConstraints2D.FreezeAll;
            }

            foreach (UnityEngine.AI.NavMeshAgent agent in root.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true))
            {
                if (!agent.isActiveAndEnabled || !agent.isOnNavMesh)
                    continue;
                pausedAgents.Add(agent, agent.isStopped);
                agent.isStopped = true;
            }
        }
    }

    private void RestoreGameplay()
    {
        float pausedDuration = Time.time - gameplayPauseStarted;
        foreach (var entry in pausedBodies)
        {
            if (entry.Key == null)
                continue;
            entry.Key.constraints = entry.Value.constraints;
            entry.Key.linearVelocity = entry.Value.velocity;
            entry.Key.angularVelocity = entry.Value.angularVelocity;
        }
        pausedBodies.Clear();

        foreach (var entry in pausedAgents)
            if (entry.Key != null && entry.Key.isActiveAndEnabled && entry.Key.isOnNavMesh)
                entry.Key.isStopped = entry.Value;
        pausedAgents.Clear();

        foreach (var entry in pausedAnimators)
            if (entry.Key != null)
                entry.Key.speed = entry.Value;
        pausedAnimators.Clear();

        foreach (var entry in pausedBehaviours)
        {
            if (entry.Key == null)
                continue;
            if (entry.Key is EnemyController enemy)
                enemy.RestoreDialogueCooldown(pausedDuration);
            entry.Key.enabled = entry.Value;
        }
        pausedBehaviours.Clear();

        foreach (UnityEngine.InputSystem.InputAction action in pausedActions)
            if (playerInput != null && playerInput.isActiveAndEnabled && playerInput.inputIsActive)
                action.Enable();
        pausedActions.Clear();
    }

    private void Update()
    {
        Keyboard keyboard = DialogueKeyboard;
        if (keyboard == null)
            return;

        // E bırakılana kadar başka etkileşime izin verme.
        if (WaitForERelease)
        {
            if (!keyboard.eKey.isPressed)
                WaitForERelease = false;

            return;
        }

        if (!IsDialogueActive)
            return;

        if (waitingForClose &&
            keyboard.eKey.wasPressedThisFrame)
        {
            // Kapatma tuşunun yeniden kullanılmasını engelle.
            WaitForERelease = true;
            EndDialogue();
        }
    }

    public void StartDialogue(DialogueData dialogue)
    {
        if (dialogue == null || IsDialogueActive || WaitForERelease)
            return;

        if (playerMovement == null || playerInput == null || playerInput.actions == null || dialoguePanel == null)
        {
            Debug.LogError("DialogueManager is missing its Player, PlayerInput, actions, or dialogue panel reference.", this);
            return;
        }

        currentDialogue = dialogue;
        currentNodeIndex = 0;

        IsDialogueActive = true;
        waitingForClose = false;

        FreezeGameplay();
        dialoguePanel.SetActive(true);

        ShowCurrentNode();
    }

    public void EndDialogue()
    {
        if (!IsDialogueActive)
            return;

        WaitForERelease = true;
        IsDialogueActive = false;
        waitingForClose = false;

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        RestoreGameplay();
        ClearChoices();

        currentDialogue = null;
    }

    private void ShowCurrentNode()
    {
        if (currentDialogue == null ||
            currentDialogue.nodes == null ||
            currentNodeIndex < 0 ||
            currentNodeIndex >= currentDialogue.nodes.Length)
        {
            EndDialogue();
            return;
        }

        DialogueNode node = currentDialogue.nodes[currentNodeIndex];

        ClearChoices();

        LocalizedString speaker = new LocalizedString(
            "npcTest", node.speakerKey
        );

        speaker.GetLocalizedStringAsync().Completed += handle =>
        {
            if (speakerText != null)
                speakerText.text = handle.Result;
        };

        LocalizedString text = new LocalizedString(
            "npcTest", node.textKey
        );

        text.GetLocalizedStringAsync().Completed += handle =>
        {
            if (dialogueText != null)
                dialogueText.text = handle.Result;
        };

        waitingForClose = node.choices == null ||
                          node.choices.Length == 0;

        if (!waitingForClose)
        {
            foreach (DialogueChoice choice in node.choices)
                CreateChoiceButton(choice);
        }
    }

    private void CreateChoiceButton(DialogueChoice choice)
    {
        GameObject buttonObject = Instantiate(
            choiceButtonPrefab, choicesContainer
        );

        Button button = buttonObject.GetComponent<Button>();
        TMP_Text buttonText =
            buttonObject.GetComponentInChildren<TMP_Text>();

        LocalizedString choiceText = new LocalizedString(
            "npcTest", choice.textKey
        );

        choiceText.GetLocalizedStringAsync().Completed += handle =>
        {
            if (buttonText != null)
                buttonText.text = handle.Result;
        };

        button.onClick.AddListener(() =>
        {
            if (!IsDialogueActive)
                return;

            currentNodeIndex = choice.nextNode;
            ShowCurrentNode();
        });
    }

    private void ClearChoices()
    {
        if (choicesContainer == null)
            return;

        foreach (Transform child in choicesContainer)
            Destroy(child.gameObject);
    }

    private void OnDisable()
    {
        if (IsDialogueActive)
            EndDialogue();
    }

    private void OnDestroy()
    {
        if (IsDialogueActive)
            EndDialogue();
        if (Instance == this)
            Instance = null;
    }
}
