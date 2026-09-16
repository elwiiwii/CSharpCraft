using Microsoft.Xna.Framework;

namespace CSharpCraft.MenuShared;

internal record MenuButtonDef(
    MenuSpritePair Icon,
    int DestX,
    int DestY,
    string Label = "",
    int LabelX = 0,
    int LabelY = 0,
    int LabelCol = 17,
    bool IsEnabled = true,
    Action? Action = null)
{
    internal IReadOnlyList<string> Lines { get; } =
        Label.Length == 0 ? [] : Label.Split('\n');

    internal IReadOnlyList<Vector2> HullVertices { get; } =
        ComputeHull(Icon, DestX, DestY, Label, LabelX, LabelY);

    private static Vector2[] ComputeHull(MenuSpritePair icon, int destX, int destY,
        string label, int labelX, int labelY)
    {
        Vector2[] spriteCorners = MenuButtonGeometry.GetRectCorners(destX, destY, icon.Width, icon.Height);

        var labelBounds = MenuButtonGeometry.GetLabelBounds(label, labelX, labelY, MenuPalette.LabelLineSpacing);
        if (labelBounds is null)
            return MenuButtonGeometry.ConvexHull(spriteCorners.AsSpan());

        Vector2[] labelCorners = MenuButtonGeometry.GetRectCorners(
            labelBounds.Value.X, labelBounds.Value.Y,
            labelBounds.Value.W, labelBounds.Value.H);

        Vector2[] allPoints = [.. spriteCorners, .. labelCorners];

        return MenuButtonGeometry.ConvexHull(allPoints.AsSpan());
    }
}
