using UnityEngine;

public class NPCDialogue : MonoBehaviour
{
    [SerializeField] private DialogueData dialogue;

    public DialogueData Dialogue => dialogue;
}