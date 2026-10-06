using UnityEngine;

[System.Serializable]
public class DialogueChoice
{
    public string textKey;
    public int nextNode;
}

[System.Serializable]
public class DialogueNode
{
    public string speakerKey;
    public string textKey;

    public DialogueChoice[] choices;
}

[CreateAssetMenu(fileName = "New Dialogue", menuName = "Dialogue/Dialogue Data")]
public class DialogueData : ScriptableObject
{
    public DialogueNode[] nodes;
}