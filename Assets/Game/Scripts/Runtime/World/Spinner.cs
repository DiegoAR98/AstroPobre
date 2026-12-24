using UnityEngine;

namespace TinkerTrek
{
    /// <summary>Turns scenery (a windmill rotor) around one of its own axes.</summary>
    public class Spinner : MonoBehaviour
    {
        public Vector3 axis = Vector3.forward;
        public float degreesPerSecond = 40f;

        void Update() => transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
