using UnityEngine;

/// <summary>
/// Construye el laberinto del nivel 1 a partir de una cuadrícula de texto
/// y coloca la cabeza de Vance en la casilla 'P'.
///   '#' = muro    '.' = rimora (cristal)    ' ' = vacío    'P' = inicio de Vance
/// Cada casilla mide 1 x 1 unidad de Unity. Columna = eje X, fila = eje -Z.
/// </summary>
public class MazeBuilder : MonoBehaviour
{
    // 16 filas x 27 columnas (mismo tamaño que los niveles de JOVA-LAND).
    public static readonly string[] Level1 =
    {
        "###########################",
        "#............#............#",
        "#.####.#####.#.#####.####.#",
        "#.####.#####.#.#####.####.#",
        "#P........................#",
        "#.####.##.#######.##.####.#",
        "#......##....#....##......#",
        "######.#####.#.#####.######",
        "#...........   ...........#",
        "######.##.#######.##.######",
        "#............#............#",
        "#.####.#####.#.#####.####.#",
        "#...##...............##...#",
        "###.##.##.#######.##.##.###",
        "#......##....#....##......#",
        "###########################",
    };

    [Header("Medidas")]
    public float wallHeight = 1.6f;
    public float eyeHeight = 0.8f;

    [Header("Colores (estilo synthwave de JOVA-LAND)")]
    public Color wallColor = new Color(0.35f, 0.17f, 0.82f);   // morado
    public Color floorColor = new Color(0.05f, 0.04f, 0.12f);  // casi negro
    public Color rimoraColor = new Color(0.0f, 0.9f, 1.0f);    // cian
    public Color crystalColor = new Color(0.78f, 1.0f, 0.0f);  // lima
    public Color skyColor = new Color(0.03f, 0.02f, 0.10f);    // #07051A

    [Header("Referencias")]
    public Transform player;   // objeto "Vance": se mueve a la casilla 'P'

    void Start()
    {
        Build(Level1);
    }

    public void Build(string[] rows)
    {
        int height = rows.Length;
        int width = rows[0].Length;

        // Un material por color, compartido por todos los objetos (más rápido).
        Material wallMat = MakeMaterial(wallColor);
        Material floorMat = MakeMaterial(floorColor);
        Material rimoraMat = MakeMaterial(rimoraColor);
        Material crystalMat = MakeMaterial(crystalColor);

        // Suelo: un cubo plano que cubre todo el laberinto.
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Suelo";
        floor.transform.SetParent(transform, false);
        floor.transform.localScale = new Vector3(width, 0.1f, height);
        floor.transform.localPosition = new Vector3((width - 1) / 2f, -0.05f, -(height - 1) / 2f);
        SetMaterial(floor, floorMat);

        for (int row = 0; row < height; row++)
        {
            if (rows[row].Length != width)
            {
                Debug.LogError($"La fila {row} mide {rows[row].Length} en lugar de {width}.");
                continue;
            }

            for (int col = 0; col < width; col++)
            {
                char cell = rows[row][col];
                Vector3 pos = new Vector3(col, 0f, -row);

                if (cell == '#')
                {
                    GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    wall.name = $"Muro_{row}_{col}";
                    wall.transform.SetParent(transform, false);
                    wall.transform.localPosition = pos + Vector3.up * (wallHeight / 2f);
                    wall.transform.localScale = new Vector3(1f, wallHeight, 1f);
                    SetMaterial(wall, wallMat);
                }
                else if (cell == '.')
                {
                    GameObject rimora = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    rimora.name = $"Rimora_{row}_{col}";
                    rimora.transform.SetParent(transform, false);
                    rimora.transform.localPosition = pos + Vector3.up * 0.6f;
                    rimora.transform.localScale = Vector3.one * 0.18f;
                    SetMaterial(rimora, rimoraMat);
                }
                else if (cell == 'P' && player != null)
                {
                    player.position = transform.TransformPoint(pos + Vector3.up * eyeHeight);
                    // Vance mira hacia el pasillo largo (hacia la derecha = +X).
                    player.rotation = Quaternion.Euler(0f, 90f, 0f);

                    // Prueba "Hello VR": un cristal que gira, 3 casillas al frente.
                    GameObject crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    crystal.name = "CristalHelloVR";
                    crystal.transform.SetParent(transform, false);
                    crystal.transform.localPosition = pos + new Vector3(3f, eyeHeight, 0f);
                    crystal.transform.localScale = Vector3.one * 0.35f;
                    SetMaterial(crystal, crystalMat);
                    crystal.AddComponent<Spinner>();
                }
            }
        }

        // Cielo de color sólido en todas las cámaras.
        foreach (Camera cam in FindObjectsOfType<Camera>())
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = skyColor;
        }
    }

    static Material MakeMaterial(Color color)
    {
        // Se copia el material por defecto de Unity para que el shader
        // siempre esté incluido en el APK.
        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Material mat = new Material(temp.GetComponent<Renderer>().sharedMaterial);
        Destroy(temp);
        mat.color = color;
        return mat;
    }

    static void SetMaterial(GameObject go, Material mat)
    {
        go.GetComponent<Renderer>().sharedMaterial = mat;
        // Por ahora no hay física: se quita el collider para ahorrar recursos.
        Destroy(go.GetComponent<Collider>());
    }
}

/// <summary>Hace girar el objeto lentamente (el cubo de la prueba "Hello VR").</summary>
public class Spinner : MonoBehaviour
{
    public Vector3 degreesPerSecond = new Vector3(20f, 45f, 0f);

    void Update()
    {
        transform.Rotate(degreesPerSecond * Time.deltaTime);
    }
}
