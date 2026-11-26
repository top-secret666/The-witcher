using System;
using UnityEngine;

namespace Karkas.TunnelBook
{
    /// <summary>
    /// Plays Dana's PowerPoint backwards as a real 3D scene: slide 30 at the start, slide 1 (the shore) at the end.
    /// Every picture is a card in 3D. For every moment of the walk the card is placed so that, seen from the camera,
    /// it has exactly the position and size it has on the slides (data: TunnelBookWalk.json). Cards that grow
    /// move closer to the camera, so the perspective, the head bob parallax and the depth order are real.
    /// Blur follows the Artistic Blur radius of each slide (smooth blend between pre-blurred textures).
    /// </summary>
    [ExecuteAlways]
    public class TunnelBookDirector : MonoBehaviour
    {
        [Serializable]
        public class TrackRef
        {
            public string name;
            public Renderer renderer;
            public Texture2D[] levelTextures;
            public float[] levelRadius;
        }

        [Serializable] class TrackData
        {
            public string name; public int order; public float depth, wref;
            public float[] pad; public float[] levels; public float[] data;
        }
        [Serializable] class Doc { public int n; public int stride; public TrackData[] tracks; }

        public TextAsset walkJson;
        public TrackRef[] tracks;
        public float fov = 40f;
        public float minDepth = 2.5f;
        public bool letterbox169 = true;

        Doc doc;
        Material[] mats;
        TrackData[] td;
        int[] bracket;
        Camera cam;
        float lastAspect;
        static readonly int BlendId = Shader.PropertyToID("_Blend");
        static readonly int TintId = Shader.PropertyToID("_Tint");
        static readonly int TexAId = Shader.PropertyToID("_MainTex");
        static readonly int TexBId = Shader.PropertyToID("_TexB");

        void OnEnable() { Initialize(); Apply(Application.isPlaying ? TunnelBookCamera.Progress : 0f); }

        void Start()
        {
            if (Application.isPlaying && doc == null) { Initialize(); Apply(0f); }
        }

        /// <summary>Reads the walk data and prepares the materials. Safe to call in Edit Mode, so the first frame is visible without Play.</summary>
        public void Initialize()
        {
            if (walkJson == null || tracks == null) return;
            cam = Camera.main;
            doc = JsonUtility.FromJson<Doc>(walkJson.text);
            mats = new Material[tracks.Length];
            td = new TrackData[tracks.Length];
            bracket = new int[tracks.Length];
            for (int i = 0; i < tracks.Length; i++)
            {
                if (tracks[i].renderer == null) continue;
                mats[i] = Application.isPlaying ? tracks[i].renderer.material : tracks[i].renderer.sharedMaterial;
                bracket[i] = -1;
                foreach (var t in doc.tracks) if (t.name == tracks[i].name) td[i] = t;
                if (td[i] == null) Debug.LogError("[TunnelBook] no data for track " + tracks[i].name);
            }
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            Apply(TunnelBookCamera.Progress);
            FixAspect();
        }

        void FixAspect()
        {
            if (!letterbox169 || cam == null || !Application.isPlaying) return;
            float sa = (float)Screen.width / Mathf.Max(1, Screen.height);
            if (Mathf.Abs(sa - lastAspect) < 0.0001f) return;
            lastAspect = sa;
            float target = 16f / 9f;
            if (sa > target) { float w = target / sa; cam.rect = new Rect((1f - w) * 0.5f, 0f, w, 1f); }
            else { float h = sa / target; cam.rect = new Rect(0f, (1f - h) * 0.5f, 1f, h); }
        }

        public void Apply(float u)
        {
            if (doc == null || mats == null) return;
            float f = Mathf.Clamp01(u) * (doc.n - 1);
            int i0 = Mathf.Min(doc.n - 2, (int)f);
            float k = f - i0;
            float tanH = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            const float aspect = 16f / 9f;
            int S = doc.stride;

            for (int i = 0; i < tracks.Length; i++)
            {
                var t = td[i]; if (t == null || tracks[i].renderer == null) continue;
                var d = t.data;
                int a = i0 * S, b = a + S;
                float al = Mathf.Lerp(d[a], d[b], k);
                var r = tracks[i].renderer;
                if (al < 0.003f) { r.enabled = false; continue; }
                r.enabled = true;
                float x = Mathf.Lerp(d[a + 1], d[b + 1], k);
                float y = Mathf.Lerp(d[a + 2], d[b + 2], k);
                float w = Mathf.Lerp(d[a + 3], d[b + 3], k);
                float h = Mathf.Lerp(d[a + 4], d[b + 4], k);
                float rad = Mathf.Lerp(d[a + 5], d[b + 5], k);
                float tint = Mathf.Lerp(d[a + 6], d[b + 6], k);

                // the card comes closer when it grows on the slides
                float s = Mathf.Max(0.05f, w / t.wref);
                float depth = Mathf.Max(minDepth, t.depth / s);
                float visH = 2f * depth * tanH;
                float visW = visH * aspect;

                float pl = t.pad[0], pr = t.pad[1], pt = t.pad[2], pb = t.pad[3];
                float wf = w * (1f + pl + pr), hf = h * (1f + pt + pb);
                float xf = x - pl * w, yf = y - pt * h;
                var tr = r.transform;
                tr.localPosition = new Vector3((xf + wf * 0.5f - 0.5f) * visW, -(yf + hf * 0.5f - 0.5f) * visH, depth);
                tr.localScale = new Vector3(wf * visW, hf * visH, 1f);

                // blur: bracket two pre-blurred textures by the radius
                var rr = tracks[i].levelRadius; var tx = tracks[i].levelTextures;
                var m = mats[i];
                if (rr.Length == 1)
                {
                    if (bracket[i] != 0) { m.SetTexture(TexAId, tx[0]); m.SetTexture(TexBId, tx[0]); bracket[i] = 0; }
                    m.SetFloat(BlendId, 0f);
                }
                else
                {
                    float rc = Mathf.Clamp(rad, rr[0], rr[rr.Length - 1]);
                    int lo = 0;
                    while (lo < rr.Length - 2 && rc >= rr[lo + 1]) lo++;
                    float bl = Mathf.InverseLerp(rr[lo], rr[lo + 1], rc);
                    if (bracket[i] != lo) { m.SetTexture(TexAId, tx[lo]); m.SetTexture(TexBId, tx[lo + 1]); bracket[i] = lo; }
                    m.SetFloat(BlendId, bl);
                }
                m.SetColor(TintId, new Color(tint, tint, tint, al));
            }
        }
    }
}
