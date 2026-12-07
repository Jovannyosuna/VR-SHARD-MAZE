using UnityEngine;

/// <summary>
/// Controles sin giroscopio:
///  - Mitad IZQUIERDA de la pantalla: joystick virtual. Pon el dedo y deslízalo
///    hacia donde quieras caminar.
///  - Mitad DERECHA: desliza para mirar alrededor. Doble toque = recentrar.
///  - En el editor: W A S D o flechas para caminar, clic izquierdo y arrastrar para mirar.
/// </summary>
public class TouchControls : MonoBehaviour
{
    /// x = lateral, y = adelante. Largo máximo 1.
    public static Vector2 Move { get; private set; }
    /// Grados a girar este cuadro: x = horizontal, y = vertical.
    public static Vector2 Look { get; private set; }
    /// true durante el cuadro en que se hizo doble toque.
    public static bool RecenterRequested { get; private set; }

    [Tooltip("Grados que gira la vista al deslizar el dedo a lo ancho de toda la pantalla.")]
    public float lookDegreesPerScreen = 200f;
    [Tooltip("Radio del joystick como fracción del alto de la pantalla.")]
    public float joystickRadius = 0.14f;
    public float mouseSensitivity = 3f;

    int moveFinger = -1;
    int lookFinger = -1;
    Vector2 moveOrigin;
    float lastTapTime;

    void Update()
    {
        Vector2 move = Vector2.zero;
        Vector2 look = Vector2.zero;
        RecenterRequested = false;

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            switch (t.phase)
            {
                case TouchPhase.Began:
                    if (t.position.x < Screen.width * 0.5f && moveFinger < 0)
                    {
                        moveFinger = t.fingerId;
                        moveOrigin = t.position;
                    }
                    else if (lookFinger < 0)
                    {
                        lookFinger = t.fingerId;
                        if (Time.time - lastTapTime < 0.3f) RecenterRequested = true;
                        lastTapTime = Time.time;
                    }
                    break;

                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    if (t.fingerId == moveFinger)
                    {
                        float radius = Screen.height * joystickRadius;
                        move = Vector2.ClampMagnitude((t.position - moveOrigin) / radius, 1f);
                    }
                    else if (t.fingerId == lookFinger)
                    {
                        look += t.deltaPosition * (lookDegreesPerScreen / Mathf.Max(1, Screen.width));
                    }
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    if (t.fingerId == moveFinger) moveFinger = -1;
                    if (t.fingerId == lookFinger) lookFinger = -1;
                    break;
            }
        }

        if (Input.touchCount == 0)
        {
            moveFinger = -1;
            lookFinger = -1;

            // Teclado y mouse (editor o PC).
            move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            move = Vector2.ClampMagnitude(move, 1f);
            if (Input.GetMouseButton(0) || Input.GetMouseButton(1))
                look = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * mouseSensitivity;
        }

        // Zona muerta pequeña para que el personaje no "tiemble" con el dedo quieto.
        if (move.magnitude < 0.15f) move = Vector2.zero;

        Move = move;
        Look = look;
    }
}
