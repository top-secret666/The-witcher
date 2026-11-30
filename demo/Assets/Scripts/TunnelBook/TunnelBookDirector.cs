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
    /// Two extras on top of the slide data:
    ///  - layer drag: near pines follow the head bob at 100% with a 0.04 s delay, mid layers at 50%, far sky at 5%;
    ///  - calm far layers: the far sky/tower grows less over the walk than on the slides;
    ///  - side tree spread: pines and trees left and right of the road start close to the path
    ///    (slide 30) and move apart as we walk, opening the view (as in the presentation).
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

        [Header("Layer drag (how much each card follows the head bob)")]
        public bool layerLag = true;
        public float layerLagTime = 0.04f;     // seconds of delay (0 = off)
        [Range(0f, 1.5f)] public float layerNearAmp = 1.00f;  // pines: 100% of the delayed bob
        [Range(0f, 1.5f)] public float layerMidAmp = 0.50f;   // rocks and path: 50%
        [Range(0f, 1.5f)] public float layerFarAmp = 0.05f;   // moon and tower: 5%
        public float layerNearDepth = 10f;     // metres, front pines sit around 9
        public float layerMidDepth = 40f;      // mid rocks sit around 34
        public float layerFarDepth = 150f;     // sky / tower

        [Header("Calm far layers (sky and tower)")]
        public float farCalmDepth = 140f;      // only cards at this depth or farther
        [Range(0f, 1f)] public float farGrowthKeep = 0.45f; // 1 = like the slides (about +16%), 0.45 = about +7%
        public Vector2 vanishPoint = new Vector2(0.5f, 0.6f);  // screen point the far cards grow from

        [Header("Side tree spread (the forest opens as you walk)")]
        [Range(0f, 2f)] public float sideSpreadStrength = 0.25f; // 0 = off, 0.25 = a clear but quiet opening
        public string[] sideSpreadTracks = { "front_pines", "mid_trees", "left_trees" };

        Doc doc;
        Material[] mats;
        TrackData[] td;
        int[] bracket;
        Camera cam;
        float lastAspect;
        Vector2 curBob, lagBob, lagBobVel;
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
            UpdateLag();
            Apply(TunnelBookCamera.Progress);
            FixAspect();
        }

        // the camera script writes its offset in Update, here it is smoothed with a short delay
        void UpdateLag()
        {
            curBob = TunnelBookCamera.BobOffset;
            float dt = Time.deltaTime;
            if (layerLagTime > 0.0001f && dt > 0f)
                lagBob = Vector2.SmoothDamp(lagBob, curBob, ref lagBobVel, layerLagTime, Mathf.Infinity, dt);
            else { lagBob = curBob; lagBobVel = Vector2.zero; }
        }

        // 100% at and nearer than layerNearDepth, 50% at mid, 5% at and farther than far
        float DragAmp(float depth)
        {
            if (depth <= layerNearDepth) return layerNearAmp;
            if (depth <= layerMidDepth)
                return Mathf.Lerp(layerNearAmp, layerMidAmp, Mathf.InverseLerp(layerNearDepth, layerMidDepth, depth));
            return Mathf.Lerp(layerMidAmp, layerFarAmp, Mathf.InverseLerp(layerMidDepth, layerFarDepth, depth));
        }

        bool IsSideTrack(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (sideSpreadTracks != null && sideSpreadTracks.Length > 0)
            {
                for (int i = 0; i < sideSpreadTracks.Length; i++)
                    if (sideSpreadTracks[i] == name) return true;
                return false;
            }
            return name == "front_pines" || name == "mid_trees" || name == "left_trees";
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

                // calm far layers: the sky and tower grow only a part of what the slides do (start stays exactly as on slide 30)
                if (farGrowthKeep < 0.999f && t.depth >= farCalmDepth)
                {
                    float s2 = Mathf.Max(0.05f, 1f + (s - 1f) * farGrowthKeep);
                    float grow = s2 / s;
                    x = vanishPoint.x + (x - vanishPoint.x) * grow;
                    y = vanishPoint.y + (y - vanishPoint.y) * grow;
                    w *= grow; h *= grow;
                    s = s2;
                }

                // side tree spread: extra width around the road (vanishPoint.x), not a change of depth.
                // 0 at the start of the walk (s = 1, so the first slide still matches), then the left and
                // right trees move apart as the layer grows. Matches the presentation: slides 30→20.
                if (sideSpreadStrength > 0.0001f && IsSideTrack(t.name))
                {
                    float spread = 1f + sideSpreadStrength * Mathf.Max(0f, s - 1f);
                    float vx = vanishPoint.x;
                    x = vx + (x - vx) * spread;
                    w *= spread;
                }

                float depth = Mathf.Max(minDepth, t.depth / s);
                float visH = 2f * depth * tanH;
                float visW = visH * aspect;

                float pl = t.pad[0], pr = t.pad[1], pt = t.pad[2], pb = t.pad[3];
                float wf = w * (1f + pl + pr), hf = h * (1f + pt + pb);
                float xf = x - pl * w, yf = y - pt * h;
                var tr = r.transform;
                float px = (xf + wf * 0.5f - 0.5f) * visW, py = -(yf + hf * 0.5f - 0.5f) * visH;

                // layer drag: the card follows a delayed copy of the head bob, stronger when closer.
                // Near pines: 100% of the bob, 0.04 s late. Mid (rocks, path): 50%. Far (moon, tower): 5%.
                // The camera itself still sways, so the far cards stay almost planted and the near ones
                // catch up a little later, like cardboard cutouts with a gap between them.
                if (layerLag && Application.isPlaying)
                {
                    float amp = DragAmp(depth);
                    if (amp > 0.0001f)
                    {
                        px += lagBob.x * amp;
                        py += lagBob.y * amp;
                    }
                }
                tr.localPosition = new Vector3(px, py, depth);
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
