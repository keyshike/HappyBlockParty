using System.Collections.Generic;
using UnityEngine;
using BlockParty.Configuration;
using BlockParty.Infrastructure.Utils;

namespace BlockParty.Core.Models.Block
{
    /// <summary>
    /// 方块工厂
    /// 实现7-Bag随机算法生成方块
    /// </summary>
    public class BlockFactory
    {
        // 7-Bag算法的袋子
        private readonly Queue<string> _bag = new();
        
        // 预览队列（显示接下来的方块）
        private readonly Queue<string> _previewQueue = new();
        
        // 预览数量
        private readonly int _previewCount;

        // 网格配置
        private readonly int _gridWidth;
        private readonly int _spawnOffsetY;

        /// <summary>
        /// 预览队列中的方块
        /// </summary>
        public string[] PreviewShapes
        {
            get
            {
                var preview = new List<string>(_previewQueue);
                return preview.ToArray();
            }
        }

        public BlockFactory(int gridWidth, int spawnOffsetY, int previewCount = 3)
        {
            _gridWidth = gridWidth;
            _spawnOffsetY = spawnOffsetY;
            _previewCount = previewCount;
            
            // 初始化预览队列
            FillPreviewQueue();
        }

        public BlockFactory(GridConfig gridConfig, BlockGenerationConfig blockConfig, int previewCount = 3)
            : this(gridConfig.Width, blockConfig.SpawnOffsetY, previewCount)
        {
        }

        /// <summary>
        /// 创建下一个方块
        /// </summary>
        /// <param name="spawnY">生成的Y坐标（可视区域顶部）</param>
        public BlockInstance CreateNext(int spawnY)
        {
            // 从预览队列取出一个
            var shapeId = _previewQueue.Dequeue();
            
            // 补充预览队列
            _previewQueue.Enqueue(GetNextFromBag());
            
            // 计算生成位置
            var spawnPosition = CalculateSpawnPosition(shapeId, spawnY);
            
            return new BlockInstance(shapeId, spawnPosition);
        }

        /// <summary>
        /// 创建指定形状的方块（用于弹幕触发等特殊情况）
        /// </summary>
        public BlockInstance CreateSpecific(string shapeId, int spawnY)
        {
            var spawnPosition = CalculateSpawnPosition(shapeId, spawnY);
            return new BlockInstance(shapeId, spawnPosition);
        }

        /// <summary>
        /// 创建带耐久度的指定形状方块（用于互动效果生成消方块）
        /// </summary>
        public BlockInstance CreateWithDurability(string shapeId, int spawnY, int durability)
        {
            var spawnPosition = CalculateSpawnPosition(shapeId, spawnY);
            return new BlockInstance(shapeId, spawnPosition) { Durability = durability };
        }

        /// <summary>
        /// 计算方块生成位置
        /// </summary>
        private Vector2Int CalculateSpawnPosition(string shapeId, int baseY)
        {
            // X轴：根据方块宽度随机选择
            int spawnX = CalculateSpawnX(shapeId);
            
            // Y轴：可视区域顶部 + 偏移
            int spawnY = baseY + _spawnOffsetY;
            
            return new Vector2Int(spawnX, spawnY);
        }

        /// <summary>
        /// 根据方块形状计算X生成位置
        /// 确保方块完整在网格内
        /// 注意：方块单元格坐标是相对中心的偏移，如T型有(-1,0),(0,0),(1,0),(0,1)
        /// 所以中心X最小值需考虑最左偏移，最大值需考虑最右偏移
        /// </summary>
        private int CalculateSpawnX(string shapeId)
        {
            // 根据方块形状确定中心X的合法范围
            // I型: 单元格x偏移 -1,0,1,2 → 中心X范围 [1, gridWidth-3]
            // O型: 单元格x偏移 0,1      → 中心X范围 [0, gridWidth-2]
            // 其他: 单元格x偏移 -1,0,1   → 中心X范围 [1, gridWidth-2]
            int minX, maxX;
            switch (shapeId)
            {
                case "I":
                    minX = 1;
                    maxX = _gridWidth - 3; // 最右单元格在 center+2, 需 center+2 < gridWidth
                    break;
                case "O":
                    minX = 0;
                    maxX = _gridWidth - 2; // 最右单元格在 center+1
                    break;
                default:
                    minX = 1;              // 最左单元格在 center-1, 需 center-1 >= 0
                    maxX = _gridWidth - 2; // 最右单元格在 center+1
                    break;
            }

            int x = Random.Range(minX, maxX + 1);
            return x;
        }

        /// <summary>
        /// 从袋子中获取下一个形状
        /// </summary>
        private string GetNextFromBag()
        {
            if (_bag.Count == 0)
            {
                RefillBag();
            }
            return _bag.Dequeue();
        }

        /// <summary>
        /// 重新填充袋子（7-Bag算法核心）
        /// </summary>
        private void RefillBag()
        {
            // 复制所有7种形状
            var shapes = new string[BlockConfig.AllShapeIds.Length];
            BlockConfig.AllShapeIds.CopyTo(shapes, 0);
            
            // 随机打乱
            MathUtils.Shuffle(shapes);
            
            // 加入袋子
            foreach (var shape in shapes)
            {
                _bag.Enqueue(shape);
            }
        }

        /// <summary>
        /// 填充预览队列
        /// </summary>
        private void FillPreviewQueue()
        {
            while (_previewQueue.Count < _previewCount)
            {
                _previewQueue.Enqueue(GetNextFromBag());
            }
        }

        /// <summary>
        /// 重置工厂（新游戏开始时调用）
        /// </summary>
        public void Reset()
        {
            _bag.Clear();
            _previewQueue.Clear();
            FillPreviewQueue();
        }

        /// <summary>
        /// 获取预览的第N个方块形状
        /// </summary>
        public string PeekPreview(int index)
        {
            if (index < 0 || index >= _previewQueue.Count)
            {
                return null;
            }
            
            var preview = new List<string>(_previewQueue);
            return preview[index];
        }
    }
}
