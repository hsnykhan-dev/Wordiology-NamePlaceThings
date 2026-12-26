using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("UI/Effects/Gradient")]
public class UIGradient : BaseMeshEffect
{
    [SerializeField] private Color topColor = Color.white;
    [SerializeField] private Color bottomColor = Color.black;
    [SerializeField] private bool useGraphicAlpha = true;
    [SerializeField][Range(-1f, 1f)] private float offset = 0f;

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive())
            return;

        int count = vh.currentVertCount;
        if (count == 0)
            return;

        UIVertex vertex = new UIVertex();
        float bottomY = 0f;
        float topY = 0f;

        for (int i = 0; i < count; i++)
        {
            vh.PopulateUIVertex(ref vertex, i);
            
            if (i == 0)
            {
                bottomY = topY = vertex.position.y;
            }
            else
            {
                if (vertex.position.y > topY)
                    topY = vertex.position.y;
                else if (vertex.position.y < bottomY)
                    bottomY = vertex.position.y;
            }
        }

        float height = topY - bottomY;
        
        for (int i = 0; i < count; i++)
        {
            vh.PopulateUIVertex(ref vertex, i);

            float normalizedY = (vertex.position.y - bottomY) / height;
            normalizedY += offset;
            normalizedY = Mathf.Clamp01(normalizedY);

            Color color = Color.Lerp(bottomColor, topColor, normalizedY);

            if (useGraphicAlpha)
            {
                color.a *= vertex.color.a;
            }

            vertex.color = color;
            vh.SetUIVertex(vertex, i);
        }
    }
}
