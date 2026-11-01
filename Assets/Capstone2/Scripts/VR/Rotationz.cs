using UnityEngine;

// Lógica de Rotationz.cs suministrada por el usuario.
// El nombre coincide con el archivo para poder adjuntarlo en Unity.
public class Rotationz : MonoBehaviour
{
    public float degreesPerSecond = 20f;

    private void Update()
    {
        transform.Rotate(0f, 0f, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
