using UnityEngine;

/// <summary>
/// La "cabeza" de Vance. Gira con el giroscopio del teléfono y dibuja la escena
/// dos veces (ojo izquierdo y ojo derecho) en mitades de la pantalla, para verla
/// con un visor tipo Cardboard.
///
/// En el editor de Unity (sin giroscopio) se mira alrededor manteniendo
/// presionado el botón DERECHO del mouse y moviéndolo.
///
/// Doble toque en la pantalla del teléfono = recentrar (lo que miras pasa a ser "al frente").
/// </summary>
public class VRHeadRig : MonoBehaviour
{
    [Tooltip("true = dos imágenes (visor VR). false = una sola imagen.")]
    public bool stereo = true;

    [Tooltip("Distancia entre los ojos en metros (promedio humano: 0.064).")]
    public float eyeSeparation = 0.064f;

    [Tooltip("Campo de visión vertical de cada ojo, en grados.")]
    public float fieldOfView = 80f;

    [Tooltip("Velocidad del mouse en el editor.")]
    public float mouseSensitivity = 3f;

    Camera leftEye;
    Camera rightEye;
    bool useGyro;
    float yawOffset;      // corrección para recentrar
    float editorYaw;
    float editorPitch;

    void Awake()
    {
        // Las cámaras se crean en Awake para que existan antes de que
        // MazeBuilder (en su Start) les ponga el color del cielo.
        leftEye = CreateEye("OjoIzquierdo", -eyeSeparation / 2f);
        rightEye = CreateEye("OjoDerecho", eyeSeparation / 2f);
        ApplyStereo();
    }

    void Start()
    {
        // Pantalla siempre encendida y 60 FPS como objetivo.
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Application.targetFrameRate = 60;

        useGyro = SystemInfo.supportsGyroscope && !Application.isEditor;
        if (useGyro)
        {
            Input.gyro.enabled = true;
            // El giroscopio tarda unos instantes en dar lecturas reales.
            Invoke(nameof(Recenter), 0.5f);
        }
        else if (!Application.isEditor)
        {
            Debug.LogWarning("Este teléfono no tiene giroscopio: la cámara no se moverá.");
        }
    }

    Camera CreateEye(string eyeName, float offsetX)
    {
        GameObject go = new GameObject(eyeName);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(offsetX, 0f, 0f);
        Camera cam = go.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 40f;
        cam.fieldOfView = fieldOfView;
        return cam;
    }

    public void SetStereo(bool enabled)
    {
        stereo = enabled;
        ApplyStereo();
    }

    void ApplyStereo()
    {
        if (stereo)
        {
            leftEye.rect = new Rect(0f, 0f, 0.5f, 1f);
            rightEye.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            leftEye.transform.localPosition = new Vector3(-eyeSeparation / 2f, 0f, 0f);
            rightEye.enabled = true;
        }
        else
        {
            leftEye.rect = new Rect(0f, 0f, 1f, 1f);
            leftEye.transform.localPosition = Vector3.zero;
            rightEye.enabled = false;
        }
    }

    void Update()
    {
        if (useGyro)
        {
            transform.localRotation = Quaternion.Euler(0f, yawOffset, 0f) * GyroRotation();

            // Doble toque = recentrar.
            if (Input.touchCount == 1 && Input.GetTouch(0).tapCount == 2
                && Input.GetTouch(0).phase == TouchPhase.Ended)
            {
                Recenter();
            }
        }
        else if (Application.isEditor && Input.GetMouseButton(1))
        {
            editorYaw += Input.GetAxis("Mouse X") * mouseSensitivity;
            editorPitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
            editorPitch = Mathf.Clamp(editorPitch, -80f, 80f);
            transform.localRotation = Quaternion.Euler(editorPitch, editorYaw, 0f);
        }
    }

    /// <summary>
    /// Convierte la orientación del giroscopio (sistema de coordenadas del
    /// teléfono, mano derecha) al sistema de Unity (mano izquierda), y la ajusta
    /// según si el teléfono está acostado a la izquierda o a la derecha.
    /// Solo se usa la orientación de la cabeza: el horizonte nunca se inclina
    /// por sí solo (regla anti-mareo).
    /// </summary>
    Quaternion GyroRotation()
    {
        Quaternion q = Input.gyro.attitude;
        Quaternion unityQ = new Quaternion(q.x, q.y, -q.z, -q.w);

        float roll = 0f;
        if (Screen.orientation == ScreenOrientation.LandscapeLeft) roll = -90f;
        else if (Screen.orientation == ScreenOrientation.LandscapeRight) roll = 90f;

        return Quaternion.Euler(90f, 0f, 0f) * unityQ * Quaternion.Euler(0f, 0f, roll);
    }

    /// <summary>Hace que la dirección a la que miras ahora sea "al frente".</summary>
    public void Recenter()
    {
        if (useGyro)
        {
            yawOffset = -GyroRotation().eulerAngles.y;
        }
        else
        {
            editorYaw = 0f;
            editorPitch = 0f;
            transform.localRotation = Quaternion.identity;
        }
    }
}
