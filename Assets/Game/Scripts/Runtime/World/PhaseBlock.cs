using System.Collections;
using UnityEngine;

namespace TinkerTrek
{
    /// <summary>A platform that is either solid or a see-through ghost with no collision. Plates and bell locks switch it.</summary>
    public class PhaseBlock : MonoBehaviour
    {
        public Material solidMat, ghostMat;
        public bool solid = true;
        public Renderer rend; // the renderer of the model; the one on this object when not set

        Collider col;
        Vector3 restScale;

        void Awake()
        {
            if (rend == null) rend = GetComponent<Renderer>();
            col = GetComponent<Collider>();
            restScale = rend.transform.localScale;
            Set(solid);
        }

        public void Set(bool on)
        {
            StopAllCoroutines();
            rend.transform.localScale = restScale;
            solid = on;
            col.enabled = on;
            rend.sharedMaterial = on ? solidMat : ghostMat;
        }

        /// <summary>
        /// Turns solid as the reward of a puzzle. It holds at once, and is seen to wake after
        /// <paramref name="delay"/> seconds with a swell and a tick, so that a bridge wakes slab by slab while the camera looks.
        /// </summary>
        public void Wake(float delay)
        {
            if (solid) return;
            solid = true;
            col.enabled = true;
            StopAllCoroutines();
            StartCoroutine(Waking(delay));
        }

        IEnumerator Waking(float delay)
        {
            yield return new WaitForSeconds(delay);
            rend.sharedMaterial = solidMat;
            Sfx.Play(Sfx.Gear, 0.5f);
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.3f)
            {
                rend.transform.localScale = restScale * (1f + 0.12f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            rend.transform.localScale = restScale;
        }

        /// <summary>Warning flash before a timed block goes: it looks like a ghost but still holds.</summary>
        public void Flash(bool ghostLook) => rend.sharedMaterial = ghostLook ? ghostMat : solidMat;
    }
}
