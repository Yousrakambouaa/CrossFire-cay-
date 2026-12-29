using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using Object = UnityEngine.Object;
namespace Cay
{
    public static class CayFactory
    {
        const string Root = "Assets/Cay/", Src = Root + "Source/", Gen = Root + "Production/", Stage = Root + "Crossfire Cay.unity";
        static T Load<T>(string p) where T : Object => AssetDatabase.LoadAssetAtPath<T>(p);
        static T Create<T>(T obj, string name) where T : Object
        {
            var old = Load<T>(Gen + name); if (old) return old;
            AssetDatabase.CreateAsset(obj, Gen + name); return obj;
        }
        static Material Paint(string name, Texture2D map, float ink = 0, int tiles = 1)
        {
            if (!map) throw new Exception("No paint for " + name);
            var mat = Create(new Material(Shader.Find("Cay/Printed color")), name + ".mat");
            mat.mainTexture = map; mat.mainTextureScale = Vector2.one * tiles; mat.SetFloat("_Ink", ink);
            if (name == "Intact concrete block") mat.SetFloat("_Stone", .72f);
            mat.SetFloat("_Flow", name == "Water" ? 1 : 0); mat.SetFloat("_Cull", name.StartsWith("Reward chest") ? 0 : 2); EditorUtility.SetDirty(mat); return mat;
        }
        static AnimatorController Motion()
        {
            var path = Gen + "Cast.controller";
            var ctrl = Load<AnimatorController>(path); if (ctrl) return ctrl;
            ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            var layers = ctrl.layers; layers[0].iKPass = true; ctrl.layers = layers;
            var sm = ctrl.layers[0].stateMachine;
            string[] moves = { "Rifle Idle", "Rifle Aiming Idle", "Firing Rifle", "Reloading", "Strafe Left", "Strafe Right", "Run Left", "Run Right", "Idle Crouching", "Crouch Walk Strafe Left", "Crouch Walk Strafe Right", "Hit Reaction", "Death", "Victory Idle", "Walking", "Rifle Run", "Stand To Crouch", "Crouch To Standing With Rifle" };
            for (int i = 0; i < moves.Length; i++)
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(Src + "Motions/" + moves[i] + ".fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
                if (!clip.isHumanMotion) throw new Exception(clip.name);
                var state = sm.AddState(moves[i], new Vector3(230 + 235 * (i % 3), i / 3 * 72));
                state.motion = clip; state.writeDefaultValues = true;
                if (i == 0) sm.defaultState = state;
            }
            return ctrl;
        }
        static GameObject Produce(string path, AnimatorController ctrl)
        {
            var src = Load<GameObject>(path); var go = Object.Instantiate(src); go.name = src.name;
            var a = go.GetComponent<Animator>();
            if (a)
            {
                if (!a.isHuman) throw new Exception(src.name); a.runtimeAnimatorController = ctrl;
                a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var r = go.GetComponentInChildren<SkinnedMeshRenderer>(); r.updateWhenOffscreen = true;
                var uv = Load<GameObject>(path.Replace("/Cast/", "/Compare/")).GetComponentInChildren<MeshFilter>().sharedMesh.uv.ToHashSet();
                if (!r.sharedMesh.uv.All(uv.Contains)) throw new Exception("UV mapping " + src.name);
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                string n = go.name; if (n == "Reward chest") n += r.name.Split('_').Last();
                var tex = Load<Texture2D>(Src + (a ? "Cast/" : "Props/") + n + (a ? ".png" : ".jpg"));
                if (!tex) { n = "colormap"; tex = Load<Texture2D>(Src + "Props/colormap.png"); }
                var m = Paint(n, tex, a ? .87f : .32f); r.sharedMaterials = Enumerable.Repeat(m, r.sharedMaterials.Length).ToArray();
            }
            if (!a)
            {
                var wrapper = new GameObject(go.name);
                go.transform.SetParent(wrapper.transform, true);
                go = wrapper;
            }
            if (go.name == "Reward chest")
            {
                var hinge = new GameObject("Hinge").transform; hinge.SetParent(go.transform, false);
                hinge.position = new Vector3(0, .405f, -.304f);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) if (r.name != "tripo_part_0") r.transform.SetParent(hinge, true);
            }
            var result = PrefabUtility.SaveAsPrefabAsset(go, Gen + src.name + ".prefab"); Object.DestroyImmediate(go); return result;
        }
        static AudioMixer Mixer()
        {
            string path = Gen + "Cay.mixer"; var mix = Load<AudioMixer>(path); if (mix) return mix;
            var t = TypeCache.GetTypesDerivedFrom<AudioMixer>().First(x => x.Name == "AudioMixerController");
            mix = (AudioMixer)t.GetMethod("CreateMixerControllerAtPath").Invoke(null, new object[] { path });
            var master = t.GetProperty("masterGroup").GetValue(mix);
            foreach (var n in new[] { "Music", "Effects", "Interface" })
            {
                var g = t.GetMethod("CreateNewGroup").Invoke(mix, new object[] { n, true });
                t.GetMethod("AddChildToParent").Invoke(mix, new[] { g, master });
            }
            EditorUtility.SetDirty(mix); AssetDatabase.SaveAssets(); return mix;
        }
        static GameObject Effect(string name)
        {
            var path = AssetDatabase.FindAssets("t:Prefab " + name.Split(' ')[0], new[] { "Assets/JMO Assets" }).Select(AssetDatabase.GUIDToAssetPath).First(p => Path.GetFileNameWithoutExtension(p) == name);
            var g = Object.Instantiate(Load<GameObject>(path)); g.name = name;
            foreach (var c in g.GetComponentsInChildren<MonoBehaviour>(true)) if (c) Object.DestroyImmediate(c);
            foreach (var c in g.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(c);
            foreach (var p in g.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = p.main; main.stopAction = ParticleSystemStopAction.None; main.maxParticles = Math.Min(80, main.maxParticles); main.loop = false;
            }
            foreach (var r in g.GetComponentsInChildren<ParticleSystemRenderer>(true)) foreach (var m in r.sharedMaterials) if (m && !m.shader.isSupported) throw new Exception(m.name);
            var result = PrefabUtility.SaveAsPrefabAsset(g, Gen + name + ".prefab"); Object.DestroyImmediate(g); return result;
        }
        [MenuItem("Cay/Assemble production")]
        public static void Assemble()
        {
            if (!AssetDatabase.IsValidFolder(Gen.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/Cay", "Production");
            var book = Create(ScriptableObject.CreateInstance<CayBook>(), "Field Guide.asset");
            var ctrl = Motion();
            book.models = AssetDatabase.FindAssets("t:Model", new[] { Src + "Cast", Src + "Props" }).Select(g => Produce(AssetDatabase.GUIDToAssetPath(g), ctrl)).ToArray();
            book.art = AssetDatabase.FindAssets("t:Texture2D", new[] { Src + "Art" }).Select(g => Load<Texture2D>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            book.display = Load<Font>(Src + "Art/Roboto-BlackItalic.ttf"); book.body = Load<Font>(Src + "Art/Roboto-Bold.ttf");
            book.sounds = AssetDatabase.FindAssets("t:AudioClip", new[] { Src + "Sounds" }).Select(g => Load<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            book.sand = Paint("Beach", Load<Texture2D>(Src + "Props/Sand.png"), 0, 4);
            book.wave = Paint("Water", Load<Texture2D>(Src + "Props/Wave.png"), 0, 20);
            book.particles = new[] { "CFXR Flash", "CFXR Hit A (Red)", "CFXR2 Ground Hit", "CFXR3 Hit Misc F Smoke", "CFXR Explosion 1", "CFXR Hit D 3D (Yellow)", "CFXR4 Firework 1 Cyan-Purple (HDR)" }.Select(Effect).ToArray();
            book.mixer = Mixer();
            EditorUtility.SetDirty(book); AssetDatabase.SaveAssets();
            Debug.Log("Cay assembled " + book.models.Length + " prefabs and " + book.sounds.Length + " recordings");
        }
        [MenuItem("Cay/Prepare launch scene")]
        public static void Scene()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) throw new Exception("Save the open scene before switching.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Cay camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            cam.tag = "MainCamera"; cam.nearClipPlane = .045f; cam.farClipPlane = 140;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var sun = new GameObject("Afternoon sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Hard; sun.transform.rotation = Quaternion.Euler(46, -36, 0);
            RenderSettings.sun = sun; RenderSettings.ambientLight = new Color(.84f, .83f, .8f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 18; RenderSettings.fogEndDistance = 76;
            RenderSettings.fogColor = new Color(.72f, .92f, .97f);
            var t = Type.GetType("Cay.CayGame, Assembly-CSharp");
            var game = new GameObject("Crossfire Cay").AddComponent(t);
            t.GetField("book").SetValue(game, Load<CayBook>(Gen + "Field Guide.asset"));
            EditorSceneManager.SaveScene(scene, Stage);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Stage, true) };
            PlayerSettings.productName = "Crossfire Cay"; PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.Android.autoRotationBehavior = AndroidAutoRotationBehavior.Sensor;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.defaultScreenWidth = 450; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.crossfirecay.palmpoint");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Cay/Android development build")]
        public static void Build()
        {
            Directory.CreateDirectory("Builds");
            File.WriteAllText("Builds/result.txt", "Started " + DateTime.Now);
            try
            {
                var report = BuildPipeline.BuildPlayer(new[] { Stage }, "Builds/CrossfireCay.apk", BuildTarget.Android, BuildOptions.Development);
                File.WriteAllText("Builds/result.txt", report.summary.result + " " + report.summary.totalTime + " " + report.summary.totalErrors + " errors");
            }
            catch (Exception e) { File.WriteAllText("Builds/result.txt", e.ToString()); throw; }
        }
    }
}
