using UnityEngine;

public class RestartGame : MonoBehaviour
{
    public void loadCurrentScene()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("FirstScene");
        Time.timeScale = 1f;
    }
}
