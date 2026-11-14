using UnityEngine;
using UnityEngine.UI;

namespace Rimshot
{
    internal sealed class RhythmNoteShape : MaskableGraphic
    {
        private int sides = 32;
        private bool outline;

        internal void Configure(int edgeCount, bool drawOutline)
        {
            if (sides == edgeCount && outline == drawOutline) return;
            sides = edgeCount;
            outline = drawOutline;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f;
            var rotation = sides == 4 ? 45f : 90f;
            for (var i = 0; i < sides; i++)
            {
                var angle = (rotation + 360f * i / sides) * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(direction * radius, color, Vector2.zero);
                mesh.AddVert(outline ? direction * (radius - 3.5f) : Vector2.zero, color, Vector2.zero);
                var a = i * 2;
                var b = ((i + 1) % sides) * 2;
                mesh.AddTriangle(a, b, a + 1);
                if (outline) mesh.AddTriangle(b, b + 1, a + 1);
            }
        }
    }
}
