namespace ResolutionSwitcher.Display;

public sealed record DisplayMode(int Width, int Height, int RefreshRate)
{
    public string Label => $"{Width} × {Height}，{RefreshRate} Hz";
}
