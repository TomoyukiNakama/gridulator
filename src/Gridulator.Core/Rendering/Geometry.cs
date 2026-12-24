namespace Gridulator.Rendering;

/// <summary>A point in DIPs.</summary>
internal readonly struct GridPoint : IEquatable<GridPoint>
{
    /// <summary>Creates a point.</summary>
    public GridPoint(double x, double y)
    {
        X = x;
        Y = y;
    }

    /// <summary>X.</summary>
    public double X { get; }

    /// <summary>Y.</summary>
    public double Y { get; }

    /// <inheritdoc />
    public bool Equals(GridPoint other) => X.Equals(other.X) && Y.Equals(other.Y);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is GridPoint p && Equals(p);

    /// <inheritdoc />
    public override int GetHashCode() => X.GetHashCode() ^ (Y.GetHashCode() * 397);

    /// <summary>Equality.</summary>
    public static bool operator ==(GridPoint a, GridPoint b) => a.Equals(b);

    /// <summary>Inequality.</summary>
    public static bool operator !=(GridPoint a, GridPoint b) => !a.Equals(b);
}

/// <summary>A rectangle in DIPs.</summary>
internal readonly struct GridRect : IEquatable<GridRect>
{
    /// <summary>Creates a rectangle; negative sizes become zero.</summary>
    public GridRect(double x, double y, double width, double height)
    {
        X = x;
        Y = y;
        Width = Math.Max(0, width);
        Height = Math.Max(0, height);
    }

    /// <summary>Left.</summary>
    public double X { get; }

    /// <summary>Top.</summary>
    public double Y { get; }

    /// <summary>Width.</summary>
    public double Width { get; }

    /// <summary>Height.</summary>
    public double Height { get; }

    /// <summary>Right edge.</summary>
    public double Right => X + Width;

    /// <summary>Bottom edge.</summary>
    public double Bottom => Y + Height;

    /// <summary>True when the rectangle has no area.</summary>
    public bool IsEmpty => Width <= 0 || Height <= 0;

    /// <summary>True if the point is inside.</summary>
    public bool Contains(double x, double y) => x >= X && x < Right && y >= Y && y < Bottom;

    /// <summary>Shrinks by the given amounts on each side.</summary>
    public GridRect Deflate(double dx, double dy) => new(X + dx, Y + dy, Width - (2 * dx), Height - (2 * dy));

    /// <summary>The overlapping area.</summary>
    public GridRect Intersect(GridRect other)
    {
        var x = Math.Max(X, other.X);
        var y = Math.Max(Y, other.Y);
        return new GridRect(x, y, Math.Min(Right, other.Right) - x, Math.Min(Bottom, other.Bottom) - y);
    }

    /// <summary>True if the rectangles overlap.</summary>
    public bool IntersectsWith(GridRect other) => !Intersect(other).IsEmpty;

    /// <inheritdoc />
    public bool Equals(GridRect other) => X.Equals(other.X) && Y.Equals(other.Y) && Width.Equals(other.Width) && Height.Equals(other.Height);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is GridRect r && Equals(r);

    /// <inheritdoc />
    public override int GetHashCode() => X.GetHashCode() ^ (Y.GetHashCode() * 397) ^ (Width.GetHashCode() * 17) ^ Height.GetHashCode();

    /// <inheritdoc />
    public override string ToString() => FormattableString.Invariant($"{X},{Y},{Width},{Height}");

    /// <summary>Equality.</summary>
    public static bool operator ==(GridRect a, GridRect b) => a.Equals(b);

    /// <summary>Inequality.</summary>
    public static bool operator !=(GridRect a, GridRect b) => !a.Equals(b);
}
