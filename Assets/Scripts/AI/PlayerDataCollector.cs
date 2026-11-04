
using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerDataCollector : MonoBehaviour
{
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
    private int jumps;

    private StreamWriter writer;

    private bool levelCompleted;

    private void Awake()
    {
        // Tek Collector kontrolü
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

        // Yeni CSV dosyası
        filePath = Path.Combine(
            Application.persistentDataPath,
            "player_data_v2.csv"
        );

        bool fileExists = File.Exists(filePath);

        writer = new StreamWriter(filePath, true);
        writer.AutoFlush = true;

        // Başlık
        if (!fileExists || new FileInfo(filePath).Length == 0)
        {
            writer.WriteLine(
                "record_type,session_id,timestamp_utc,scene_name," +
                "elapsed_seconds,session_elapsed_seconds," +
                "player_x,player_y,velocity_x,velocity_y," +
                "deaths,damage_events,total_damage_taken," +
                "enemy_kills,jumps"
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

    // Yeni sahne yüklendiğinde
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
{
    FindPlayer();

    // Gerçekten farklı bir bölüme geçildiyse süreyi sıfırla.
    if (scene.name != currentLevelName)
    {
        currentLevelName = scene.name;
        levelStartTime = Time.time;
    }

    nextSampleTime = Time.time + sampleInterval;
    levelCompleted = false;

    Debug.Log("Yeni sahne yüklendi: " + scene.name);
}

    // Player referansını bul
    private void FindPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            playerRb = player.GetComponent<Rigidbody2D>();

            Debug.Log("Player referansı bulundu.");
        }
        else
        {
            playerRb = null;

            Debug.LogWarning("Bu sahnede Player bulunamadı.");
        }
    }

    // Her saniye örnek veri kaydet
    private void CollectSample()
    {
        if (writer == null || playerRb == null)
            return;

        Vector2 position = playerRb.position;
        Vector2 velocity = playerRb.linearVelocity;

        WriteRecord(
            "sample",
            position.x,
            position.y,
            velocity.x,
            velocity.y,
            true
        );
    }

    // CSV kaydı oluştur
    private void WriteRecord(
        string recordType,
        float playerX,
        float playerY,
        float velocityX,
        float velocityY,
        bool hasPlayerData)
    {
        if (writer == null)
            return;

        string sceneName = SceneManager.GetActiveScene().name;

        string line = string.Join(",", new string[]
        {
            recordType,
            sessionId,
            DateTime.UtcNow.ToString(
                "o",
                CultureInfo.InvariantCulture
            ),
            sceneName,
            F(Time.time - levelStartTime),
            F(Time.time - sessionStartTime),

            hasPlayerData ? F(playerX) : "",
            hasPlayerData ? F(playerY) : "",
            hasPlayerData ? F(velocityX) : "",
            hasPlayerData ? F(velocityY) : "",

            deaths.ToString(),
            damageEvents.ToString(),
            F(totalDamageTaken),
            enemyKills.ToString(),
            jumps.ToString()
        });

        writer.WriteLine(line);
    }

    private string F(float value)
    {
        return value.ToString(
            "F3",
            CultureInfo.InvariantCulture
        );
    }

    // Oyuncu hasar aldığında
    public void RegisterDamage(float amount)
    {
        damageEvents++;
        totalDamageTaken += amount;
    }

    // Oyuncu öldüğünde
    public void RegisterDeath()
    {
        deaths++;
    }

    // Düşman öldürüldüğünde
    public void RegisterEnemyKill()
    {
        enemyKills++;
    }

    // Oyuncu zıpladığında
    public void RegisterJump()
    {
        jumps++;
    }

    // Bölüm tamamlandığında
    public void CompleteLevel()
    {
        if (writer == null || levelCompleted)
            return;

        levelCompleted = true;

        // Bölüm sonu özeti
        WriteRecord(
            "level_summary",
            0,
            0,
            0,
            0,
            false
        );

        writer.Flush();

        Debug.Log(
            SceneManager.GetActiveScene().name +
            " bölüm verileri kaydedildi."
        );

        // Bölüm sayaçlarını sıfırla
        deaths = 0;
        damageEvents = 0;
        totalDamageTaken = 0;
        enemyKills = 0;
        jumps = 0;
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
