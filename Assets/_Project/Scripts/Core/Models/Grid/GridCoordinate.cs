using System;
using UnityEngine;

namespace BlockParty.Core.Models.Grid
{
    /// <summary>
    /// 网格坐标结构
    /// </summary>
    [Serializable]
    public struct GridCoordinate : IEquatable<GridCoordinate>
    {
        public int X;
        public int Y;

        public GridCoordinate(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static GridCoordinate Zero => new(0, 0);
        
        public static GridCoordinate Up => new(0, 1);
        public static GridCoordinate Down => new(0, -1);
        public static GridCoordinate Left => new(-1, 0);
        public static GridCoordinate Right => new(1, 0);

        public static GridCoordinate operator +(GridCoordinate a, GridCoordinate b)
        {
            return new GridCoordinate(a.X + b.X, a.Y + b.Y);
        }

        public static GridCoordinate operator -(GridCoordinate a, GridCoordinate b)
        {
            return new GridCoordinate(a.X - b.X, a.Y - b.Y);
        }

        public static bool operator ==(GridCoordinate a, GridCoordinate b)
        {
            return a.X == b.X && a.Y == b.Y;
        }

        public static bool operator !=(GridCoordinate a, GridCoordinate b)
        {
            return !(a == b);
        }

        public static implicit operator Vector2Int(GridCoordinate coord)
        {
            return new Vector2Int(coord.X, coord.Y);
        }

        public static implicit operator GridCoordinate(Vector2Int v)
        {
            return new GridCoordinate(v.x, v.y);
        }

        public bool Equals(GridCoordinate other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is GridCoordinate other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(X, Y);
        }

        public override string ToString()
        {
            return $"({X}, {Y})";
        }
    }
}
