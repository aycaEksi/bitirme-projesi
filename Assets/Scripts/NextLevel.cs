
using UnityEngine;
using UnityEngine.SceneManagement;

public class NextLevel : MonoBehaviour
{
    [Header("Level Reference")]
    [SerializeField] private Flag flag;

    public void LoadNextLevel()
    {
        if (flag == null)
        {
            Debug.LogError("Flag referansı atanmamış!");
            return;
        }

        if (PlayerDataCollector.Instance != null)
        {
            PlayerDataCollector.Instance.CompleteLevel();
        }
        else
        {
            Debug.LogWarning("PlayerDataCollector bulunamadı!");
        }

        Time.timeScale = 1f;

        SceneManager.LoadScene(flag.selectedLevel.ToString());
    }
}
