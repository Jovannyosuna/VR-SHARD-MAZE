#if UNITY_EDITOR
using FlutterUnityIntegration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Agrega el menú "JOVA" a Unity. Con un clic crea la escena VR y deja lista
/// la configuración de Android, para no tener que hacerlo a mano.
/// </summary>
public static class JovaSetup
{
    const string ScenePath = "Assets/Scenes/JovaVR.unity";

    [MenuItem("JOVA/1. Crear escena VR y configurar Android")]
    public static void CreateScene()
    {
        // 1) Escena nueva y vacía.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 2) Luz.
        var light = new GameObject("Luz");
        var l = light.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.1f;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.35f, 0.3f, 0.5f);

        // 3) Vance: un objeto vacío (el cuerpo) con la cabeza dentro.
        var vance = new GameObject("Vance");
        var head = new GameObject("Cabeza");
        head.transform.SetParent(vance.transform, false);
        var rig = head.AddComponent<VRHeadRig>();

        // 4) Laberinto.
        var maze = new GameObject("Laberinto");
        var builder = maze.AddComponent<MazeBuilder>();
        builder.player = vance.transform;

        // 5) Puente con Flutter (el nombre "FlutterBridge" es obligatorio).
        var bridge = new GameObject("FlutterBridge");
        bridge.AddComponent<UnityMessageManager>();
        bridge.AddComponent<FlutterBridge>().head = rig;

        // 6) Guardar la escena y dejarla como la única del build.
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        // 7) Configuración de Android (Player Settings).
        PlayerSettings.companyName = "JovaLand";
        PlayerSettings.productName = "JovaLandVR";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)24;

        AssetDatabase.SaveAssets();
        Debug.Log("JOVA: escena creada en " + ScenePath + " y Android configurado. Presiona Play para probar.");
        EditorUtility.DisplayDialog("JOVA-LAND VR",
            "Listo.\n\nEscena creada: " + ScenePath +
            "\nAndroid configurado (IL2CPP, ARM64, horizontal).\n\n" +
            "Presiona Play y mantén el botón DERECHO del mouse para mirar alrededor.",
            "OK");
    }
}
#endif
