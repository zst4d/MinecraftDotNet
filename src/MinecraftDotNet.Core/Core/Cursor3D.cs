namespace MinecraftDotNet.Core;

/// <summary>
/// Iterates all integer positions in a closed box, with X varying fastest,
/// then Y, then Z. Port of the Java 26.3 <c>net.minecraft.core.Cursor3D</c>.
/// </summary>
public class Cursor3D
{
    public const int TypeInside = 0;
    public const int TypeFace = 1;
    public const int TypeEdge = 2;
    public const int TypeCorner = 3;

    private readonly int _originX;
    private readonly int _originY;
    private readonly int _originZ;
    private readonly int _width;
    private readonly int _height;
    private readonly int _depth;
    private readonly int _end;
    private int _index;
    private int _x;
    private int _y;
    private int _z;

    public Cursor3D(int minX, int minY, int minZ, int maxX, int maxY, int maxZ)
    {
        _originX = minX;
        _originY = minY;
        _originZ = minZ;
        _width = unchecked(maxX - minX + 1);
        _height = unchecked(maxY - minY + 1);
        _depth = unchecked(maxZ - minZ + 1);
        _end = unchecked(_width * _height * _depth);
    }

    public bool Advance()
    {
        if (_index == _end)
        {
            return false;
        }

        _x = _index % _width;
        int slice = _index / _width;
        _y = slice % _height;
        _z = slice / _height;
        _index = unchecked(_index + 1);
        return true;
    }

    public int NextX() => unchecked(_originX + _x);

    public int NextY() => unchecked(_originY + _y);

    public int NextZ() => unchecked(_originZ + _z);

    public int GetNextType()
    {
        int type = 0;
        if (_x == 0 || _x == unchecked(_width - 1))
        {
            type++;
        }

        if (_y == 0 || _y == unchecked(_height - 1))
        {
            type++;
        }

        if (_z == 0 || _z == unchecked(_depth - 1))
        {
            type++;
        }

        return type;
    }
}
