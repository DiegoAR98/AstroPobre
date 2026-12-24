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

        void Awake()
        {
            if (rend == null) rend = GetComponent<Renderer>();
            col = GetComponent<Collider>();
            Set(solid);
        }

        public void Set(bool on)
        {
            solid = on;
            col.enabled = on;
            rend.sharedMaterial = on ? solidMat : ghostMat;
        }

        /// <summary>Warning flash before a timed block goes: it looks like a ghost but still holds.</summary>
        public void Flash(bool ghostLook) => rend.sharedMaterial = ghostLook ? ghostMat : solidMat;
    }
}
