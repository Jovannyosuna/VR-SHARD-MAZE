using UnityEngine;

/// <summary>
/// Reglas del nivel 1: recoger rimoras y mydras, guardianes que persiguen y huyen,
/// música y efectos de sonido. No decide nada de la interfaz: solo informa a
/// Flutter lo que pasa (puntos, "te atrapó", nivel completado) y Flutter lo muestra.
/// </summary>
public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    [Header("Referencias")]
    public MazeBuilder maze;
    public PlayerController player;

    [Header("Sonidos del juego original")]
    public AudioClip music;
    public AudioClip levelStart;
    public AudioClip rimoraSfx;
    public AudioClip mydraSfx;
    public AudioClip deathSfx;
    public AudioClip ghostEatenSfx;
    public AudioClip winSfx;

    [Header("Reglas (nivel 1 de shard-maze)")]
    public float frightenedSeconds = 8f;
    // Dispersión / persecución alternadas, en segundos (schedule del nivel 1).
    public float[] schedule = { 7f, 20f, 7f, 20f, 5f, 20f, 5f };

    public PlayerController Player => player;
    public bool IsChaseMode { get; private set; }
    public float FrightRemaining => Mathf.Max(0f, frightUntil - Time.time);
    public Vector2Int ShardoxCell
    {
        get
        {
            foreach (var g in maze.Guardians)
                if (g.personality == Guardian.Personality.Shardox) return g.Cell;
            return Vector2Int.zero;
        }
    }

    AudioSource musicSource, sfxSource;
    float modeClock, frightUntil, eatenCombo = 1f, resumeAt;
    int rimoras, points, caughtCount;
    bool frightened, levelDone;

    void Awake()
    {
        Instance = this;
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.clip = music;
        musicSource.loop = true;
        musicSource.volume = 0.45f;
        sfxSource = gameObject.AddComponent<AudioSource>();
    }

    void Start()
    {
        if (levelStart != null) sfxSource.PlayOneShot(levelStart);
        if (music != null) musicSource.PlayDelayed(levelStart != null ? levelStart.length : 0f);
        SendScore();
    }

    void Update()
    {
        if (maze == null || player == null) return;

        if (levelDone)
        {
            if (Time.time >= resumeAt) Restart();
            return;
        }

        UpdateMode();

        if (frightened && Time.time >= frightUntil)
        {
            frightened = false;
            foreach (var g in maze.Guardians) g.EndFright();
        }

        CheckGuardianCollisions();
    }

    /// Dispersión / persecución según el reloj del nivel (se detiene mientras están asustados).
    void UpdateMode()
    {
        if (!frightened) modeClock += Time.deltaTime;
        float t = modeClock;
        bool chase = true;
        for (int i = 0; i < schedule.Length; i++)
        {
            if (t < schedule[i]) { chase = i % 2 == 1; break; }
            t -= schedule[i];
        }
        IsChaseMode = chase;
    }

    public void OnPlayerEnteredCell(Vector2Int cell)
    {
        if (levelDone || !maze.Pickups.TryGetValue(cell, out Pickup pickup)) return;

        maze.Pickups.Remove(cell);
        MazeBuilder.DestroySafe(pickup.gameObject);

        if (pickup.isMydra)
        {
            points += 50;
            sfxSource.PlayOneShot(mydraSfx);
            frightened = true;
            frightUntil = Time.time + frightenedSeconds;
            eatenCombo = 1f;
            foreach (var g in maze.Guardians) g.Frighten();
            FlutterBridge.Send("{\"type\":\"game_event\",\"event\":\"mydra\"}");
        }
        else
        {
            rimoras++;
            points += 10;
            sfxSource.PlayOneShot(rimoraSfx, 0.7f);
        }

        SendScore();

        if (maze.Pickups.Count == 0) CompleteLevel();
    }

    void CheckGuardianCollisions()
    {
        Vector3 p = player.transform.position;
        foreach (var g in maze.Guardians)
        {
            Vector3 d = g.FloorPosition - p;
            d.y = 0f;
            if (d.sqrMagnitude > 0.5f * 0.5f) continue;

            if (g.state == Guardian.State.Frightened)
            {
                g.GetEaten();
                points += Mathf.RoundToInt(200 * eatenCombo);
                eatenCombo *= 2f;
                sfxSource.PlayOneShot(ghostEatenSfx);
                FlutterBridge.Send("{\"type\":\"game_event\",\"event\":\"guardian_eaten\",\"by\":\"" + g.DisplayName + "\"}");
                SendScore();
            }
            else if (g.state == Guardian.State.Active)
            {
                Caught(g);
                return;
            }
        }
    }

    /// Un guardián atrapó a Vance: vuelve al inicio (se puede seguir recorriendo libremente).
    void Caught(Guardian by)
    {
        caughtCount++;
        sfxSource.PlayOneShot(deathSfx);
        FlutterBridge.Send("{\"type\":\"caught\",\"by\":\"" + by.DisplayName + "\",\"count\":" + caughtCount + "}");
        player.ResetToStart();
        ResetGuardians();
    }

    void CompleteLevel()
    {
        levelDone = true;
        resumeAt = Time.time + 5f;
        musicSource.Stop();
        sfxSource.PlayOneShot(winSfx);
        FlutterBridge.Send("{\"type\":\"level_complete\",\"points\":" + points + ",\"rimoras\":" + rimoras + "}");
    }

    /// Vuelve a empezar el nivel (lo usa el botón de Flutter y el final del nivel).
    public void Restart()
    {
        levelDone = false;
        rimoras = 0;
        points = 0;
        caughtCount = 0;
        maze.SpawnPickups();
        player.ResetToStart();
        ResetGuardians();
        if (music != null && !musicSource.isPlaying) musicSource.Play();
        SendScore();
    }

    void ResetGuardians()
    {
        frightened = false;
        modeClock = 0f;
        foreach (var g in maze.Guardians) g.ResetToHouse();
    }

    public void SendScore()
    {
        FlutterBridge.Send("{\"type\":\"score\",\"rimoras\":" + rimoras + ",\"total\":" + maze.TotalRimoras +
                           ",\"points\":" + points + ",\"left\":" + maze.Pickups.Count + "}");
    }

    public void SetMuted(bool muted)
    {
        AudioListener.volume = muted ? 0f : 1f;
    }
}
