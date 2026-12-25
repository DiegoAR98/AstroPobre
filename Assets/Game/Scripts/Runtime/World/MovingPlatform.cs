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

        public bool running = true; // a platform that is not running waits where it is: a light yard switches its lifts

        Vector3 origin;
        float waited; // seconds spent not running, taken out of its clock

        void Awake()
        {
            origin = transform.position;
            if (!running) waited = Time.time; // a lift that starts switched off leaves from its first end when it is switched on
        }

        void Update()
        {
            if (!running)
            {
                waited += Time.deltaTime;
                return;
            }
            float k = 0.5f - 0.5f * Mathf.Cos(((Time.time - waited) / period + phase) * Mathf.PI * 2f);
            transform.position = origin + offset * k;
        }
    }
}
