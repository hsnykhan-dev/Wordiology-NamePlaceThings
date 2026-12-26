using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("UI/Effects/Gradient Horizontal")]
public class UIGradientHorizontal : BaseMeshEffect
{
    [SerializeField] private Color leftColor = Color.white;
    [SerializeField] private Color rightColor = Color.black;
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
        float leftX = 0f;
        float rightX = 0f;

        for (int i = 0; i < count; i++)
        {
            vh.PopulateUIVertex(ref vertex, i);
            
            if (i == 0)
            {
                leftX = rightX = vertex.position.x;
            }
            else
            {
                if (vertex.position.x > rightX)
                    rightX = vertex.position.x;
                else if (vertex.position.x < leftX)
                    leftX = vertex.position.x;
            }
        }

        float width = rightX - leftX;
        
        for (int i = 0; i < count; i++)
        {
            vh.PopulateUIVertex(ref vertex, i);

            float normalizedX = (vertex.position.x - leftX) / width;
            normalizedX += offset;
            normalizedX = Mathf.Clamp01(normalizedX);

            Color color = Color.Lerp(leftColor, rightColor, normalizedX);

            if (useGraphicAlpha)
            {
                color.a *= vertex.color.a;
            }

            vertex.color = color;
            vh.SetUIVertex(vertex, i);
        }
    }
}
