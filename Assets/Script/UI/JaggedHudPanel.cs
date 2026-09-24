using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class JaggedHudPanel : MaskableGraphic
{
    private static readonly Vector2[] Shape =
    {
        new(0.025f,0f), new(0.95f,0f), new(1f,0.18f), new(0.965f,0.26f), new(0.995f,0.45f),
        new(0.973f,0.58f), new(1f,0.9f), new(0.94f,1f), new(0.045f,1f), new(0f,0.78f),
        new(0.035f,0.63f), new(0.008f,0.48f), new(0.03f,0.32f), new(0f,0.12f)
    };
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        mesh.AddVert(rect.center, color, new Vector2(0.5f, 0.5f));
        foreach (Vector2 point in Shape)
            mesh.AddVert(new Vector3(rect.xMin + point.x * rect.width, rect.yMin + point.y * rect.height), color, point);
        for (int i = 0; i < Shape.Length; i++) mesh.AddTriangle(0, i + 1, (i + 1) % Shape.Length + 1);
    }
}
