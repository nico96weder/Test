using UnityEngine;

/// <summary>
/// Draws a short-lived tracer and an impact marker.
/// </summary>
public static class ShotEffect
{
    private const float TracerWidth = 0.05f;
    private const float TracerDuration = 0.12f;
    private const float ImpactSize = 0.25f;
    private const float ImpactDuration = 0.5f;

    private static Material material;

    public static void Show(Vector3 start, Vector3 end, Color tracerColor, Color impactColor)
    {
        DrawLine("Tracer", start, end, TracerWidth, tracerColor, TracerDuration);

        // A very short line with round caps is a dot that always faces the camera
        Vector3 impact = end + (start - end).normalized * ImpactSize;
        DrawLine("Impact", impact, impact + Vector3.up * 0.01f, ImpactSize, impactColor, ImpactDuration);
    }

    private static void DrawLine(string name, Vector3 from, Vector3 to, float width, Color color, float duration)
    {
        if (material == null)
            material = new Material(Shader.Find("Sprites/Default"));

        var line = new GameObject(name).AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.startColor = line.endColor = color;
        line.startWidth = line.endWidth = width;
        line.numCapVertices = 8;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        Object.Destroy(line.gameObject, duration);
    }
}
