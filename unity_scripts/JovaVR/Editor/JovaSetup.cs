#if UNITY_EDITOR
using FlutterUnityIntegration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Agrega el menú "JOVA" a Unity. Con un clic arma la escena del nivel 1 con las
/// imágenes y sonidos del juego original (Assets/JovaVR/Art y Assets/JovaVR/Audio)
/// y deja lista la configuración de Android.
/// </summary>
public static class JovaSetup
{
    const string ScenePath = "Assets/Scenes/JovaVR.unity";
    const string Art = "Assets/JovaVR/Art/";
    const string Audio = "Assets/JovaVR/Audio/";

    [MenuItem("JOVA/1. Crear escena VR y configurar Android")]
    public static void CreateScene()
    {
        ConfigureImports();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Luz y ambiente.
        var light = new GameObject("Luz").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.0f;
        light.color = new Color(0.85f, 0.85f, 1f);
        light.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.5f, 0.45f, 0.7f);

        // Vance, la cámara y el control táctil.
        var player = new GameObject("Vance").AddComponent<PlayerController>();
        var rig = new GameObject("Cabeza").AddComponent<VRHeadRig>();
        rig.player = player;
        var game = new GameObject("Juego");
        game.AddComponent<TouchControls>();
        var session = game.AddComponent<GameSession>();

        // Laberinto con sus materiales e imágenes.
        var maze = new GameObject("Laberinto").AddComponent<MazeBuilder>();
        maze.player = player;
        maze.head = rig;
        maze.wallMaterial = MakeMaterial("Muro", "Legacy Shaders/Diffuse", maze.wallColor, Tex("wall_face.jpg"), new Vector2(1f, 1.6f));
        maze.wallTopMaterial = MakeMaterial("MuroTapa", "Unlit/Color", maze.wallTopColor);
        maze.floorMaterial = MakeMaterial("Suelo", "Legacy Shaders/Diffuse", maze.floorColor, Tex("floor_1.jpg"));
        maze.houseMaterial = MakeMaterial("Casa", "Unlit/Color", maze.houseColor);
        maze.spriteMaterial = MakeMaterial("Sprite", "Sprites/Default", Color.white);
        maze.starMaterial = MakeMaterial("Estrellas", "Unlit/Color", Color.white);
        maze.gridMaterial = MakeMaterial("Cuadricula", "Unlit/Texture", Color.white);

        maze.rimoraTex = Tex("rimora.png");
        maze.mydraTex = Tex("mydra.png");
        maze.wallCrystalTex = new[] { Tex("wall_crystal_a.png"), Tex("wall_crystal_b.png") };
        maze.vanceIdle = Tex("vance_idle.png");
        maze.vanceWalkSide = Tex("vance_walk_side.png");
        maze.vanceWalkDown = Tex("vance_walk_down.png");
        maze.vanceWalkUp = Tex("vance_walk_up.png");
        maze.guardians = new[]
        {
            MakeGuardian("Shardox", "shardox", 12, 0.95f),
            MakeGuardian("Vespakron", "vespakron", 12, 0.6f),
            MakeGuardian("Kyros", "kyros", 12, 0.85f),
            MakeGuardian("Pyros", "pyros", 8, 0.85f),
        };
        maze.guardianLoops = new[] { Clip("prox_shardox"), Clip("prox_vespakron"), null, null };
        maze.guardianVoices = new[] { Clip("voice_shardox"), Clip("voice_vespakron"), Clip("voice_kyros"), Clip("voice_pyros") };

        // Sonidos del juego.
        session.maze = maze;
        session.player = player;
        session.music = Clip("music_level1");
        session.levelStart = Clip("sfx_level_start");
        session.rimoraSfx = Clip("sfx_rimora");
        session.mydraSfx = Clip("sfx_mydra");
        session.deathSfx = Clip("sfx_death");
        session.ghostEatenSfx = Clip("sfx_ghost_eaten");
        session.winSfx = Clip("sfx_win");

        // Puente con Flutter (el nombre "FlutterBridge" es obligatorio).
        var bridge = new GameObject("FlutterBridge");
        bridge.AddComponent<UnityMessageManager>();
        bridge.AddComponent<FlutterBridge>().head = rig;

        // Guardar la escena y dejarla como la única del build.
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        // Configuración de Android (Player Settings).
        PlayerSettings.companyName = "JovaLand";
        PlayerSettings.productName = "JovaLandVR";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)24;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("JOVA: escena creada en " + ScenePath + " y Android configurado.");
        EditorUtility.DisplayDialog("JOVA-LAND VR",
            "Listo. Escena del nivel 1 creada.\n\nPresiona Play: W A S D para caminar, arrastra con el mouse para mirar.",
            "OK");
    }

    static GuardianArt MakeGuardian(string name, string file, int sideFrames, float height) => new GuardianArt
    {
        name = name,
        side = Tex(file + "_fly_side.png"),
        down = Tex(file + "_fly_down.png"),
        up = Tex(file + "_fly_up.png"),
        sideFrames = sideFrames,
        frames = 12,
        height = height,
    };

    static Texture2D Tex(string file)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + file);
        if (t == null) Debug.LogError("JOVA: falta la imagen " + Art + file);
        return t;
    }

    static AudioClip Clip(string file)
    {
        var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + file + ".ogg");
        if (c == null) Debug.LogError("JOVA: falta el sonido " + Audio + file + ".ogg");
        return c;
    }

    /// Ajustes de importación: máximo 1024 px, sin reescalar (para no deformar las
    /// hojas de animación) y transparencia en los PNG.
    static void ConfigureImports()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/JovaVR/Art" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            bool tiled = path.EndsWith(".jpg");
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 1024;
            ti.mipmapEnabled = true;
            ti.alphaIsTransparency = !tiled;
            ti.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.SaveAndReimport();
        }

        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/JovaVR/Audio" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ai = AssetImporter.GetAtPath(path) as AudioImporter;
            if (ai == null) continue;
            var settings = ai.defaultSampleSettings;
            bool isMusic = path.Contains("music_");
            settings.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            ai.defaultSampleSettings = settings;
            ai.forceToMono = path.Contains("prox_") || path.Contains("voice_"); // sonidos 3D en mono
            ai.SaveAndReimport();
        }
    }

    /// Crea (o actualiza) un material como archivo en Assets/JovaVR/Materials.
    /// Si los materiales solo se crearan por código, Unity no incluiría sus shaders
    /// en el APK y todo se vería rosa.
    static Material MakeMaterial(string name, string shaderName, Color color, Texture2D texture = null, Vector2? tiling = null)
    {
        const string folder = "Assets/JovaVR/Materials";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/JovaVR", "Materials");

        Shader shader = Shader.Find(shaderName);
        if (shader == null)
        {
            Debug.LogError("JOVA: no se encontró el shader " + shaderName);
            return null;
        }

        string path = folder + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        mat.color = color;
        if (texture != null) mat.mainTexture = texture;
        if (tiling.HasValue) mat.mainTextureScale = tiling.Value;
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
#endif
