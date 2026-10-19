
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

    private Player playerMovement;
    private PlayerInput playerInput;

    private void Awake()
    {
        Instance = this;

        playerMovement = FindFirstObjectByType<Player>();
        playerInput = FindFirstObjectByType<PlayerInput>();

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        // E bırakılana kadar başka etkileşime izin verme.
        if (WaitForERelease)
        {
            if (!Keyboard.current.eKey.isPressed)
                WaitForERelease = false;

            return;
        }

        if (!IsDialogueActive)
            return;

        if (waitingForClose &&
            Keyboard.current.eKey.wasPressedThisFrame)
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

        currentDialogue = dialogue;
        currentNodeIndex = 0;

        IsDialogueActive = true;
        waitingForClose = false;

        if (playerMovement != null)
            playerMovement.enabled = false;

        if (playerInput != null)
            playerInput.enabled = false;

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

        dialoguePanel.SetActive(false);

        if (playerMovement != null)
            playerMovement.enabled = true;

        if (playerInput != null)
            playerInput.enabled = true;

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

        foreach (DialogueChoice choice in node.choices)
            CreateChoiceButton(choice);

        waitingForClose = node.choices == null ||
                          node.choices.Length == 0;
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

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
