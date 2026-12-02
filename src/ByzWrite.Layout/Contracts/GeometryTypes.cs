namespace ByzWrite.Layout.Contracts;

/// <summary>
/// Point in typographic points (1 pt = 1/72 inch).
/// </summary>
public readonly record struct PointPt(double X, double Y)
{
    public static PointPt Zero { get; } = new(0.0, 0.0);
}

public readonly record struct SizePt(double Width, double Height)
{
    public static SizePt Empty { get; } = new(0.0, 0.0);
}

public readonly record struct RectPt(double X, double Y, double Width, double Height)
{
    public double Left => X;

    public double Top => Y;

    public double Right => X + Width;

    public double Bottom => Y + Height;

    public bool Contains(PointPt point)
        => point.X >= Left && point.X <= Right && point.Y >= Top && point.Y <= Bottom;
}
