using System;
using FlutterUnityIntegration;
using UnityEngine;

/// <summary>
/// Puente entre Unity (C#) y Flutter (Dart). Debe estar en un GameObject
/// llamado exactamente "FlutterBridge", junto con el componente UnityMessageManager.
///
/// Flutter -> Unity: Flutter llama a OnFlutterMessage(json) con postMessage().
/// Unity -> Flutter: Send(json) usa UnityMessageManager.SendMessageToFlutter().
/// Todos los mensajes son texto JSON con un campo "type".
/// </summary>
public class FlutterBridge : MonoBehaviour
{
    public VRHeadRig head;

    [Serializable]
    class Command
    {
        public string type;
        public bool stereo;
        public bool muted;
        public string view;   // "aerial" o "first"
    }

    void Start()
    {
        // Avisa a Flutter que Unity ya está listo.
        Send("{\"type\":\"engine_ready\",\"gyro\":" + (SystemInfo.supportsGyroscope ? "true" : "false") + "}");
    }

    /// <summary>Lo llama Flutter. Ejemplo: {"type":"recenter"}</summary>
    public void OnFlutterMessage(string json)
    {
        Command cmd;
        try
        {
            cmd = JsonUtility.FromJson<Command>(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Mensaje de Flutter inválido: " + json + " (" + e.Message + ")");
            return;
        }

        switch (cmd.type)
        {
            case "recenter":
                if (head != null) head.Recenter();
                break;
            case "set_stereo":
                if (head != null) head.SetStereo(cmd.stereo);
                break;
            case "set_view":
                if (head != null)
                    head.SetMode(cmd.view == "aerial" ? VRHeadRig.ViewMode.Aerial : VRHeadRig.ViewMode.FirstPerson);
                break;
            case "restart":
                if (GameSession.Instance != null) GameSession.Instance.Restart();
                break;
            case "set_muted":
                if (GameSession.Instance != null) GameSession.Instance.SetMuted(cmd.muted);
                break;
            case "pause":
                Time.timeScale = 0f;
                AudioListener.pause = true;
                break;
            case "resume":
                Time.timeScale = 1f;
                AudioListener.pause = false;
                break;
            case "request_score":
                if (GameSession.Instance != null) GameSession.Instance.SendScore();
                break;
            default:
                Debug.LogWarning("Tipo de mensaje desconocido: " + cmd.type);
                break;
        }
    }

    public static void Send(string json)
    {
        if (Application.isEditor)
        {
            Debug.Log("[Unity -> Flutter] " + json);
            return;
        }
        UnityMessageManager.Instance.SendMessageToFlutter(json);
    }
}
