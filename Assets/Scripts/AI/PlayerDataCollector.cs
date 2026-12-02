
using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerDataCollector : MonoBehaviour
{
    [System.Serializable]
public class PlayerPredictionData
{
    public float elapsed_seconds;
    public int deaths;
    public int damage_events;
    public float total_damage_taken;
    public int enemy_kills;
    public int shots_fired;
    public int shots_hit;
    public float total_damage_dealt;
}
    public static PlayerDataCollector Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Rigidbody2D playerRb;

    [Header("Data Collection")]
    [SerializeField] private float sampleInterval = 1f;

    private string sessionId;
    private string filePath;

    private float sessionStartTime;
    private float levelStartTime;
    private string currentLevelName;
    private float nextSampleTime;

    // Bölüm bazlı veriler
    private int deaths;
    private int damageEvents;
    private float totalDamageTaken;
    private int enemyKills;
    //private int jumps;
    private int shotsFired;
    private int shotsHit;
    private float totalDamageDealt;

    // Oturum bazlı veriler
    private int sessionDeaths;
    private int sessionDamageEvents;
    private float sessionDamageTaken;
    private int sessionEnemyKills;
    //private int sessionJumps;
    private int sessionShotsFired;
    private int sessionShotsHit;
    private float sessionDamageDealt;

    private StreamWriter writer;
    private bool levelCompleted;
    private bool sessionFinalized;

    // Oyuncunun bildirdiği zorluk (bölüm başına bir kez).
    public const string DifficultyEasy = "easy";
    public const string DifficultyBalanced = "balanced";
    public const string DifficultyHard = "hard";
    public const string DifficultySkipped = "skipped";

    private string reportedDifficulty = "";
    private bool difficultyFeedbackShown;

    public bool HasDifficultyFeedback => !string.IsNullOrEmpty(reportedDifficulty);
    public string ReportedDifficulty => reportedDifficulty;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        sessionId = Guid.NewGuid().ToString();

        sessionStartTime = Time.time;
        levelStartTime = Time.time;
        nextSampleTime = Time.time + sampleInterval;

        currentLevelName = SceneManager.GetActiveScene().name;

        filePath = Path.Combine(
            Application.persistentDataPath,
            "player_data_v4.csv"
        );

        bool fileExists = File.Exists(filePath);

        writer = new StreamWriter(filePath, true);
        writer.AutoFlush = true;

        if (!fileExists || new FileInfo(filePath).Length == 0)
        {
            writer.WriteLine(
                "record_type,session_id,timestamp_utc,scene_name," +
                "elapsed_seconds,session_elapsed_seconds," +
                "player_x,player_y,velocity_x,velocity_y," +
                "deaths,damage_events,total_damage_taken," +
                "enemy_kills,shots_fired,shots_hit," +
                "total_damage_dealt,player_reported_difficulty"
            );
        }

        FindPlayer();

        Debug.Log("Yeni veri dosyası: " + filePath);
        Debug.Log("Oturum ID: " + sessionId);
    }

    private void Update()
    {
        if (Time.time < nextSampleTime)
            return;

        nextSampleTime = Time.time + sampleInterval;

        CollectSample();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != currentLevelName)
        {
            // Önceki bölümün verilerini kaydet.
            if (!levelCompleted)
            {
                SaveLevelSummary(currentLevelName);
            }

            currentLevelName = scene.name;
            levelStartTime = Time.time;

            ResetLevelStats();
            levelCompleted = false;
        }

        nextSampleTime = Time.time + sampleInterval;

        FindPlayer();

        Debug.Log("Yeni sahne: " + scene.name);
    }

    private void FindPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            playerRb = player.GetComponent<Rigidbody2D>();
        }
        else
        {
            playerRb = null;
            Debug.LogWarning("Player bulunamadı!");
        }
    }

    private void CollectSample()
    {
        if (writer == null || playerRb == null)
            return;

        Vector2 position = playerRb.position;
        Vector2 velocity = playerRb.linearVelocity;

        WriteRecord(
            "sample",
            currentLevelName,
            Time.time - levelStartTime,
            position.x,
            position.y,
            velocity.x,
            velocity.y,
            true
        );
    }

    private void WriteRecord(
        string recordType,
        string sceneName,
        float elapsed,
        float playerX,
        float playerY,
        float velocityX,
        float velocityY,
        bool hasPlayerData,
        string playerReportedDifficulty = "")
    {
        if (writer == null)
            return;

        string line = string.Join(",", new string[]
        {
            recordType,
            sessionId,
            DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            sceneName,
            F(elapsed),
            F(Time.time - sessionStartTime),

            hasPlayerData ? F(playerX) : "",
            hasPlayerData ? F(playerY) : "",
            hasPlayerData ? F(velocityX) : "",
            hasPlayerData ? F(velocityY) : "",

            deaths.ToString(),
            damageEvents.ToString(),
            F(totalDamageTaken),
            enemyKills.ToString(),
            //jumps.ToString(),
            shotsFired.ToString(),
            shotsHit.ToString(),
            F(totalDamageDealt),
            playerReportedDifficulty
        });

        writer.WriteLine(line);
    }

    private string F(float value)
    {
        return value.ToString("F3", CultureInfo.InvariantCulture);
    }

    // Oyuncu hasar aldığında
    public void RegisterDamage(float amount)
    {
        damageEvents++;
        totalDamageTaken += amount;

        sessionDamageEvents++;
        sessionDamageTaken += amount;
    }

    // Oyuncu öldüğünde
    public void RegisterDeath()
    {
        deaths++;
        sessionDeaths++;
    }

    // Düşman öldürüldüğünde
    public void RegisterEnemyKill()
    {
        enemyKills++;
        sessionEnemyKills++;
    }

    // Oyuncu zıpladığında
    /* public void RegisterJump()
    {
        jumps++;
        sessionJumps++;
    } */

    // Ok atıldığında
    public void RegisterShotFired()
    {
        shotsFired++;
        sessionShotsFired++;
    }

    // Ok düşmana isabet ettiğinde
    public void RegisterShotHit()
    {
        shotsHit++;
        sessionShotsHit++;
    }

    // Düşmana hasar verildiğinde
    public void RegisterEnemyDamage(float amount)
    {
        totalDamageDealt += amount;
        sessionDamageDealt += amount;
    }
    private void SaveCurrentPlayerJson()
{
    PlayerPredictionData data = new PlayerPredictionData
    {
        elapsed_seconds = Time.time - levelStartTime,
        deaths = deaths,
        damage_events = damageEvents,
        total_damage_taken = totalDamageTaken,
        enemy_kills = enemyKills,
        shots_fired = shotsFired,
        shots_hit = shotsHit,
        total_damage_dealt = totalDamageDealt
    };

    string projectPath = Directory.GetParent(Application.dataPath).FullName;

    string jsonPath = Path.Combine(
        projectPath,
        "AI_Research",
        "dataset",
        "current_player.json"
    );

    Directory.CreateDirectory(Path.GetDirectoryName(jsonPath));

    string json = JsonUtility.ToJson(data, true);
    File.WriteAllText(jsonPath, json);

    Debug.Log("KNN için oyuncu verileri kaydedildi: " + jsonPath);
}

    private void SaveLevelSummary(string sceneName)
    {
        if (writer == null || levelCompleted)
            return;

        levelCompleted = true;

        // Soru gösterilip cevaplanmadıysa "skipped", hiç gösterilmediyse boş.
        string difficulty = reportedDifficulty;
        if (string.IsNullOrEmpty(difficulty) && difficultyFeedbackShown)
            difficulty = DifficultySkipped;

        WriteRecord(
            "level_summary",
            sceneName,
            Time.time - levelStartTime,
            0, 0, 0, 0,
            false,
            difficulty
        );

        writer.Flush();

        Debug.Log(sceneName + " bölüm özeti kaydedildi.");
    }

    public void CompleteLevel()
{
    if (levelCompleted)
        return;

    SaveLevelSummary(currentLevelName);

    SaveCurrentPlayerJson();

    PythonRunner runner = FindFirstObjectByType<PythonRunner>();

    if (runner != null)
    {
        runner.RunPrediction();
    }
    else
    {
        Debug.LogError("PythonRunner sahnede bulunamadı!");
    }
}
    // Win UI'daki zorluk sorusu gösterildiğinde çağrılır.
    public void MarkDifficultyFeedbackShown()
    {
        if (!levelCompleted)
            difficultyFeedbackShown = true;
    }

    // Bölüm başına yalnızca bir kez kaydedilir. Kaydedilirse true döner.
    public bool SubmitDifficultyFeedback(string difficulty)
    {
        if (levelCompleted || HasDifficultyFeedback)
            return false;

        if (difficulty != DifficultyEasy &&
            difficulty != DifficultyBalanced &&
            difficulty != DifficultyHard &&
            difficulty != DifficultySkipped)
        {
            Debug.LogWarning("Geçersiz zorluk değeri: " + difficulty);
            return false;
        }

        reportedDifficulty = difficulty;
        difficultyFeedbackShown = true;
        return true;
    }

    private void ResetLevelStats()
    {
        reportedDifficulty = "";
        difficultyFeedbackShown = false;
        deaths = 0;
        damageEvents = 0;
        totalDamageTaken = 0;
        enemyKills = 0;
        //jumps = 0;
        shotsFired = 0;
        shotsHit = 0;
        totalDamageDealt = 0;
    }

    private void SaveSessionSummary()
    {
        if (sessionFinalized || writer == null)
            return;

        sessionFinalized = true;

        // Oturum özeti için oturum sayaçlarını geçici olarak yaz.
        int oldDeaths = deaths;
        int oldDamageEvents = damageEvents;
        float oldDamageTaken = totalDamageTaken;
        int oldKills = enemyKills;
        //int oldJumps = jumps;
        int oldShotsFired = shotsFired;
        int oldShotsHit = shotsHit;
        float oldDamageDealt = totalDamageDealt;

        deaths = sessionDeaths;
        damageEvents = sessionDamageEvents;
        totalDamageTaken = sessionDamageTaken;
        enemyKills = sessionEnemyKills;
        //jumps = sessionJumps;
        shotsFired = sessionShotsFired;
        shotsHit = sessionShotsHit;
        totalDamageDealt = sessionDamageDealt;

        WriteRecord(
            "session_summary",
            currentLevelName,
            Time.time - sessionStartTime,
            0, 0, 0, 0,
            false
        );

        deaths = oldDeaths;
        damageEvents = oldDamageEvents;
        totalDamageTaken = oldDamageTaken;
        enemyKills = oldKills;
        //jumps = oldJumps;
        shotsFired = oldShotsFired;
        shotsHit = oldShotsHit;
        totalDamageDealt = oldDamageDealt;

        writer.Flush();
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        SceneManager.sceneLoaded -= OnSceneLoaded;

        CloseWriter();
        Instance = null;
    }

    private void OnApplicationQuit()
    {
        SaveSessionSummary();
        CloseWriter();
    }

    private void CloseWriter()
    {
        if (writer == null)
            return;

        writer.Flush();
        writer.Close();
        writer = null;
    }
}
