using UnityEngine;
using UnityEngine.Localization.Settings;

public class LocalizationInitializer : MonoBehaviour
{
    private async void Awake()
    {
        DontDestroyOnLoad(gameObject);

        await LocalizationSettings.InitializationOperation.Task;
    }
}