using UnityEngine;

namespace TinkerTrek
{
    /// <summary>Slides between its start point and start + offset, easing at both ends. Moves before the player does.</summary>
    [DefaultExecutionOrder(-50)]
    public class MovingPlatform : MonoBehaviour
    {
        public Vector3 offset = new Vector3(6f, 0f, 0f);
        public float period = 5f;   // seconds for there and back
        public float phase;

        Vector3 origin;

        void Awake() => origin = transform.position;

        void Update()
        {
            float k = 0.5f - 0.5f * Mathf.Cos((Time.time / period + phase) * Mathf.PI * 2f);
            transform.position = origin + offset * k;
        }
    }
}
