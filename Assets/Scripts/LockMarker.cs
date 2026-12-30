using UnityEngine;
using UnityEngine.UI;

namespace CubeRift
{
    // One screen-space reticle for the selected enemy, independent of HP and damage numbers.
    [DefaultExecutionOrder(504)]
    public sealed class LockMarker : Graphic
    {
        private RectTransform layer;
        private TargetLockController selection;
        private Camera view;
        private HeroAppearance hero;
        private Health tracked;
        private Transform torso;
        private float startTime;

        internal static void Create(Transform parent, TargetLockController controller)
        {
            var obj = new GameObject("LockMarker", typeof(RectTransform), typeof(CanvasRenderer));
            obj.transform.SetParent(parent, false);
            var marker = obj.AddComponent<LockMarker>();
            marker.layer = (RectTransform)parent;
            marker.selection = controller;
            if (controller != null) marker.hero = controller.GetComponent<HeroAppearance>();
            marker.raycastTarget = false;
            marker.rectTransform.sizeDelta = new Vector2(30, 30);
            marker.canvasRenderer.SetAlpha(0f);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            canvasRenderer.SetAlpha(0f);
        }

        private void LateUpdate()
        {
            var target = selection != null ? selection.Current : null;
            if (target == null || target.IsDead)
            {
                canvasRenderer.SetAlpha(0f);
                tracked = null;
                return;
            }
            if (target != tracked)
            {
                tracked = target;
                torso = target.transform.Find("VisualRoot/Torso");
                startTime = Time.time;
            }
            if (view == null) view = Camera.main;
            if (view == null) return;
            Vector3 point = torso != null ? torso.position : target.transform.TransformPoint(Vector3.up * 1.35f);
            Vector3 uv = view.WorldToViewportPoint(point);
            // At contact the hero can cover the opponent's chest. Slide toward
            // its head instead of drawing the reticle over our own helmet.
            Vector3 head = view.WorldToViewportPoint(selection.transform.position + Vector3.up * 2.48f);
            float overlap = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.035f, .1f, Mathf.Abs(head.x - uv.x)));
            if (head.z > 0f && head.z < uv.z && overlap > 0f)
            {
                float crown = hero != null ? hero.CrownEdge(view) : 0f;
                float clearance = Mathf.Max(head.y, crown) + .025f;
                float limit = crown > head.y ? 2.52f : 2.27f;
                float cap = view.WorldToViewportPoint(target.transform.TransformPoint(Vector3.up * limit)).y;
                uv.y = Mathf.Lerp(uv.y, Mathf.Max(uv.y, Mathf.Min(clearance,cap)), overlap);
            }
            bool visible = uv.z > 0 && uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y <= 1;
            canvasRenderer.SetAlpha(visible ? 1f : 0f);
            if (!visible) return;
            Vector2 size = layer.rect.size;
            rectTransform.anchoredPosition = new Vector2((uv.x - .5f) * size.x, (uv.y - .5f) * size.y);
            float settle = GameSettings.Current.ReducedFlashes ? 0f : Mathf.Clamp01(1f - (Time.time - startTime) * 6f);
            rectTransform.localScale = Vector3.one * (1f + .38f * settle * settle);
            EnemyTargetDisplay.ReserveOverlay(rectTransform);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            // Soft halo, dark keyline and white core remain readable on both fire and dark armour.
            Disk(mesh, 15, new Color32(99, 222, 255, 75), 0);
            Disk(mesh, 10, new Color32(9, 20, 32, 235), 215);
            Disk(mesh, 7, new Color32(255, 255, 255, 255), 255);
        }

        private static void Disk(VertexHelper mesh, float radius, Color32 tint, byte outer)
        {
            const int segments = 32;
            int center = mesh.currentVertCount;
            mesh.AddVert(Vector3.zero, tint, Vector2.zero);
            tint.a = outer;
            for (int i = 0; i < segments; ++i)
            {
                float angle = 2f * Mathf.PI * i / segments;
                mesh.AddVert(new Vector3(Mathf.Sin(angle), Mathf.Cos(angle)) * radius, tint, Vector2.zero);
            }
            for (int i = 0; i < segments; ++i)
                mesh.AddTriangle(center, center + 1 + i, center + 1 + (i + 1) % segments);
        }
    }
}
