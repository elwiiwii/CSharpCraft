using PSharp8.Graphics;

namespace CSharpCraft.MenuShared;

internal sealed record TextInputStyle(
    int X,
    int Y,
    int Width,
    int Height,
    string Title = "",
    char Placeholder = '_',
    int CellSpacing = 4,
    PicoColor Fill = PicoColor._17DarkerBlue,
    PicoColor Border = PicoColor._01DarkBlue,
    PicoColor Text = PicoColor._07White,
    PicoColor Muted = PicoColor._06LightGrey);
