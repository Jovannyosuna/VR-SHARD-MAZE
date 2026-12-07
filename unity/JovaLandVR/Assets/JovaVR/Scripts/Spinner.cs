using UnityEngine;

/// <summary>Hace girar el objeto lentamente (el cristal de Vance / prueba "Hello VR").</summary>
public class Spinner : MonoBehaviour
{
    public Vector3 degreesPerSecond = new Vector3(20f, 45f, 0f);

    void Update()
    {
        transform.Rotate(degreesPerSecond * Time.deltaTime);
    }
}
