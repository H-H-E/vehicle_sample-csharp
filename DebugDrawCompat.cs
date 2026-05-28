using Godot;

internal static class DebugDrawCompat
{
    private const string SingletonName = "DebugDraw3D";

    public static void DrawSphere(Vector3 position, float radius, Color color) =>
        Call("draw_sphere", position, radius, color);

    public static void DrawLine(Vector3 from, Vector3 to, Color color) =>
        Call("draw_line", from, to, color);

    public static void DrawLineHit(
        Vector3 from,
        Vector3 to,
        Vector3 hit,
        bool isHit,
        float hitSize,
        Color lineColor,
        Color hitColor) =>
        Call("draw_line_hit", from, to, hit, isHit, hitSize, lineColor, hitColor);

    public static void DrawArrowLine(Vector3 from, Vector3 to, Color color, float arrowSize, bool isAbsoluteSize) =>
        Call("draw_arrow_line", from, to, color, arrowSize, isAbsoluteSize);

    private static void Call(StringName method, params Variant[] args)
    {
        if (Engine.HasSingleton(SingletonName))
        {
            Engine.GetSingleton(SingletonName).Call(method, args);
        }
    }
}
