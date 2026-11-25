using UnityEngine;

public class Flag : MonoBehaviour
{
    [Header("Level Settings")]
    public LevelName selectedLevel;

    [Header("UI")]
    public GameObject winUI;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
            return;

        if (collision.CompareTag("Player"))
        {
            Debug.Log("Completed Level: " + selectedLevel);

            Time.timeScale = 0f;
            winUI.SetActive(true);
        }
    }
}