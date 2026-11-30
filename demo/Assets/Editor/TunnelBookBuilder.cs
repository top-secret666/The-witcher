#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;
using System.IO;

namespace Karkas.TunnelBook
{
    public static class TunnelBookBuilder
    {
        const string ArtDir = "Assets/Art/TunnelBook";
        const string MatDir = "Assets/Art/TunnelBook/Materials";
        const string WalkPath = "Assets/Art/TunnelBook/TunnelBookWalk.json";
        const string ScenePath = "Assets/Scenes/TunnelBook_Forest.unity";

        [System.Serializable] class TrackData { public string name; public int order; public float[] levels; public string[] files; }
        [System.Serializable] class Doc { public TrackData[] tracks; }

        [MenuItem("Karkas/Create Scene TunnelBook_Forest")]
        public static void Create()
        {
            AssetDatabase.Refresh();
            var shader = Shader.Find("Karkas/TunnelBookLayer");
            if (shader == null) { Debug.LogError("[TunnelBook] Shader Karkas/TunnelBookLayer not found. Wait for compile and try again."); return; }
            var walk = AssetDatabase.LoadAssetAtPath<TextAsset>(WalkPath);
            if (walk == null) { Debug.LogError("[TunnelBook] Missing " + WalkPath); return; }
            var doc = JsonUtility.FromJson<Doc>(walk.text);

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("TunnelBook_Forest", "Scene TunnelBook_Forest already exists. Rebuild it?", "Rebuild", "Cancel")) return;

            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory("Assets/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1000f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<TunnelBookCamera>();
            camGo.transform.position = Vector3.zero;
            camGo.transform.rotation = Quaternion.identity;

            var rootGo = new GameObject("TunnelBook_Layers");
            var director = rootGo.AddComponent<TunnelBookDirector>();
            director.walkJson = walk;
            var refs = new List<TunnelBookDirector.TrackRef>();

            foreach (var t in doc.tracks)
            {
                var texs = new List<Texture2D>();
                foreach (var f in t.files) texs.Add(SetupTexture($"{ArtDir}/{f}"));

                string matPath = $"{MatDir}/{t.name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
                mat.shader = shader;
                mat.SetTexture("_MainTex", texs[0]);
                mat.SetTexture("_TexB", texs[texs.Count > 1 ? 1 : 0]);
                mat.SetFloat("_Blend", 0f);
                mat.SetColor("_Tint", Color.white);
                mat.renderQueue = 3000 + t.order;
                EditorUtility.SetDirty(mat);

                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = t.name;
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(rootGo.transform, false);
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.sortingOrder = t.order * 10;   // the project uses the URP 2D Renderer, it sorts by sorting order

                refs.Add(new TunnelBookDirector.TrackRef { name = t.name, renderer = mr, levelTextures = texs.ToArray(), levelRadius = t.levels });
            }
            director.tracks = refs.ToArray();
            director.Initialize();
            director.Apply(0f);   // place all cards now, so slide 30 is visible in Edit Mode too
            EditorUtility.SetDirty(rootGo);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[TunnelBook] Scene created: " + ScenePath + ". Press Play, hold W: the walk goes from slide 30 to slide 1.");
        }

        static Texture2D SetupTexture(string path)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) { Debug.LogError("[TunnelBook] Missing texture " + path); return null; }
            imp.textureType = TextureImporterType.Default;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.anisoLevel = 2;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
#endif
