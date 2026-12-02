
using UnityEngine;
using UnityEngine.SceneManagement;

public class DifficultyManager : MonoBehaviour
{
    public static DifficultyManager Instance { get; private set; }

    public DifficultyConfig CurrentConfig { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        ReloadConfig();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    public void ReloadConfig()
    {
        CurrentConfig = DifficultyConfig.Load();

        if (CurrentConfig != null)
        {
            Debug.Log("Güncel AI Difficulty: " + CurrentConfig.difficulty);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ReloadConfig();
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }
}
