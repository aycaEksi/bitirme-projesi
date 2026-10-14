
using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerDataCollector : MonoBehaviour
{
    [Header("References")]
    public Rigidbody2D playerRb;

    [Header("Data Collection")]
    public float sampleInterval = 1f;

    private string sessionId;
    private string filePath;
    private float sessionStartTime;
    private float nextSampleTime;

    private int deaths;
    private int damageEvents;
    private int enemyKills;
    private int jumps;

    private StreamWriter writer;

    private void Start()
    {
        sessionId = Guid.NewGuid().ToString();
        sessionStartTime = Time.time;
        nextSampleTime = Time.time;

        filePath = Path.Combine(
            Application.persistentDataPath,
            "player_data.csv"
        );

        bool fileExists = File.Exists(filePath);

        writer = new StreamWriter(filePath, true);
        writer.AutoFlush = true;

        if (!fileExists || new FileInfo(filePath).Length == 0)
        {
            writer.WriteLine(
                "session_id,timestamp_utc,scene_name," +
                "elapsed_seconds,player_x,player_y," +
                "velocity_x,velocity_y,deaths," +
                "damage_events,enemy_kills,jumps"
            );
        }

        Debug.Log("Veri dosyası: " + filePath);
        Debug.Log("Oturum ID: " + sessionId);
    }

    private void Update()
    {
        if (Time.time < nextSampleTime)
            return;

        nextSampleTime = Time.time + sampleInterval;
        CollectSample();
    }

    private void CollectSample()
    {
        if (writer == null || playerRb == null)
            return;

        Vector2 position = playerRb.position;
        Vector2 velocity = playerRb.linearVelocity;

        string timestamp = DateTime.UtcNow.ToString(
            "o",
            CultureInfo.InvariantCulture
        );

        string sceneName = SceneManager.GetActiveScene().name;

        string line = string.Join(",", new string[]
        {
            sessionId,
            timestamp,
            sceneName,
            F(Time.time - sessionStartTime),
            F(position.x),
            F(position.y),
            F(velocity.x),
            F(velocity.y),
            deaths.ToString(),
            damageEvents.ToString(),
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

    // Bu metotları mevcut oyun mekaniklerinden çağır.
    public void RegisterDeath()
    {
        deaths++;
        CollectSample();
    }

    public void RegisterDamage()
    {
        damageEvents++;
    }

    public void RegisterEnemyKill()
    {
        enemyKills++;
    }

    public void RegisterJump()
    {
        jumps++;
    }

    private void OnDestroy()
    {
        CloseWriter();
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
