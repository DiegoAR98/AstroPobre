using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// The hero's body parts. Built from primitives so the game always has a hero, and animated in code
    /// by <see cref="PlayerVisuals"/>. A generated model can replace the parts under <see cref="root"/> later.
    /// </summary>
    public class HeroRig : MonoBehaviour
    {
        public Transform root;        // squash, stretch and lean are applied here; pivot at the feet
        public Transform body, head, propeller, footL, footR, handL, handR;
        public Renderer lens;
        /// <summary>Bones of a rigged model that take the body's lean: the spine from the hips up, the neck, the upper arms. The hero of primitives has none.</summary>
        public Transform[] spine;
        public Transform neck, armL, armR;

        public static HeroRig Build(Transform parent, Material copper, Material teal, Material lensMat, Material dark)
        {
            var rootGo = new GameObject("Visual");
            rootGo.transform.SetParent(parent, false);
            var rig = rootGo.AddComponent<HeroRig>();
            rig.root = rootGo.transform;

            rig.body = Part(PrimitiveType.Sphere, "Body", rig.root, new Vector3(0f, 0.42f, 0f), new Vector3(0.56f, 0.5f, 0.5f), copper);
            Part(PrimitiveType.Cylinder, "Belt", rig.body, new Vector3(0f, -0.3f, 0f), new Vector3(0.92f, 0.06f, 0.92f), teal);
            rig.head = Part(PrimitiveType.Sphere, "Head", rig.root, new Vector3(0f, 0.78f, 0f), new Vector3(0.42f, 0.36f, 0.42f), copper);
            Part(PrimitiveType.Cylinder, "Collar", rig.head, new Vector3(0f, -0.42f, 0f), new Vector3(1.05f, 0.08f, 1.05f), teal);
            Part(PrimitiveType.Cylinder, "LensRing", rig.head, new Vector3(0f, 0.05f, 0.44f), new Vector3(0.62f, 0.06f, 0.62f), teal, new Vector3(90f, 0f, 0f));
            rig.lens = Part(PrimitiveType.Sphere, "Lens", rig.head, new Vector3(0f, 0.05f, 0.42f), new Vector3(0.46f, 0.5f, 0.3f), lensMat).GetComponent<Renderer>();
            Part(PrimitiveType.Cylinder, "Stalk", rig.head, new Vector3(0f, 0.6f, 0f), new Vector3(0.1f, 0.14f, 0.1f), dark);
            rig.propeller = new GameObject("Propeller").transform;
            rig.propeller.SetParent(rig.head, false);
            rig.propeller.localPosition = new Vector3(0f, 0.76f, 0f);
            Part(PrimitiveType.Cube, "BladeA", rig.propeller, Vector3.zero, new Vector3(1.3f, 0.04f, 0.22f), teal);
            Part(PrimitiveType.Cube, "BladeB", rig.propeller, Vector3.zero, new Vector3(0.22f, 0.04f, 1.3f), teal);
            Part(PrimitiveType.Sphere, "Hub", rig.propeller, Vector3.zero, new Vector3(0.2f, 0.2f, 0.2f), dark);

            rig.footL = Part(PrimitiveType.Sphere, "FootL", rig.root, new Vector3(-0.16f, 0.09f, 0.03f), new Vector3(0.24f, 0.18f, 0.32f), teal);
            rig.footR = Part(PrimitiveType.Sphere, "FootR", rig.root, new Vector3(0.16f, 0.09f, 0.03f), new Vector3(0.24f, 0.18f, 0.32f), teal);
            rig.handL = Part(PrimitiveType.Sphere, "HandL", rig.root, new Vector3(-0.38f, 0.4f, 0f), new Vector3(0.17f, 0.17f, 0.17f), teal);
            rig.handR = Part(PrimitiveType.Sphere, "HandR", rig.root, new Vector3(0.38f, 0.4f, 0f), new Vector3(0.17f, 0.17f, 0.17f), teal);
            return rig;
        }

        static Transform Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localEulerAngles = euler;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }
    }
}
