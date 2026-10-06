using UnityEngine;
using TMPro;
using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine.InputSystem;


public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance;
    public bool IsDialogueActive { get; private set; }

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
    }
    private void Update()
    {
        if (!IsDialogueActive)
            return;

        if (waitingForClose && Keyboard.current.eKey.wasPressedThisFrame)
        {
            EndDialogue();
        }
    }
    public void StartDialogue(DialogueData dialogue)
    {
        currentDialogue = dialogue;
        currentNodeIndex = 0;

        IsDialogueActive = true;
        waitingForClose = false;

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }
        if (playerInput != null)
        {
            playerInput.enabled = false;
        }

        dialoguePanel.SetActive(true);

        ShowCurrentNode();
    }
    public void EndDialogue()
    {
        IsDialogueActive = false;

        dialoguePanel.SetActive(false);

        if (playerMovement != null)
        {
            playerMovement.enabled = true;
        }
        if (playerInput != null)
        {
            playerInput.enabled = true;
        }

        ClearChoices();

        currentDialogue = null;
    }

    private void ShowCurrentNode()
    {
        DialogueNode node = currentDialogue.nodes[currentNodeIndex];

        // Önce eski cevap butonlarını temizle
        ClearChoices();

        // Konuşmacı adını localization'dan al
        LocalizedString speaker = new LocalizedString(
            "npcTest",
            node.speakerKey
        );

        speaker.GetLocalizedStringAsync().Completed += handle =>
        {
            speakerText.text = handle.Result;
        };

        // Diyalog metnini localization'dan al
        LocalizedString text = new LocalizedString(
            "npcTest",
            node.textKey
        );

        text.GetLocalizedStringAsync().Completed += handle =>
        {
            dialogueText.text = handle.Result;
        };

        // Cevapları oluştur
        foreach (DialogueChoice choice in node.choices)
        {
            CreateChoiceButton(choice);
        }

        // Cevap yoksa konuşma bitmiş demektir
        if (node.choices.Length == 0)
        {
            waitingForClose = true;
        }
        else
        {
            waitingForClose = false;
        }
    }

    private void CreateChoiceButton(DialogueChoice choice)
    {
        GameObject buttonObject = Instantiate(
            choiceButtonPrefab,
            choicesContainer
        );

        Button button = buttonObject.GetComponent<Button>();

        TMP_Text buttonText = buttonObject.GetComponentInChildren<TMP_Text>();

        LocalizedString choiceText = new LocalizedString(
            "npcTest",
            choice.textKey
        );

        choiceText.GetLocalizedStringAsync().Completed += handle =>
        {
            buttonText.text = handle.Result;
        };

        button.onClick.AddListener(() =>
        {
            currentNodeIndex = choice.nextNode;
            ShowCurrentNode();
        });
    }

    private void ClearChoices()
    {
        foreach (Transform child in choicesContainer)
        {
            Destroy(child.gameObject);
        }
    }
}