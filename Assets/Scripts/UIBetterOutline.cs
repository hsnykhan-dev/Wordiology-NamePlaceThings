using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

[AddComponentMenu("UI/Effects/Better Outline")]
public class UIBetterOutline : BaseMeshEffect
{
    [SerializeField] private Color outlineColor = Color.white;
    [SerializeField][Range(0f, 10f)] private float outlineWidth = 2f;
    [SerializeField] private bool useGraphicAlpha = true;

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || outlineWidth <= 0)
            return;

        List<UIVertex> verts = new List<UIVertex>();
        vh.GetUIVertexStream(verts);

        int start = 0;
        int count = verts.Count;
        
        ApplyShadow(verts, outlineColor, start, verts.Count, outlineWidth, outlineWidth);
        ApplyShadow(verts, outlineColor, start, verts.Count, outlineWidth, -outlineWidth);
        ApplyShadow(verts, outlineColor, start, verts.Count, -outlineWidth, outlineWidth);
        ApplyShadow(verts, outlineColor, start, verts.Count, -outlineWidth, -outlineWidth);

        vh.Clear();
        vh.AddUIVertexTriangleStream(verts);
    }

    private void ApplyShadow(List<UIVertex> verts, Color color, int start, int end, float x, float y)
    {
        UIVertex vt;
        int neededCapacity = verts.Count + end - start;
        if (verts.Capacity < neededCapacity)
            verts.Capacity = neededCapacity;

        for (int i = start; i < end; ++i)
        {
            vt = verts[i];
            Vector3 v = vt.position;
            v.x += x;
            v.y += y;
            vt.position = v;
            Color newColor = color;
            if (useGraphicAlpha)
                newColor.a = color.a * verts[i].color.a;
            vt.color = newColor;
            verts.Add(vt);
        }
    }
}
