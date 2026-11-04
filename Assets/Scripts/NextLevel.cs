
using UnityEngine;
using UnityEngine.SceneManagement;

public class NextLevel : MonoBehaviour
{
    [SerializeField] private string nextLevelName;

    public void loadNextLevel()
    {
        if (PlayerDataCollector.Instance != null)
        {
            PlayerDataCollector.Instance.CompleteLevel();
        }
        else
        {
            Debug.LogWarning("PlayerDataCollector bulunamadı!");
        }

        Time.timeScale = 1f;

        SceneManager.LoadScene(nextLevelName);
    }
}
