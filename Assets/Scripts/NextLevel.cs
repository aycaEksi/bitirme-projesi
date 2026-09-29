using UnityEngine;

public class NextLevel : MonoBehaviour
{
    [SerializeField] private string nextLevelName;
    public void loadNextLevel()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(nextLevelName);
        Time.timeScale = 1f;
    }
}
