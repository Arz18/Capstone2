using UnityEngine;

namespace Capstone2
{
    // Giro decorativo y continuo (anemómetro, veleta, ventiladores de los equipos del laboratorio).
    public sealed class SimpleSpin : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float degreesPerSecond = 90f;

        private void Update()
        {
            transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
