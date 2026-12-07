using UnityEngine;

/// <summary>
/// Imagen plana que siempre mira hacia la cámara (billboard), con animación por
/// hoja de cuadros (sprite sheet) y efectos de flotar y latir.
/// Se usa para rimoras, mydras, cristales, guardianes y Vance.
/// La animación cambia las coordenadas UV de su propia malla, así funciona con
/// el shader Sprites/Default (que no admite tiling/offset).
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class SpriteBillboard : MonoBehaviour
{
    public float bobHeight = 0f;
    public float bobSpeed = 2f;
    public float pulse = 0f;          // 0.1 = crece y se encoge un 10 %
    public bool faceCamera = true;

    Mesh mesh;
    Material material;
    Texture2D sheet;
    int frames = 1;
    float fps = 12f;
    bool flipX;
    float height = 1f;
    float timeOffset;
    Vector3 basePosition;
    bool hasBase;
    readonly Vector2[] uv = new Vector2[4];

    /// <summary>Crea un billboard. La base del dibujo queda en la posición del objeto.</summary>
    public static SpriteBillboard Create(string name, Transform parent, Material baseMaterial,
                                         Texture2D texture, int frameCount, float worldHeight)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var b = go.AddComponent<SpriteBillboard>();

        b.mesh = new Mesh { name = name };
        b.mesh.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
            new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f),
        };
        b.mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        go.GetComponent<MeshFilter>().sharedMesh = b.mesh;

        b.material = new Material(baseMaterial);
        go.GetComponent<MeshRenderer>().sharedMaterial = b.material;
        b.timeOffset = Random.value * 10f;
        b.height = worldHeight;
        b.SetSheet(texture, frameCount, 12f, false);
        return b;
    }

    /// <summary>Cambia la hoja de animación (por ejemplo, de "de frente" a "de perfil").</summary>
    public void SetSheet(Texture2D texture, int frameCount, float framesPerSecond, bool mirror)
    {
        if (texture == null) return;
        bool changed = texture != sheet || frameCount != frames;
        sheet = texture;
        frames = Mathf.Max(1, frameCount);
        fps = framesPerSecond;
        flipX = mirror;
        if (changed)
        {
            material.mainTexture = texture;
            float aspect = (texture.width / (float)frames) / texture.height;
            transform.localScale = new Vector3(height * aspect, height, 1f);
        }
        ApplyFrame();
    }

    public void SetTint(Color color)
    {
        if (material != null) material.color = color;
    }

    void ApplyFrame()
    {
        int frame = frames > 1 ? Mathf.FloorToInt((Time.time + timeOffset) * fps) % frames : 0;
        float u0 = frame / (float)frames;
        float u1 = (frame + 1) / (float)frames;
        if (flipX) { float t = u0; u0 = u1; u1 = t; }
        uv[0] = new Vector2(u0, 0f);
        uv[1] = new Vector2(u1, 0f);
        uv[2] = new Vector2(u1, 1f);
        uv[3] = new Vector2(u0, 1f);
        mesh.uv = uv;
    }

    void LateUpdate()
    {
        if (!hasBase)
        {
            basePosition = transform.localPosition;
            hasBase = true;
        }

        if (frames > 1) ApplyFrame();

        float t = Time.time + timeOffset;
        if (bobHeight > 0f)
            transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(t * bobSpeed) * bobHeight);
        if (pulse > 0f)
        {
            float s = 1f + Mathf.Sin(t * 4f) * pulse;
            float aspect = sheet != null ? (sheet.width / (float)frames) / sheet.height : 1f;
            transform.localScale = new Vector3(height * aspect * s, height * s, 1f);
        }

        if (faceCamera && VRHeadRig.Main != null) Face(VRHeadRig.Main.transform.position);
    }

    /// Gira el dibujo hacia una posición, solo en el eje vertical (nunca se inclina).
    public void Face(Vector3 viewer)
    {
        Vector3 toSprite = transform.position - viewer;
        toSprite.y = 0f;
        if (toSprite.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(toSprite);
    }

    /// <summary>Mueve el punto alrededor del cual flota (para personajes que caminan).</summary>
    public void SetBasePosition(Vector3 localPosition)
    {
        basePosition = localPosition;
        hasBase = true;
        if (bobHeight <= 0f) transform.localPosition = localPosition;
    }
}
