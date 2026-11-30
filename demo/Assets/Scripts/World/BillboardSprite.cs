using UnityEngine;

namespace Karkas.World
{
    public enum BillboardMode
    {
        None = 0,
        YawOnly = 1,
        Full = 2
    }

    /// <summary>
    /// 2D-спрайт в трёхмерном мире: смотрит на камеру и рисуется ближе/дальше по сортировке.
    /// Так можно потом просто подменить спрайт ART_* на рисунок Даны.
    /// </summary>
    [ExecuteAlways]
    public class BillboardSprite : MonoBehaviour
    {
        [SerializeField] BillboardMode mode = BillboardMode.YawOnly;
        [SerializeField] int sortBias;
        [SerializeField] SpriteRenderer[] renderers;

        public void Configure(BillboardMode newMode, int bias)
        {
            mode = newMode;
            sortBias = bias;
            Cache();
        }

        void OnEnable()
        {
            Cache();
        }

        void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null)
                return;

            if (mode == BillboardMode.YawOnly)
            {
                Vector3 target = cam.transform.position;
                target.y = transform.position.y;
                if ((target - transform.position).sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.LookRotation(transform.position - target, Vector3.up);
            }
            else if (mode == BillboardMode.Full)
            {
                transform.rotation = cam.transform.rotation;
            }

            if (renderers == null || renderers.Length == 0)
                Cache();
            if (renderers == null)
                return;

            float dist = Vector3.Distance(cam.transform.position, transform.position);
            int order = sortBias + Mathf.Clamp(8000 - Mathf.RoundToInt(dist * 20f), 0, 8000);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                    renderers[i].sortingOrder = order;
            }
        }

        void Cache()
        {
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
        }
    }
}
