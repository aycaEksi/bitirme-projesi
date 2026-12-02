
using System;
using System.IO;
using UnityEngine;

[Serializable]
public class DifficultyConfig
{
    public string difficulty;
    public float enemySpeedMultiplier;
    public float attackCooldownMultiplier;
    public float enemyDamageMultiplier;

    public static DifficultyConfig Load()
    {
        string path = Path.Combine(
            Application.streamingAssetsPath,
            "difficulty_config.json"
        );

        if (!File.Exists(path))
        {
            Debug.LogError("Difficulty config bulunamadı: " + path);
            return null;
        }

        string json = File.ReadAllText(path);

        DifficultyConfig config =
            JsonUtility.FromJson<DifficultyConfig>(json);

        if (config == null)
        {
            Debug.LogError("Difficulty config okunamadı!");
            return null;
        }

        return config;
    }
}
