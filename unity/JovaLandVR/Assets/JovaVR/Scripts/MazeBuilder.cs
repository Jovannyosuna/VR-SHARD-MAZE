using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Construye el nivel 1 de shard-maze en 3D a partir de su cuadrícula de texto:
/// muros de roca con borde neón, piso de baldosas, cristales decorativos,
/// rimoras y mydras animadas, los 4 guardianes y a Vance.
/// También sabe qué casillas se pueden caminar (lo usan Vance y los guardianes).
///
///   '#' = muro   '.' = rimora   'o' = mydra   'H' = casa de los guardianes   ' ' = vacío
/// Cada casilla mide 1 x 1 unidad. Columna = eje X, fila = eje -Z.
/// </summary>
public class MazeBuilder : MonoBehaviour
{
    // Nivel 1 "El Laberinto de Cristal", copiado de shard-maze (lib/game/levels/level_data.dart).
    public static readonly string[] Level1 =
    {
        "###########################",
        "#o...........#...........o#",
        "#.###.##.###.#.###.##.###.#",
        "#.#.....o.........o.....#.#",
        "#.#.####.#.#####.#.####.#.#",
        "#........#.......#........#",
        "####.###.###HHH###.###.####",
        ".........#HHHHHHH#.........",
        "####.###.#HHHHHHH#.###.####",
        "#.....##.#########.##.....#",
        "#.###........#........###.#",
        "#...#.##.###.#.###.##.#...#",
        "#.#.#o.#...........#.o#.#.#",
        "#.#.##.#.#.#######.#.##.#.#",
        "#o.......................o#",
        "###########################",
    };

    // Casilla inicial de Vance en shard-maze: VancePlayer(Vector2(13, 12)).
    public const int StartCol = 13;
    public const int StartRow = 12;

    public static MazeBuilder Instance { get; private set; }

    [Header("Medidas")]
    public float wallHeight = 1.6f;
    public float eyeHeight = 0.75f;

    [Header("Materiales base (los crea el menú JOVA para que se incluyan en el APK)")]
    public Material wallMaterial;      // Legacy Diffuse con wall_face.jpg
    public Material wallTopMaterial;   // Unlit/Color neón
    public Material floorMaterial;     // Legacy Diffuse con floor_1.jpg
    public Material houseMaterial;     // Unlit/Color
    public Material spriteMaterial;    // Sprites/Default (se clona con cada imagen)
    public Material starMaterial;      // Unlit/Color
    public Material gridMaterial;      // Unlit/Texture

    [Header("Imágenes del juego original")]
    public Texture2D rimoraTex;
    public Texture2D mydraTex;
    public Texture2D[] wallCrystalTex;
    public GuardianArt[] guardians = new GuardianArt[4];
    public Texture2D vanceIdle, vanceWalkSide, vanceWalkDown, vanceWalkUp;

    [Header("Sonidos (los asigna GameSession)")]
    public AudioClip[] guardianLoops = new AudioClip[4];
    public AudioClip[] guardianVoices = new AudioClip[4];

    [Header("Colores (nivel 1 de shard-maze)")]
    public Color wallColor = new Color(0.85f, 0.85f, 1f);
    public Color wallTopColor = new Color32(0x8B, 0x5C, 0xFF, 0xFF);   // wallBorder
    public Color floorColor = new Color(0.75f, 0.7f, 0.95f);
    public Color houseColor = new Color32(0x3A, 0x1A, 0x6E, 0xFF);
    public Color skyColor = new Color32(0x07, 0x05, 0x1A, 0xFF);       // bgBottom
    public Color gridLineColor = new Color32(0x8B, 0x5C, 0xFF, 0xFF);

    [Header("Referencias")]
    public PlayerController player;
    public VRHeadRig head;

    // ---- Datos del nivel ----
    public string[] Rows { get; private set; }
    public int Width => Rows[0].Length;
    public int Height => Rows.Length;
    public Vector3 Center => new Vector3((Width - 1) / 2f, 0f, -(Height - 1) / 2f);

    /// Rimoras y mydras que siguen en el laberinto, por casilla.
    public readonly Dictionary<Vector2Int, Pickup> Pickups = new Dictionary<Vector2Int, Pickup>();
    public readonly List<Guardian> Guardians = new List<Guardian>();
    public int TotalPickups { get; private set; }
    public int TotalRimoras { get; private set; }

    readonly List<GameObject> pickupObjects = new List<GameObject>();

    void Awake() => Prepare();

    /// Deja listos los datos del nivel (también lo usa la vista previa del editor).
    public void Prepare()
    {
        Instance = this;
        Rows = Level1;
    }

    void Start()
    {
        Build();
    }

    // ------------------------------------------------------------------ grid

    public char CellAt(int col, int row)
    {
        if (row < 0 || row >= Height) return '#';
        col = ((col % Width) + Width) % Width; // túnel: se sale por un lado y entra por el otro
        return Rows[row][col];
    }

    public bool IsWall(int col, int row) => CellAt(col, row) == '#';
    public bool IsHouse(int col, int row) => CellAt(col, row) == 'H';

    /// Para Vance: ni muros ni la casa de los guardianes.
    public bool IsWalkableForPlayer(int col, int row) => !IsWall(col, row) && !IsHouse(col, row);

    public static Vector3 CellToWorld(int col, int row) => new Vector3(col, 0f, -row);

    public static Vector2Int WorldToCell(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(-p.z));

    /// Mantiene una posición dentro del túnel horizontal (fila 7).
    public Vector3 WrapTunnel(Vector3 p)
    {
        if (p.x < -0.5f) p.x += Width;
        else if (p.x > Width - 0.5f) p.x -= Width;
        return p;
    }

    // ------------------------------------------------------------------ build

    public void Build()
    {
        Material wallMat = wallMaterial;
        Material floorMat = new Material(floorMaterial);
        floorMat.mainTextureScale = new Vector2(Width / 2f, Height / 2f); // una baldosa cada 2 casillas

        // Suelo del laberinto.
        GameObject floor = Primitive(PrimitiveType.Cube, "Suelo", floorMat);
        floor.transform.localScale = new Vector3(Width, 0.1f, Height);
        floor.transform.localPosition = Center + Vector3.down * 0.05f;

        var random = new System.Random(3);
        for (int row = 0; row < Height; row++)
        {
            for (int col = 0; col < Width; col++)
            {
                char cell = Rows[row][col];
                Vector3 pos = CellToWorld(col, row);

                if (cell == '#')
                {
                    GameObject wall = Primitive(PrimitiveType.Cube, $"Muro_{row}_{col}", wallMat);
                    wall.transform.localPosition = pos + Vector3.up * (wallHeight / 2f);
                    wall.transform.localScale = new Vector3(1f, wallHeight, 1f);

                    // Borde neón encima del muro (como el borde morado del juego 2D).
                    GameObject top = Primitive(PrimitiveType.Cube, $"MuroTapa_{row}_{col}", wallTopMaterial);
                    top.transform.localPosition = pos + Vector3.up * (wallHeight + 0.02f);
                    top.transform.localScale = new Vector3(1.02f, 0.04f, 1.02f);

                    // Cristales sobre algunos muros.
                    if (wallCrystalTex != null && wallCrystalTex.Length > 0 && random.NextDouble() < 0.18)
                    {
                        Texture2D tex = wallCrystalTex[random.Next(wallCrystalTex.Length)];
                        var crystal = SpriteBillboard.Create("Cristal", transform, spriteMaterial, tex, 1, 0.9f);
                        crystal.transform.localPosition = pos + Vector3.up * (wallHeight + 0.4f);
                    }
                }
                else if (cell == 'H')
                {
                    GameObject house = Primitive(PrimitiveType.Cube, $"Casa_{row}_{col}", houseMaterial);
                    house.transform.localPosition = pos + Vector3.up * 0.01f;
                    house.transform.localScale = new Vector3(1f, 0.02f, 1f);
                }
            }
        }

        SpawnPickups();
        BuildBackdrop();
        SpawnGuardians();

        if (player != null) player.ResetToStart();
        if (head != null) head.SetMazeCenter(transform.TransformPoint(Center), Mathf.Max(Width, Height));

        foreach (Camera cam in FindObjectsOfType<Camera>())
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = skyColor;
        }
    }

    /// Pone (o vuelve a poner) todas las rimoras y mydras.
    public void SpawnPickups()
    {
        foreach (var go in pickupObjects) if (go != null) DestroySafe(go);
        pickupObjects.Clear();
        Pickups.Clear();

        for (int row = 0; row < Height; row++)
        {
            for (int col = 0; col < Width; col++)
            {
                char cell = Rows[row][col];
                if (row == StartRow && col == StartCol) continue; // Vance empieza aquí
                if (cell != '.' && cell != 'o') continue;

                bool isMydra = cell == 'o';
                var sprite = SpriteBillboard.Create(isMydra ? "Mydra" : "Rimora", transform, spriteMaterial,
                    isMydra ? mydraTex : rimoraTex, 1, isMydra ? 0.55f : 0.24f);
                sprite.transform.localPosition = CellToWorld(col, row) + Vector3.up * (isMydra ? 0.6f : 0.5f);
                sprite.bobHeight = isMydra ? 0.08f : 0.05f;
                sprite.bobSpeed = isMydra ? 2.5f : 3f + (col + row) % 3 * 0.4f;
                sprite.pulse = isMydra ? 0.12f : 0f;

                var pickup = sprite.gameObject.AddComponent<Pickup>();
                pickup.isMydra = isMydra;
                Pickups[new Vector2Int(col, row)] = pickup;
                pickupObjects.Add(sprite.gameObject);
            }
        }
        TotalPickups = Pickups.Count;
        TotalRimoras = 0;
        foreach (var p in Pickups.Values) if (!p.isMydra) TotalRimoras++;
    }

    void SpawnGuardians()
    {
        // Mismo orden y casillas de salida que en shard-maze (casa centrada en 13,7).
        Vector2Int[] homes = { new Vector2Int(13, 7), new Vector2Int(12, 7), new Vector2Int(14, 7), new Vector2Int(13, 8) };
        float[] releaseDelays = { 0f, 2f, 6f, 10f }; // releaseDelays del nivel 1

        for (int i = 0; i < guardians.Length; i++)
        {
            if (guardians[i] == null || guardians[i].side == null) continue;
            var go = new GameObject("Guardian_" + guardians[i].name);
            go.transform.SetParent(transform, false);
            var g = go.AddComponent<Guardian>();
            g.Init(this, (Guardian.Personality)i, guardians[i], homes[i], releaseDelays[i],
                   guardianLoops.Length > i ? guardianLoops[i] : null,
                   guardianVoices.Length > i ? guardianVoices[i] : null);
            Guardians.Add(g);
        }
    }

    /// Fondo que da profundidad: piso de cuadrícula neón hasta el horizonte y estrellas.
    void BuildBackdrop()
    {
        if (gridMaterial != null)
        {
            GameObject grid = Primitive(PrimitiveType.Plane, "PisoCuadricula", null); // 10 x 10 unidades
            grid.transform.localPosition = Center + Vector3.down * 0.6f;
            grid.transform.localScale = new Vector3(16f, 1f, 16f);
            Material gridMat = new Material(gridMaterial);
            gridMat.mainTexture = MakeGridTexture(gridLineColor, skyColor);
            gridMat.mainTextureScale = new Vector2(80f, 80f);
            grid.GetComponent<Renderer>().sharedMaterial = gridMat;
        }

        if (starMaterial != null)
        {
            GameObject stars = new GameObject("Estrellas");
            stars.transform.SetParent(transform, false);
            stars.transform.localPosition = Center;
            stars.AddComponent<MeshFilter>().sharedMesh = MakeStarMesh(500, 70f, 0.22f);
            stars.AddComponent<MeshRenderer>().sharedMaterial = starMaterial;
        }
    }

    // ------------------------------------------------------------------ helpers

    GameObject Primitive(PrimitiveType type, string name, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(transform, false);
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        DestroySafe(go.GetComponent<Collider>()); // las colisiones se calculan con la cuadrícula
        return go;
    }

    static Texture2D MakeGridTexture(Color line, Color background)
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, (x < 2 || y < 2) ? line : background);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Trilinear;
        tex.anisoLevel = 4;
        tex.Apply(true);
        return tex;
    }

    static Mesh MakeStarMesh(int count, float radius, float size)
    {
        var vertices = new Vector3[count * 4];
        var triangles = new int[count * 6];
        var random = new System.Random(7);
        for (int i = 0; i < count; i++)
        {
            Vector3 dir;
            do
            {
                dir = new Vector3((float)random.NextDouble() * 2f - 1f, (float)random.NextDouble(),
                                  (float)random.NextDouble() * 2f - 1f);
            } while (dir.sqrMagnitude < 0.01f || dir.sqrMagnitude > 1f);
            dir.Normalize();
            dir.y = Mathf.Max(dir.y, 0.05f);
            Vector3 p = dir.normalized * radius;
            Vector3 right = Vector3.Cross(dir, Vector3.up).normalized;
            if (right.sqrMagnitude < 0.01f) right = Vector3.right;
            Vector3 up = Vector3.Cross(right, dir).normalized;
            float s = size * (0.5f + (float)random.NextDouble());
            int v = i * 4;
            vertices[v] = p + (-right - up) * s;
            vertices[v + 1] = p + (right - up) * s;
            vertices[v + 2] = p + (right + up) * s;
            vertices[v + 3] = p + (-right + up) * s;
            int t = i * 6;
            triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
            triangles[t + 3] = v; triangles[t + 4] = v + 3; triangles[t + 5] = v + 2;
        }
        var mesh = new Mesh { name = "Estrellas", vertices = vertices, triangles = triangles };
        mesh.RecalculateBounds();
        return mesh;
    }

    // Destroy solo funciona en juego; en el editor (vista previa) se usa DestroyImmediate.
    public static void DestroySafe(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }
}
