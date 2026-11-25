using UnityEngine;

// Win UI içindeki zorluk geri bildirimi. Seçim PlayerDataCollector üzerinden
// bölüm özetine (player_reported_difficulty) bölüm başına bir kez kaydedilir.
public class DifficultyFeedback : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private UnityEngine.UI.Button easyButton;
    [SerializeField] private UnityEngine.UI.Button balancedButton;
    [SerializeField] private UnityEngine.UI.Button hardButton;
    [SerializeField] private UnityEngine.UI.Button skipButton;

    [Header("Selection")]
    [Tooltip("Seçilen butonun rengi.")]
    [SerializeField] private Color selectedColor = new Color(1f, 0.85f, 0.3f, 1f);

    private void OnEnable()
    {
        PlayerDataCollector collector = PlayerDataCollector.Instance;
        if (collector == null)
        {
            SetInteractable(false);
            return;
        }

        collector.MarkDifficultyFeedbackShown();
        RefreshState(collector.ReportedDifficulty);
    }

    public void SelectEasy() => Submit(PlayerDataCollector.DifficultyEasy);
    public void SelectBalanced() => Submit(PlayerDataCollector.DifficultyBalanced);
    public void SelectHard() => Submit(PlayerDataCollector.DifficultyHard);
    public void Skip() => Submit(PlayerDataCollector.DifficultySkipped);

    private void Submit(string difficulty)
    {
        PlayerDataCollector collector = PlayerDataCollector.Instance;
        if (collector == null)
            return;

        collector.SubmitDifficultyFeedback(difficulty);
        RefreshState(collector.ReportedDifficulty);
    }

    private void RefreshState(string difficulty)
    {
        bool answered = !string.IsNullOrEmpty(difficulty);
        SetInteractable(!answered);

        if (!answered)
            return;

        UnityEngine.UI.Button selected = null;
        if (difficulty == PlayerDataCollector.DifficultyEasy) selected = easyButton;
        else if (difficulty == PlayerDataCollector.DifficultyBalanced) selected = balancedButton;
        else if (difficulty == PlayerDataCollector.DifficultyHard) selected = hardButton;

        if (selected != null && selected.targetGraphic != null)
            selected.targetGraphic.color = selectedColor;
    }

    private void SetInteractable(bool value)
    {
        if (easyButton != null) easyButton.interactable = value;
        if (balancedButton != null) balancedButton.interactable = value;
        if (hardButton != null) hardButton.interactable = value;
        if (skipButton != null) skipButton.interactable = value;
    }
}
