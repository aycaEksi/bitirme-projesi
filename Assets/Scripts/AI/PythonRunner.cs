
using System.Diagnostics;
using UnityEngine;

public class PythonRunner : MonoBehaviour
{
    private const string PythonPath =
        @"C:\Users\PC\vitaluna\AI_Research\.venv\Scripts\python.exe";

    private const string ScriptPath =
        @"C:\Users\PC\vitaluna\AI_Research\dataset\07_predict_difficulty.py";

    [ContextMenu("Run KNN Prediction")]
    private void Awake()
{
    DontDestroyOnLoad(gameObject);
}
    public void RunPrediction()
    {
        ProcessStartInfo startInfo = new ProcessStartInfo
        {
            FileName = PythonPath,
            Arguments = "\"" + ScriptPath + "\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        try
        {
            using (Process process = Process.Start(startInfo))
            {
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();

                process.WaitForExit();

                if (process.ExitCode == 0)
                {
                    UnityEngine.Debug.Log(
                        "KNN tahmini başarıyla çalıştı:\n" + output
                    );
                }
                else
                {
                    UnityEngine.Debug.LogError(
                        "Python hatası:\n" + error
                    );
                }
            }
        }
        catch (System.Exception e)
        {
            UnityEngine.Debug.LogError(
                "Python çalıştırılamadı: " + e.Message
            );
        }
    }
}
