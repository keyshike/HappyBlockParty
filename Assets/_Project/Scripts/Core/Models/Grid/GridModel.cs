using System.Collections.Generic;
using UnityEngine;
using BlockParty.Configuration;
using BlockParty.Infrastructure.Utils;

namespace BlockParty.Core.Models.Grid
{
    /// <summary>
    /// 网格数据模型
    /// 管理网格数据，支持 per-cell 耐久度
    /// </summary>
    public class GridModel
    {
        private readonly int _width;
        private readonly int _height;
        
        // 网格状态：是否被占据
        private readonly CellState[,] _grid;
        
        // 单元格颜色（用于渲染）
        private readonly Color[,] _cellColors;
        
        // 单元格耐久度（消除次数，0=无方块，1=普通，2+=需多次消除）
        private readonly int[,] _durability;
        
        // 单元格形状ID（用于渲染时选择对应皮肤，纯视觉，不影响游戏逻辑）
        private readonly string[,] _cellShapeIds;
        
        // 当前最高堆叠高度
        private int _maxHeight;

        /// <summary>
        /// 网格宽度
        /// </summary>
        public int Width => _width;

        /// <summary>
        /// 网格高度
        /// </summary>
        public int Height => _height;

        /// <summary>
        /// 当前最高堆叠高度
        /// </summary>
        public int MaxHeight => _maxHeight;

        public GridModel(int width, int height)
        {
            _width = width;
            _height = height;
            _grid = new CellState[width, height];
            _cellColors = new Color[width, height];
            _durability = new int[width, height];
            _cellShapeIds = new string[width, height];
            _maxHeight = 0;

            // 初始化所有单元格为空
            Clear();
        }

        public GridModel(GridConfig config) : this(config.Width, config.Height)
        {
        }

        #region 单元格查询

        /// <summary>
        /// 检查坐标是否在网格范围内
        /// </summary>
        public bool IsInBounds(int x, int y)
        {
            return x >= 0 && x < _width && y >= 0 && y < _height;
        }

        /// <summary>
        /// 检查坐标是否在网格范围内
        /// </summary>
        public bool IsInBounds(Vector2Int pos)
        {
            return IsInBounds(pos.x, pos.y);
        }

        /// <summary>
        /// 检查单元格是否被占据
        /// </summary>
        public bool IsCellOccupied(int x, int y)
        {
            if (!IsInBounds(x, y)) return true; // 超出边界视为被占据
            return _grid[x, y] == CellState.Occupied;
        }

        /// <summary>
        /// 检查单元格是否被占据
        /// </summary>
        public bool IsCellOccupied(Vector2Int pos)
        {
            return IsCellOccupied(pos.x, pos.y);
        }

        /// <summary>
        /// 检查单元格是否空闲
        /// </summary>
        public bool IsCellEmpty(int x, int y)
        {
            if (!IsInBounds(x, y)) return false;
            return _grid[x, y] == CellState.Empty;
        }

        /// <summary>
        /// 获取单元格状态
        /// </summary>
        public CellState GetCellState(int x, int y)
        {
            if (!IsInBounds(x, y)) return CellState.Occupied;
            return _grid[x, y];
        }

        /// <summary>
        /// 获取单元格颜色
        /// </summary>
        public Color GetCellColor(int x, int y)
        {
            if (!IsInBounds(x, y)) return Color.clear;
            return _cellColors[x, y];
        }

        /// <summary>
        /// 获取单元格耐久度（0=空，1=普通，2+=需多次消除）
        /// </summary>
        public int GetCellDurability(int x, int y)
        {
            if (!IsInBounds(x, y)) return 0;
            return _durability[x, y];
        }

        /// <summary>
        /// 获取单元格的形状ID（用于选择对应皮肤渲染）
        /// </summary>
        public string GetCellShapeId(int x, int y)
        {
            if (!IsInBounds(x, y)) return null;
            return _cellShapeIds[x, y];
        }

        #endregion

        #region 单元格操作

        /// <summary>
        /// 锁定单元格（方块落地时调用）
        /// </summary>
        /// <param name="durability">耐久度，1=普通，2+=需多次消除</param>
        /// <param name="shapeId">方块形状ID，用于渲染皮肤选择</param>
        public void LockCell(int x, int y, Color color, int durability = 1, string shapeId = null)
        {
            if (!IsInBounds(x, y)) return;
            
            _grid[x, y] = CellState.Occupied;
            _cellColors[x, y] = color;
            _durability[x, y] = durability;
            _cellShapeIds[x, y] = shapeId;
            
            // 更新最高高度
            if (y + 1 > _maxHeight)
            {
                _maxHeight = y + 1;
            }
        }

        /// <summary>
        /// 锁定多个单元格
        /// </summary>
        /// <param name="durability">耐久度，1=普通，2+=需多次消除</param>
        /// <param name="shapeId">方块形状ID，用于渲染皮肤选择</param>
        public void LockCells(Vector2Int[] cells, Color color, int durability = 1, string shapeId = null)
        {
            foreach (var cell in cells)
            {
                LockCell(cell.x, cell.y, color, durability, shapeId);
            }
        }

        /// <summary>
        /// 清空单元格
        /// </summary>
        public void ClearCell(int x, int y)
        {
            if (!IsInBounds(x, y)) return;
            
            _grid[x, y] = CellState.Empty;
            _cellColors[x, y] = Color.clear;
            _durability[x, y] = 0;
            _cellShapeIds[x, y] = null;
        }

        /// <summary>
        /// 重新计算最高高度（外部批量 ClearCell 后调用）
        /// </summary>
        public void RecalculateMaxHeight()
        {
            UpdateMaxHeight();
        }

        /// <summary>
        /// 清空整个网格
        /// </summary>
        public void Clear()
        {
            for (int x = 0; x < _width; x++)
            {
                for (int y = 0; y < _height; y++)
                {
                    _grid[x, y] = CellState.Empty;
                    _cellColors[x, y] = Color.clear;
                    _durability[x, y] = 0;
                    _cellShapeIds[x, y] = null;
                }
            }
            _maxHeight = 0;
        }

        #endregion

        #region 行操作

        /// <summary>
        /// 检查指定行是否已满
        /// </summary>
        public bool IsRowFull(int row)
        {
            if (row < 0 || row >= _height) return false;
            
            for (int x = 0; x < _width; x++)
            {
                if (_grid[x, row] != CellState.Occupied)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 检查指定行是否为空
        /// </summary>
        public bool IsRowEmpty(int row)
        {
            if (row < 0 || row >= _height) return true;
            
            for (int x = 0; x < _width; x++)
            {
                if (_grid[x, row] == CellState.Occupied)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 获取所有满行的索引
        /// </summary>
        public int[] GetFullRows()
        {
            var fullRows = new List<int>();
            
            // 只检查到当前最高高度
            for (int y = 0; y < _maxHeight; y++)
            {
                if (IsRowFull(y))
                {
                    fullRows.Add(y);
                }
            }
            
            return fullRows.ToArray();
        }

        /// <summary>
        /// 获取指定范围内的满行
        /// </summary>
        public int[] GetFullRowsInRange(int minRow, int maxRow)
        {
            var fullRows = new List<int>();
            
            minRow = Mathf.Max(0, minRow);
            maxRow = Mathf.Min(_maxHeight - 1, maxRow);
            
            for (int y = minRow; y <= maxRow; y++)
            {
                if (IsRowFull(y))
                {
                    fullRows.Add(y);
                }
            }
            
            return fullRows.ToArray();
        }

        /// <summary>
        /// 清除指定行并下移上方行
        /// </summary>
        public void ClearRow(int row)
        {
            if (row < 0 || row >= _height) return;
            
            // 将上方所有行下移一格
            for (int y = row; y < _maxHeight - 1; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    _grid[x, y] = _grid[x, y + 1];
                    _cellColors[x, y] = _cellColors[x, y + 1];
                    _durability[x, y] = _durability[x, y + 1];
                    _cellShapeIds[x, y] = _cellShapeIds[x, y + 1];
                }
            }
            
            // 清空最顶行
            for (int x = 0; x < _width; x++)
            {
                _grid[x, _maxHeight - 1] = CellState.Empty;
                _cellColors[x, _maxHeight - 1] = Color.clear;
                _durability[x, _maxHeight - 1] = 0;
                _cellShapeIds[x, _maxHeight - 1] = null;
            }
            
            // 更新最高高度
            UpdateMaxHeight();
        }

        /// <summary>
        /// 清除多行（从上往下依次清除，避免索引偏移问题）
        /// </summary>
        public void ClearRows(int[] rows)
        {
            if (rows == null || rows.Length == 0) return;
            
            // 升序排列
            System.Array.Sort(rows);
            
            // 从上往下清除：高行先清除，不影响低行的索引
            for (int i = rows.Length - 1; i >= 0; i--)
            {
                ClearRow(rows[i]);
            }
        }

        /// <summary>
        /// 耐久感知的行消除处理
        /// 对满行中每个格子的耐久减1，耐久归零的格子被清除
        /// 整行全部清空后坍塌（上方行下移）
        /// </summary>
        /// <param name="fullRows">满行索引数组（升序）</param>
        /// <returns>实际坍塌的行索引数组（坍塌前的世界行号，升序）</returns>
        public int[] ProcessFullRowsWithDurability(int[] fullRows)
        {
            if (fullRows == null || fullRows.Length == 0) return System.Array.Empty<int>();

            // 第一步：对每个满行中的每个格子减少1点耐久
            foreach (int row in fullRows)
            {
                if (row < 0 || row >= _height) continue;
                
                for (int x = 0; x < _width; x++)
                {
                    if (_grid[x, row] == CellState.Occupied)
                    {
                        _durability[x, row]--;
                        if (_durability[x, row] <= 0)
                        {
                            // 耐久归零，清除该格子
                            _grid[x, row] = CellState.Empty;
                            _cellColors[x, row] = Color.clear;
                            _durability[x, row] = 0;
                            _cellShapeIds[x, row] = null;
                        }
                    }
                }
            }

            // 第二步：找出处理后完全变空的行，坍塌它们
            var rowsToCollapse = new List<int>();
            foreach (int row in fullRows)
            {
                if (row < 0 || row >= _height) continue;
                if (IsRowEmpty(row))
                {
                    rowsToCollapse.Add(row);
                }
            }

            // 第三步：从高到低坍塌空行
            if (rowsToCollapse.Count > 0)
            {
                rowsToCollapse.Sort();
                for (int i = rowsToCollapse.Count - 1; i >= 0; i--)
                {
                    CollapseRow(rowsToCollapse[i]);
                }
            }

            UpdateMaxHeight();
            return rowsToCollapse.ToArray();
        }

        /// <summary>
        /// 坍塌一行（将上方行下移，不清除格子内容，仅做位移）
        /// </summary>
        private void CollapseRow(int row)
        {
            if (row < 0 || row >= _height) return;
            
            for (int y = row; y < _maxHeight - 1; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    _grid[x, y] = _grid[x, y + 1];
                    _cellColors[x, y] = _cellColors[x, y + 1];
                    _durability[x, y] = _durability[x, y + 1];
                    _cellShapeIds[x, y] = _cellShapeIds[x, y + 1];
                }
            }
            
            // 清空最顶行
            if (_maxHeight > 0)
            {
                for (int x = 0; x < _width; x++)
                {
                    _grid[x, _maxHeight - 1] = CellState.Empty;
                    _cellColors[x, _maxHeight - 1] = Color.clear;
                    _durability[x, _maxHeight - 1] = 0;
                    _cellShapeIds[x, _maxHeight - 1] = null;
                }
            }
        }

        /// <summary>
        /// 更新最高高度
        /// </summary>
        private void UpdateMaxHeight()
        {
            _maxHeight = 0;
            for (int y = _height - 1; y >= 0; y--)
            {
                for (int x = 0; x < _width; x++)
                {
                    if (_grid[x, y] == CellState.Occupied)
                    {
                        _maxHeight = y + 1;
                        return;
                    }
                }
            }
        }

        #endregion

        #region 列操作

        /// <summary>
        /// 清除指定列的所有单元格
        /// </summary>
        public void ClearColumn(int column)
        {
            if (column < 0 || column >= _width) return;
            
            for (int y = 0; y < _height; y++)
            {
                _grid[column, y] = CellState.Empty;
                _cellColors[column, y] = Color.clear;
                _durability[column, y] = 0;
                _cellShapeIds[column, y] = null;
            }
            
            UpdateMaxHeight();
        }

        /// <summary>
        /// 清除指定列的指定范围
        /// </summary>
        public void ClearColumnRange(int column, int startRow, int count)
        {
            if (column < 0 || column >= _width) return;
            
            for (int i = 0; i < count; i++)
            {
                int y = startRow + i;
                if (y >= 0 && y < _height)
                {
                    _grid[column, y] = CellState.Empty;
                    _cellColors[column, y] = Color.clear;
                    _durability[column, y] = 0;
                    _cellShapeIds[column, y] = null;
                }
            }
            
            UpdateMaxHeight();
        }

        #endregion

        #region 区域操作

        /// <summary>
        /// 清除指定区域（用于炸弹效果）
        /// radius 表示清除区域的边长：radius=2 → 2x2, radius=3 → 3x3
        /// </summary>
        public int ClearArea(int centerX, int centerY, int radius)
        {
            int clearedCount = 0;
            int startX = centerX - (radius - 1) / 2;
            int startY = centerY - (radius - 1) / 2;
            
            for (int x = startX; x < startX + radius; x++)
            {
                for (int y = startY; y < startY + radius; y++)
                {
                    if (IsInBounds(x, y) && _grid[x, y] == CellState.Occupied)
                    {
                        ClearCell(x, y);
                        clearedCount++;
                    }
                }
            }
            
            UpdateMaxHeight();
            return clearedCount;
        }

        #endregion

        #region 碰撞检测

        /// <summary>
        /// 检查方块是否可以放置在指定位置
        /// </summary>
        public bool CanPlace(Vector2Int[] cells)
        {
            foreach (var cell in cells)
            {
                if (!IsInBounds(cell.x, cell.y))
                {
                    return false;
                }
                if (_grid[cell.x, cell.y] == CellState.Occupied)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 检查方块移动后是否有效
        /// </summary>
        public bool CanMove(Vector2Int[] currentCells, Vector2Int offset)
        {
            foreach (var cell in currentCells)
            {
                var newPos = cell + offset;
                if (!IsInBounds(newPos.x, newPos.y))
                {
                    return false;
                }
                if (_grid[newPos.x, newPos.y] == CellState.Occupied)
                {
                    return false;
                }
            }
            return true;
        }

        #endregion

        #region 垃圾行与辅助

        /// <summary>
        /// 在底部生成垃圾行（现有内容上移）
        /// </summary>
        /// <param name="rowCount">垃圾行数量</param>
        /// <param name="holesPerRow">每行空洞数量</param>
        /// <param name="durability">垃圾格子耐久度</param>
        public void AddGarbageRows(int rowCount, int holesPerRow, int durability = 1)
        {
            var garbageColor = new Color(0.4f, 0.4f, 0.4f, 1f);

            // 先将现有内容上移 rowCount 行
            for (int y = _maxHeight + rowCount - 1; y >= rowCount; y--)
            {
                int srcY = y - rowCount;
                if (srcY < 0 || y >= _height) continue;

                for (int x = 0; x < _width; x++)
                {
                    _grid[x, y] = _grid[x, srcY];
                    _cellColors[x, y] = _cellColors[x, srcY];
                    _durability[x, y] = _durability[x, srcY];
                    _cellShapeIds[x, y] = _cellShapeIds[x, srcY];
                }
            }

            // 在底部生成垃圾行
            for (int r = 0; r < rowCount; r++)
            {
                if (r >= _height) break;

                // 先填满整行
                for (int x = 0; x < _width; x++)
                {
                    _grid[x, r] = CellState.Occupied;
                    _cellColors[x, r] = garbageColor;
                    _durability[x, r] = durability;
                    _cellShapeIds[x, r] = "Garbage";
                }

                // 随机挖空洞
                var holes = new System.Collections.Generic.HashSet<int>();
                int safety = 0;
                while (holes.Count < holesPerRow && safety < 100)
                {
                    holes.Add(Random.Range(0, _width));
                    safety++;
                }

                foreach (int hx in holes)
                {
                    _grid[hx, r] = CellState.Empty;
                    _cellColors[hx, r] = Color.clear;
                    _durability[hx, r] = 0;
                    _cellShapeIds[hx, r] = null;
                }
            }

            // 更新最高高度
            _maxHeight = Mathf.Min(_maxHeight + rowCount, _height);
        }

        /// <summary>
        /// 获取指定列中已占据的格子数（用于选择最满的列清除）
        /// </summary>
        public int GetColumnOccupiedCount(int column)
        {
            if (column < 0 || column >= _width) return 0;
            int count = 0;
            for (int y = 0; y < _maxHeight; y++)
            {
                if (_grid[column, y] == CellState.Occupied)
                    count++;
            }
            return count;
        }

        #endregion

        #region 调试

        /// <summary>
        /// 打印网格状态（调试用）
        /// </summary>
        public void DebugPrint(int maxRows = 20)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"=== Grid ({_width}x{_height}), MaxHeight: {_maxHeight} ===");
            
            int startRow = Mathf.Max(0, _maxHeight - maxRows);
            for (int y = _maxHeight - 1; y >= startRow; y--)
            {
                sb.Append($"{y:D3}|");
                for (int x = 0; x < _width; x++)
                {
                    sb.Append(_grid[x, y] == CellState.Occupied ? "■" : "·");
                }
                sb.AppendLine("|");
            }
            
            Debug.Log(sb.ToString());
        }

        #endregion
    }
}
