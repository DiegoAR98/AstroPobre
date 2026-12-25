using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TinkerTrek.EditorTools
{
    /// <summary>
    /// Uses the rigged Meshy hero when its files are in Assets/Game/Art/Hero, otherwise the builder
    /// falls back to the hero made of primitives. Sets up the importers, the material and the
    /// Animator controller: the idle with the run on a layer over it, a jump clip scrubbed by vertical speed in the air
    /// (a held stride pose when that clip is missing), and a celebration on the win.
    /// </summary>
    public static partial class LevelBuilder
    {
        const string HeroDir = "Assets/Game/Art/Hero";
        const string HeroSourceTexture = "SourceArt/Meshy/hero/model/texture_0_base_color.png";

        static bool HeroModelAvailable =>
            File.Exists(HeroDir + "/Hero_Rig.fbx") && File.Exists(HeroDir + "/Hero_Run.fbx") && File.Exists(HeroDir + "/Hero_Idle.fbx");

        static HeroRig BuildHeroModel(Transform parent, out Animator animator)
        {
            string texPath = HeroDir + "/Hero_BaseColor.png";
            if (!File.Exists(texPath) && File.Exists(HeroSourceTexture))
            {
                File.Copy(HeroSourceTexture, texPath);
                AssetDatabase.ImportAsset(texPath);
            }

            ConfigureModel(HeroDir + "/Hero_Rig.fbx", false);
            AnimationClip run = ConfigureModel(HeroDir + "/Hero_Run.fbx", true);
            AnimationClip idle = ConfigureModel(HeroDir + "/Hero_Idle.fbx", true);

            Material mat = Lit("Hero", Color.white, 0.45f, 0.25f);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            EditorUtility.SetDirty(mat);

            var rootGo = new GameObject("Visual");
            rootGo.transform.SetParent(parent, false);
            var rig = rootGo.AddComponent<HeroRig>();
            rig.root = rootGo.transform;

            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HeroDir + "/Hero_Rig.fbx"));
            model.name = "Model";
            model.transform.SetParent(rootGo.transform, false);
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = mat;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }

            animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            AnimationClip jump = File.Exists(HeroDir + "/Hero_Jump.fbx") ? ConfigureModel(HeroDir + "/Hero_Jump.fbx", false) : null;
            AnimationClip win = File.Exists(HeroDir + "/Hero_Win.fbx") ? ConfigureModel(HeroDir + "/Hero_Win.fbx", true) : null;
            AnimationClip hover = File.Exists(HeroDir + "/Hero_Hover.fbx") ? ConfigureModel(HeroDir + "/Hero_Hover.fbx", true) : null;
            AnimationClip hit = File.Exists(HeroDir + "/Hero_Hit.fbx") ? ConfigureModel(HeroDir + "/Hero_Hit.fbx", false) : null;
            animator.runtimeAnimatorController = HeroController(idle, run, jump, win, hover, hit);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // The bones that take the body's lean: the spine from the hips up, the neck, the upper arms
            rig.spine = Bones(model, "Spine02", "Spine01", "Spine");
            rig.neck = Bones(model, "neck").FirstOrDefault();
            rig.armL = Bones(model, "LeftArm").FirstOrDefault();
            rig.armR = Bones(model, "RightArm").FirstOrDefault();

            // The cap's propeller is part of the mesh and cannot turn, so a blurred disc turns just above it
            Bounds b = BoundsOf(model);
            Transform head = null;
            foreach (var t in model.GetComponentsInChildren<Transform>())
                if (head == null && t.name.ToLowerInvariant().Contains("head")) head = t;
            var prop = new GameObject("Propeller").transform;
            prop.SetParent(head != null ? head : rootGo.transform, true);
            prop.position = new Vector3(b.center.x, b.max.y - b.size.y * 0.02f, b.center.z);
            prop.rotation = parent.rotation;
            var disc = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.name = "Blur";
            disc.transform.SetParent(prop, false);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            disc.transform.localScale = Vector3.one * (b.size.x * 0.42f / prop.lossyScale.x);
            var dr = disc.GetComponent<Renderer>();
            dr.sharedMaterial = PropBlurMat();
            dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rig.propeller = prop;
            return rig;
        }

        /// <summary>The bones of these names that the model has, in the order asked.</summary>
        static Transform[] Bones(GameObject model, params string[] names)
        {
            var all = model.GetComponentsInChildren<Transform>();
            return names.Select(n => System.Array.Find(all, t => t.name == n)).Where(t => t != null).ToArray();
        }

        static AnimationClip ConfigureModel(string path, bool loop)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            bool dirty = false;
            if (importer.animationType != ModelImporterAnimationType.Generic) { importer.animationType = ModelImporterAnimationType.Generic; dirty = true; }
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None) { importer.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
            if (loop)
            {
                var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
                foreach (var c in clips)
                {
                    if (!c.loopTime) { c.loopTime = true; dirty = true; }
                    c.lockRootPositionXZ = true;
                    c.keepOriginalPositionXZ = true;
                }
                if (dirty || importer.clipAnimations.Length == 0) { importer.clipAnimations = clips; dirty = true; }
            }
            if (dirty) importer.SaveAndReimport();

            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is AnimationClip clip && !clip.name.StartsWith("__")) return clip;
            return null;
        }

        static AnimatorController HeroController(AnimationClip idle, AnimationClip run, AnimationClip jump, AnimationClip win, AnimationClip hover, AnimationClip hit)
        {
            string path = Gen + "/Hero.controller";
            AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("Rate", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("VSpeed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Hover", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Spin", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("AirT", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Win", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Hit", AnimatorControllerParameterType.Bool);
            ctrl.parameters[2].defaultBool = true;

            var sm = ctrl.layers[0].stateMachine;
            var ground = sm.AddState("Ground");
            ground.motion = idle;
            sm.defaultState = ground;

            // The run is a layer of its own, laid over this one by PlayerVisuals as far as the hero is moving, at a pace
            // it sets too. Blended with the idle in one tree, the idle's four seconds stretch a walk into slow motion.
            ctrl.AddLayer("Run");
            var layers = ctrl.layers;
            layers[1].defaultWeight = 0f;
            ctrl.layers = layers;
            var stride = layers[1].stateMachine.AddState("Run");
            stride.motion = run;
            stride.speedParameter = "Rate";
            stride.speedParameterActive = true;

            // In the air: the run clip held at mid-stride, a leaping pose
            var air = sm.AddState("Air");
            if (jump != null)
            {
                // The jump clip is scrubbed by the hero's vertical speed: rising, apex, coming down
                air.motion = jump;
                air.timeParameter = "AirT";
                air.timeParameterActive = true;
            }
            else
            {
                air.motion = run;
                air.speed = 0f;
                air.cycleOffset = 0.3f;
            }
            if (win != null)
            {
                var cheer = sm.AddState("Win");
                cheer.motion = win;
                var toWin = sm.AddAnyStateTransition(cheer);
                toWin.hasExitTime = false;
                toWin.duration = 0.2f;
                toWin.canTransitionToSelf = false;
                toWin.AddCondition(AnimatorConditionMode.If, 0f, "Win");
            }

            var toAir = ground.AddTransition(air);
            toAir.hasExitTime = false;
            toAir.duration = 0.08f;
            toAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            var toGround = air.AddTransition(ground);
            toGround.hasExitTime = false;
            toGround.duration = 0.07f;
            toGround.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            if (hover != null)
            {
                // Under the propeller the hero treads air
                var hov = sm.AddState("Hover");
                hov.motion = hover;
                hov.speed = 1.4f;
                var toHover = air.AddTransition(hov);
                toHover.hasExitTime = false;
                toHover.duration = 0.12f;
                toHover.AddCondition(AnimatorConditionMode.If, 0f, "Hover");
                var fromHover = hov.AddTransition(air);
                fromHover.hasExitTime = false;
                fromHover.duration = 0.12f;
                fromHover.AddCondition(AnimatorConditionMode.IfNot, 0f, "Hover");
                var hoverLand = hov.AddTransition(ground);
                hoverLand.hasExitTime = false;
                hoverLand.duration = 0.07f;
                hoverLand.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            }
            if (hit != null)
            {
                // Knocked up by a hit: the flinch plays until the hero lands
                var flinch = sm.AddState("Hit");
                flinch.motion = hit;
                var toHit = sm.AddAnyStateTransition(flinch);
                toHit.hasExitTime = false;
                toHit.duration = 0.05f;
                toHit.canTransitionToSelf = false;
                toHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
                var fromHit = flinch.AddTransition(air);
                fromHit.hasExitTime = false;
                fromHit.duration = 0.12f;
                fromHit.AddCondition(AnimatorConditionMode.IfNot, 0f, "Hit");
            }
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }
    }
}
