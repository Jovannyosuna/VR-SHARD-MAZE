using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>Arte animado de un guardián (hojas de cuadros del juego original).</summary>
[Serializable]
public class GuardianArt
{
    public string name;
    public Texture2D side;        // de perfil, mirando a la IZQUIERDA
    public Texture2D down;        // de frente
    public Texture2D up;          // de espaldas
    public int sideFrames = 12;
    public int frames = 12;
    public float height = 0.85f;
}

/// <summary>
/// Guardián de shard-maze en 3D. Se mueve por la cuadrícula como en el juego
/// original, con las mismas personalidades (ghost_personality.dart):
///   Shardox   persigue directo a Vance.
///   Vespakron apunta 4 casillas delante de Vance (emboscada).
///   Kyros     flanquea duplicando el vector desde Shardox.
///   Pyros     persigue de lejos y huye a su esquina de cerca.
/// Alterna dispersión / persecución, huye asustado tras una mydra y, si Vance lo
/// atrapa, regresa a la casa.
/// </summary>
public class Guardian : MonoBehaviour
{
    public enum Personality { Shardox, Vespakron, Kyros, Pyros }
    public enum State { Waiting, Leaving, Active, Frightened, Eaten }

    public Personality personality;
    public State state;
    public string DisplayName => art != null ? art.name : personality.ToString();
    public Vector2Int Cell => cell;

    const float NormalSpeed = 2.3f, FrightenedSpeed = 1.4f, EatenSpeed = 6f;
    static readonly Vector2Int[] Dirs = { new Vector2Int(0, -1), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(1, 0) };
    static readonly Vector2Int DoorOutside = new Vector2Int(13, 5);
    static readonly Vector2Int HouseCenter = new Vector2Int(13, 7);

    MazeBuilder maze;
    GuardianArt art;
    SpriteBillboard sprite;
    AudioSource loopSource, voiceSource;
    AudioClip voiceClip;
    Vector2Int home, cell, next, dir;
    float releaseDelay, releaseAt, nextVoiceAt;
    Vector3 position;

    public void Init(MazeBuilder owner, Personality who, GuardianArt guardianArt, Vector2Int homeCell,
                     float delay, AudioClip loop, AudioClip voice)
    {
        maze = owner;
        personality = who;
        art = guardianArt;
        home = homeCell;
        releaseDelay = delay;
        voiceClip = voice;

        sprite = SpriteBillboard.Create("Sprite", transform, maze.spriteMaterial, art.down, art.frames, art.height);

        if (Application.isPlaying)
        {
            loopSource = Make3DSource(loop, true, 0.9f);
            voiceSource = Make3DSource(null, false, 1f);
            nextVoiceAt = Time.time + Random.Range(5f, 12f);
        }
        ResetToHouse();
    }

    AudioSource Make3DSource(AudioClip clip, bool loop, float volume)
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = loop;
        src.volume = volume;
        src.spatialBlend = 1f;                    // sonido 3D: se oye de dónde viene
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 1f;
        src.maxDistance = 9f;
        src.dopplerLevel = 0f;
        if (clip != null && loop) src.Play();
        return src;
    }

    public void ResetToHouse()
    {
        cell = home;
        next = home;
        dir = Vector2Int.zero;
        position = MazeBuilder.CellToWorld(home.x, home.y);
        state = State.Waiting;
        releaseAt = Time.time + releaseDelay;
        Place();
    }

    public void Frighten()
    {
        if (state == State.Active || state == State.Frightened)
        {
            state = State.Frightened;
            dir = -dir; // da media vuelta, como en el original
        }
    }

    public void EndFright()
    {
        if (state == State.Frightened) state = State.Active;
    }

    public void GetEaten()
    {
        state = State.Eaten;
    }

    void Update()
    {
        if (maze == null || !Application.isPlaying) return;

        if (state == State.Waiting)
        {
            if (Time.time >= releaseAt) state = State.Leaving;
            Place();
            return;
        }

        float speed = state == State.Eaten ? EatenSpeed : state == State.Frightened ? FrightenedSpeed : NormalSpeed;
        float stepLeft = speed * Time.deltaTime;
        int guard = 0;
        while (stepLeft > 0f && guard++ < 4)
        {
            Vector3 target = MazeBuilder.CellToWorld(next.x, next.y);
            float dist = Vector3.Distance(position, target);
            if (dist > stepLeft)
            {
                position = Vector3.MoveTowards(position, target, stepLeft);
                stepLeft = 0f;
            }
            else
            {
                position = target;
                stepLeft -= dist;
                ArriveAt(next);
            }
        }

        Place();
        UpdateLook();
        MaybeSpeak();
    }

    void ArriveAt(Vector2Int c)
    {
        // Túnel: la casilla -1 o 27 es la del otro lado.
        if (c.x < 0 || c.x >= maze.Width)
        {
            c.x = ((c.x % maze.Width) + maze.Width) % maze.Width;
            position = MazeBuilder.CellToWorld(c.x, c.y);
        }
        cell = c;

        if (state == State.Leaving && cell == DoorOutside) state = State.Active;
        if (state == State.Eaten && cell == HouseCenter) state = State.Leaving;

        dir = ChooseDirection();
        next = cell + dir;
    }

    Vector2Int ChooseDirection()
    {
        Vector2Int target = Target();
        Vector2Int best = -dir;
        float bestScore = float.MaxValue;
        int options = 0;

        foreach (var d in Dirs)
        {
            if (d == -dir && dir != Vector2Int.zero) continue; // no da media vuelta
            Vector2Int n = cell + d;
            if (!CanEnter(n)) continue;
            options++;

            float score = state == State.Frightened
                ? Random.value                                   // asustado: al azar
                : (target - n).sqrMagnitude;
            if (score < bestScore)
            {
                bestScore = score;
                best = d;
            }
        }

        if (options == 0 && !CanEnter(cell + best)) return Vector2Int.zero;
        return best;
    }

    bool CanEnter(Vector2Int n)
    {
        if (maze.IsWall(n.x, n.y)) return false;
        bool house = maze.IsHouse(n.x, n.y);
        if (!house) return true;
        // Solo entra a la casa al salir de ella o al volver después de ser atrapado.
        return state == State.Leaving || state == State.Eaten;
    }

    Vector2Int Target()
    {
        if (state == State.Leaving) return DoorOutside;
        if (state == State.Eaten) return HouseCenter;

        var session = GameSession.Instance;
        var player = session != null ? session.Player : null;
        Vector2Int p = player != null ? player.Cell : new Vector2Int(13, 12);
        Vector2Int facing = player != null ? player.Facing : Vector2Int.zero;
        bool chase = session == null || session.IsChaseMode;

        if (!chase) return Corner();

        switch (personality)
        {
            case Personality.Shardox:
                return p;
            case Personality.Vespakron:
                return p + facing * 4;
            case Personality.Kyros:
                Vector2Int ahead = p + facing * 2;
                Vector2Int shardox = session != null ? session.ShardoxCell : p;
                return ahead + (ahead - shardox);
            default: // Pyros
                return (p - cell).sqrMagnitude > 64 ? p : Corner();
        }
    }

    Vector2Int Corner()
    {
        switch (personality)
        {
            case Personality.Shardox: return new Vector2Int(25, 1);
            case Personality.Vespakron: return new Vector2Int(1, 1);
            case Personality.Kyros: return new Vector2Int(25, 14);
            default: return new Vector2Int(1, 14);
        }
    }

    void Place()
    {
        float hover = 0.42f + Mathf.Sin(Time.time * 3f + (int)personality) * 0.06f;
        if (state == State.Frightened) hover += Mathf.Sin(Time.time * 25f) * 0.02f; // nervioso
        transform.localPosition = position + Vector3.up * hover;
    }

    /// Elige la hoja según hacia dónde vuela respecto a la cámara, y su color.
    void UpdateLook()
    {
        Color tint = Color.white;
        if (state == State.Frightened)
        {
            // Tinte de pánico violeta oscuro; parpadea los últimos 2 segundos.
            bool blink = GameSession.Instance != null && GameSession.Instance.FrightRemaining < 2f
                         && Mathf.Repeat(Time.time * 4f, 1f) > 0.5f;
            tint = blink ? new Color(1f, 1f, 1f, 0.9f) : new Color(0.45f, 0.35f, 0.95f, 1f);
        }
        else if (state == State.Eaten)
        {
            tint = new Color(0.7f, 0.9f, 1f, 0.35f); // casi transparente mientras vuelve a casa
        }
        sprite.SetTint(tint);

        if (VRHeadRig.Main == null || dir == Vector2Int.zero)
        {
            sprite.SetSheet(art.down, art.frames, 15f, false);
            return;
        }

        Transform cam = VRHeadRig.Main.transform;
        Vector3 move = new Vector3(dir.x, 0f, -dir.y);
        Vector3 toCam = cam.position - transform.position; toCam.y = 0f; toCam.Normalize();
        float facing = Vector3.Dot(move, toCam);
        if (facing > 0.5f) sprite.SetSheet(art.down, art.frames, 15f, false);
        else if (facing < -0.5f) sprite.SetSheet(art.up, art.frames, 15f, false);
        else sprite.SetSheet(art.side, art.sideFrames, 15f, Vector3.Dot(move, cam.right) > 0f);
    }

    void MaybeSpeak()
    {
        if (voiceSource == null || voiceClip == null || Time.time < nextVoiceAt) return;
        nextVoiceAt = Time.time + Random.Range(9f, 18f);
        if (state == State.Active || state == State.Frightened) voiceSource.PlayOneShot(voiceClip, 0.8f);
    }

    public Vector3 FloorPosition => position;
}
