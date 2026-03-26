using UnityEngine;
using BlockParty.Core.Models.Grid;
using BlockParty.Core.Models.Block;
using BlockParty.Configuration;

namespace BlockParty.Core.AI
{
    /// <summary>
    /// 棋盘评估器 — El-Tetris 算法（Pierre Dellacherie 改进版）
    /// 6 特征加权评估，纯函数无副作用
    /// 参考：约能消除 100,000 行
    /// </summary>
    public static class GridEvaluator
    {
        // El-Tetris 权重
        private const float W_LANDING_HEIGHT      = -4.500158825082766f;
        private const float W_ERODED_CELLS         =  3.4181268101392694f;
        private const float W_ROW_TRANSITIONS      = -3.2178882868487753f;
        private const float W_COLUMN_TRANSITIONS   = -9.348695305445199f;
        private const float W_HOLES                = -7.899265427351652f;
        private const float W_WELL_SUMS            = -3.3855972247263626f;

        /// <summary>
        /// 为指定方块寻找最佳放置位置
        /// </summary>
        public static AIPlacement FindBestPlacement(GridModel grid, BlockInstance block)
        {
            int rotationStates = BlockConfig.GetRotationStates(block.ShapeId);
            return FindBestPlacementInternal(grid, block, 0, rotationStates - 1);
        }

        /// <summary>
        /// 限定旋转状态搜索最佳放置（旋转失败时用当前旋转重新评估）
        /// </summary>
        public static AIPlacement FindBestPlacementForRotation(GridModel grid, BlockInstance block, int rotation)
        {
            return FindBestPlacementInternal(grid, block, rotation, rotation);
        }

        private static AIPlacement FindBestPlacementInternal(GridModel grid, BlockInstance block, int rotMin, int rotMax)
        {
            var best = new AIPlacement
            {
                IsValid = false,
                Score = float.NegativeInfinity
            };

            int width = grid.Width;

            for (int rot = rotMin; rot <= rotMax; rot++)
            {
                var cells = BlockConfig.GetCells(block.ShapeId, rot);

                // 计算该旋转下方块的X范围
                int minCellX = int.MaxValue, maxCellX = int.MinValue;
                foreach (var c in cells)
                {
                    if (c.x < minCellX) minCellX = c.x;
                    if (c.x > maxCellX) maxCellX = c.x;
                }

                int xMin = -minCellX;
                int xMax = width - 1 - maxCellX;

                for (int x = xMin; x <= xMax; x++)
                {
                    int dropY = SimulateHardDrop(grid, block.ShapeId, rot, x);
                    if (dropY < 0) continue;

                    var worldCells = new Vector2Int[cells.Length];
                    for (int i = 0; i < cells.Length; i++)
                    {
                        worldCells[i] = new Vector2Int(x + cells[i].x, dropY + cells[i].y);
                    }

                    bool valid = true;
                    foreach (var wc in worldCells)
                    {
                        if (!grid.IsInBounds(wc.x, wc.y))
                        {
                            valid = false;
                            break;
                        }
                    }
                    if (!valid) continue;

                    float score = EvaluatePlacement(grid, worldCells, width);
                    if (score > best.Score)
                    {
                        best.Score = score;
                        best.TargetX = x;
                        best.TargetRotation = rot;
                        best.IsValid = true;
                    }
                }
            }

            return best;
        }

        /// <summary>
        /// 模拟硬降：计算方块在(centerX, rotation)的落地Y坐标
        /// </summary>
        private static int SimulateHardDrop(GridModel grid, string shapeId, int rotation, int centerX)
        {
            var cells = BlockConfig.GetCells(shapeId, rotation);
            int startY = grid.MaxHeight + 4;

            for (int y = startY; y >= 0; y--)
            {
                bool canPlace = true;
                foreach (var c in cells)
                {
                    int wx = centerX + c.x;
                    int wy = y + c.y;
                    if (!grid.IsInBounds(wx, wy) || grid.IsCellOccupied(wx, wy))
                    {
                        canPlace = false;
                        break;
                    }
                }

                if (!canPlace)
                {
                    if (y + 1 <= startY)
                    {
                        bool upperValid = true;
                        foreach (var c in cells)
                        {
                            int wx = centerX + c.x;
                            int wy = (y + 1) + c.y;
                            if (!grid.IsInBounds(wx, wy) || grid.IsCellOccupied(wx, wy))
                            {
                                upperValid = false;
                                break;
                            }
                        }
                        return upperValid ? y + 1 : -1;
                    }
                    return -1;
                }
            }

            return 0;
        }

        /// <summary>
        /// El-Tetris 6 特征评估
        /// </summary>
        private static float EvaluatePlacement(GridModel grid, Vector2Int[] newCells, int width)
        {
            int maxHeight = grid.MaxHeight;

            // --- 构建临时棋盘状态（bool 数组，只到需要的高度） ---
            // 计算新方块涉及的高度上限
            int boardHeight = maxHeight;
            foreach (var c in newCells)
            {
                if (c.y + 1 > boardHeight) boardHeight = c.y + 1;
            }
            boardHeight += 1; // 多留一行给 column transitions 边界

            // occupied[x, y] = 网格已有 + 新方块
            // 用 flat array 加速: index = x * boardHeight + y
            bool[] occupied = new bool[width * boardHeight];

            for (int x = 0; x < width; x++)
            {
                int baseIdx = x * boardHeight;
                for (int y = 0; y < Mathf.Min(maxHeight, boardHeight); y++)
                {
                    if (grid.IsCellOccupied(x, y))
                        occupied[baseIdx + y] = true;
                }
            }

            // 标记新方块
            foreach (var c in newCells)
            {
                occupied[c.x * boardHeight + c.y] = true;
            }

            // --- 特征 1: Landing Height ---
            // 方块落点的中心高度（所有 cell 的平均 Y）
            float landingHeight = 0f;
            foreach (var c in newCells)
            {
                landingHeight += c.y;
            }
            landingHeight /= newCells.Length;

            // --- 特征 2: Eroded Piece Cells ---
            // 先找消除行范围
            int minNewY = int.MaxValue, maxNewY = int.MinValue;
            foreach (var c in newCells)
            {
                if (c.y < minNewY) minNewY = c.y;
                if (c.y > maxNewY) maxNewY = c.y;
            }

            int rowsEliminated = 0;
            int pieceCellsEliminated = 0;
            for (int y = minNewY; y <= maxNewY; y++)
            {
                bool rowFull = true;
                for (int x = 0; x < width; x++)
                {
                    if (!occupied[x * boardHeight + y])
                    {
                        rowFull = false;
                        break;
                    }
                }
                if (rowFull)
                {
                    rowsEliminated++;
                    // 该方块在这一行贡献了多少格
                    foreach (var c in newCells)
                    {
                        if (c.y == y) pieceCellsEliminated++;
                    }
                }
            }
            float erodedCells = rowsEliminated * pieceCellsEliminated;

            // --- 特征 3: Row Transitions ---
            // 每行中 filled↔empty 的切换次数（左右边界视为 filled）
            int rowTransitions = 0;
            for (int y = 0; y < boardHeight - 1; y++)
            {
                // 左边界 → 第一列
                bool lastFilled = true; // 边界视为 filled
                for (int x = 0; x < width; x++)
                {
                    bool filled = occupied[x * boardHeight + y];
                    if (filled != lastFilled) rowTransitions++;
                    lastFilled = filled;
                }
                // 最后一列 → 右边界
                if (!lastFilled) rowTransitions++;
            }

            // --- 特征 4: Column Transitions ---
            // 每列中 filled↔empty 的切换次数（上下边界视为 filled）
            int columnTransitions = 0;
            for (int x = 0; x < width; x++)
            {
                int baseIdx = x * boardHeight;
                // 底部边界(filled) → 第一行
                bool lastFilled = true;
                for (int y = 0; y < boardHeight - 1; y++)
                {
                    bool filled = occupied[baseIdx + y];
                    if (filled != lastFilled) columnTransitions++;
                    lastFilled = filled;
                }
                // 顶行 → 上边界(empty): 如果顶行是 filled 则产生一次 transition
                // 注意：上边界视为 empty（空旷天空）
                if (lastFilled) columnTransitions++;
            }

            // --- 特征 5: Holes ---
            // 某列中上方有占据格、下方为空的格子数
            int holes = 0;
            for (int x = 0; x < width; x++)
            {
                int baseIdx = x * boardHeight;
                bool foundOccupied = false;
                for (int y = boardHeight - 2; y >= 0; y--)
                {
                    if (occupied[baseIdx + y])
                        foundOccupied = true;
                    else if (foundOccupied)
                        holes++;
                }
            }

            // --- 特征 6: Well Sums ---
            // 井：左右两侧都被填满（或是边界）的连续空格深度之和
            // well sum = sum of 1+2+...+depth for each well segment
            int wellSums = 0;
            for (int x = 0; x < width; x++)
            {
                int baseIdx = x * boardHeight;
                int wellDepth = 0;
                for (int y = boardHeight - 2; y >= 0; y--)
                {
                    bool cellEmpty = !occupied[baseIdx + y];
                    bool leftFilled = (x == 0) || occupied[(x - 1) * boardHeight + y];
                    bool rightFilled = (x == width - 1) || occupied[(x + 1) * boardHeight + y];

                    if (cellEmpty && leftFilled && rightFilled)
                    {
                        wellDepth++;
                        wellSums += wellDepth;
                    }
                    else
                    {
                        wellDepth = 0;
                    }
                }
            }

            // --- 加权求和 ---
            float score = W_LANDING_HEIGHT * landingHeight
                        + W_ERODED_CELLS * erodedCells
                        + W_ROW_TRANSITIONS * rowTransitions
                        + W_COLUMN_TRANSITIONS * columnTransitions
                        + W_HOLES * holes
                        + W_WELL_SUMS * wellSums;

            return score;
        }
    }
}
