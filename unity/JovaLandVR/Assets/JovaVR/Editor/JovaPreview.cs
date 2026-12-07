#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Saca imágenes de cómo se ve el nivel (vista aérea y vista de Vance) sin
/// compilar para el celular. Guarda PNGs en la carpeta "Capturas" del proyecto.
/// </summary>
public static class JovaPreview
{
    [MenuItem("JOVA/4. Captura de vista previa")]
    public static void Capture()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/JovaVR.unity", OpenSceneMode.Single);
        var maze = Object.FindObjectOfType<MazeBuilder>();
        if (maze == null)
        {
            Debug.LogError("JOVA: no hay MazeBuilder en la escena. Usa primero JOVA > 1.");
            return;
        }

        maze.Prepare();
        maze.Build();

        // En la vista previa se colocan los guardianes por el laberinto para verlos.
        Vector2Int[] spots = { new Vector2Int(9, 12), new Vector2Int(6, 5), new Vector2Int(20, 10), new Vector2Int(16, 14) };
        for (int i = 0; i < maze.Guardians.Count && i < spots.Length; i++)
            maze.Guardians[i].transform.localPosition = MazeBuilder.CellToWorld(spots[i].x, spots[i].y) + Vector3.up * 0.45f;

        var camGo = new GameObject("PreviewCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = maze.skyColor;
        cam.fieldOfView = 70f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;

        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Capturas"));
        Directory.CreateDirectory(dir);

        // Vista aérea.
        Quaternion rot = Quaternion.Euler(45f, 20f, 0f);
        cam.transform.position = maze.Center + rot * new Vector3(0f, 0f, -maze.Width * VRHeadRig.AerialDistanceFactor);
        cam.transform.rotation = rot;
        Render(cam, Path.Combine(dir, "aerea.png"));

        // Vista de Vance: desde su casilla inicial, mirando por el pasillo hacia la izquierda.
        var player = Object.FindObjectOfType<PlayerController>();
        if (player != null) player.SetAvatarVisible(false);
        cam.transform.position = MazeBuilder.CellToWorld(MazeBuilder.StartCol, MazeBuilder.StartRow) + Vector3.up * 0.75f;
        cam.transform.rotation = Quaternion.Euler(3f, 270f, 0f);
        Render(cam, Path.Combine(dir, "vance.png"));

        // Otra vista: en la esquina inferior izquierda, mirando hacia arriba del pasillo.
        cam.transform.position = MazeBuilder.CellToWorld(1, 14) + Vector3.up * 0.75f;
        cam.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        Render(cam, Path.Combine(dir, "pasillo.png"));

        Object.DestroyImmediate(camGo);
        EditorSceneManager.OpenScene("Assets/Scenes/JovaVR.unity", OpenSceneMode.Single);
        Debug.Log("JOVA: capturas guardadas en " + dir);
    }

    static void Render(Camera cam, string path)
    {
        foreach (var b in Object.FindObjectsOfType<SpriteBillboard>()) b.Face(cam.transform.position);

        const int width = 960, height = 540;
        var rt = new RenderTexture(width, height, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }
}
#endif
