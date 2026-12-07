using UnityEngine;

/// <summary>
/// Cámara del juego ("cabeza" de Vance). Dibuja la escena dos veces (ojo izquierdo
/// y derecho) para el visor tipo Cardboard, o una sola vez en modo sin visor.
///
/// Dos vistas:
///  - Primera persona (por defecto): los ojos de Vance; lo sigue mientras camina.
///  - Aérea: el laberinto completo como maqueta, con Vance y los guardianes a la vista.
///
/// Se mira deslizando el dedo en la mitad derecha de la pantalla (TouchControls).
/// Si el teléfono tiene giroscopio, en primera persona también se usa.
/// </summary>
public class VRHeadRig : MonoBehaviour
{
    public enum ViewMode { Aerial, FirstPerson }

    /// La cámara activa (los sprites la usan para mirarla).
    public static VRHeadRig Main { get; private set; }

    public const float AerialDistanceFactor = 0.7f; // distancia = tamaño del laberinto x este número

    [Header("Vista")]
    public ViewMode mode = ViewMode.FirstPerson;
    [Tooltip("true = dos imágenes (visor VR). false = una sola imagen.")]
    public bool stereo = false;
    public float eyeSeparation = 0.064f;
    public float fieldOfView = 70f;
    public float eyeHeight = 0.75f;
    public float aerialPitch = 45f;

    [Header("Referencias")]
    public PlayerController player;

    Camera leftEye, rightEye;
    bool useGyro;
    float gyroYawOffset;
    float yaw = 270f;   // Vance empieza mirando hacia la izquierda del laberinto (-X)
    float pitch;
    Vector3 mazeCenter;
    float mazeSize = 27f;

    void Awake()
    {
        Main = this;
        leftEye = CreateEye("OjoIzquierdo");
        rightEye = CreateEye("OjoDerecho");
        ApplyStereo();
        if (GetComponent<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
    }

    void Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Application.targetFrameRate = 60;
        useGyro = SystemInfo.supportsGyroscope && !Application.isEditor;
        if (useGyro) Input.gyro.enabled = true;
        SetMode(mode);
    }

    Camera CreateEye(string eyeName)
    {
        var go = new GameObject(eyeName);
        go.transform.SetParent(transform, false);
        var cam = go.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;
        cam.fieldOfView = fieldOfView;
        return cam;
    }

    public void SetMazeCenter(Vector3 center, float size)
    {
        mazeCenter = center;
        mazeSize = size;
    }

    public void SetStereo(bool enabled)
    {
        stereo = enabled;
        ApplyStereo();
    }

    public void SetMode(ViewMode newMode)
    {
        mode = newMode;
        pitch = mode == ViewMode.Aerial ? aerialPitch : 0f;
        if (player != null) player.SetAvatarVisible(mode == ViewMode.Aerial);
    }

    void ApplyStereo()
    {
        if (stereo)
        {
            leftEye.rect = new Rect(0f, 0f, 0.5f, 1f);
            rightEye.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            leftEye.transform.localPosition = new Vector3(-eyeSeparation / 2f, 0f, 0f);
            rightEye.transform.localPosition = new Vector3(eyeSeparation / 2f, 0f, 0f);
            rightEye.enabled = true;
        }
        else
        {
            leftEye.rect = new Rect(0f, 0f, 1f, 1f);
            leftEye.transform.localPosition = Vector3.zero;
            rightEye.enabled = false;
        }
    }

    /// Vuelve a mirar al frente (doble toque o botón de Flutter).
    public void Recenter()
    {
        pitch = mode == ViewMode.Aerial ? aerialPitch : 0f;
        if (useGyro) gyroYawOffset = -GyroRotation().eulerAngles.y;
    }

    void LateUpdate()
    {
        Vector2 look = TouchControls.Look;
        yaw += look.x;
        pitch -= look.y;
        if (TouchControls.RecenterRequested) Recenter();

        if (mode == ViewMode.Aerial)
        {
            pitch = Mathf.Clamp(pitch, 20f, 89f);
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = mazeCenter + rot * new Vector3(0f, 0f, -mazeSize * AerialDistanceFactor);
            transform.rotation = rot;
        }
        else
        {
            pitch = Mathf.Clamp(pitch, -70f, 70f);
            if (player != null) transform.position = player.transform.position + Vector3.up * eyeHeight;
            transform.rotation = useGyro
                ? Quaternion.Euler(0f, gyroYawOffset + yaw, 0f) * GyroRotation()
                : Quaternion.Euler(pitch, yaw, 0f);
        }
    }

    /// Orientación del giroscopio convertida al sistema de Unity, según cómo esté acostado el teléfono.
    Quaternion GyroRotation()
    {
        Quaternion q = Input.gyro.attitude;
        Quaternion unityQ = new Quaternion(q.x, q.y, -q.z, -q.w);
        float roll = 0f;
        if (Screen.orientation == ScreenOrientation.LandscapeLeft) roll = -90f;
        else if (Screen.orientation == ScreenOrientation.LandscapeRight) roll = 90f;
        return Quaternion.Euler(90f, 0f, 0f) * unityQ * Quaternion.Euler(0f, 0f, roll);
    }
}
