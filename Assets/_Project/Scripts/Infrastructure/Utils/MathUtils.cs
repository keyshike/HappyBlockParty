using UnityEngine;

namespace BlockParty.Infrastructure.Utils
{
    /// <summary>
    /// 数学工具类
    /// </summary>
    public static class MathUtils
    {
        /// <summary>
        /// 将值限制在指定范围内
        /// </summary>
        public static float Clamp(float value, float min, float max)
        {
            return Mathf.Clamp(value, min, max);
        }

        /// <summary>
        /// 将整数值限制在指定范围内
        /// </summary>
        public static int Clamp(int value, int min, int max)
        {
            return Mathf.Clamp(value, min, max);
        }

        /// <summary>
        /// 线性插值
        /// </summary>
        public static float Lerp(float from, float to, float t)
        {
            return Mathf.Lerp(from, to, t);
        }

        /// <summary>
        /// 带阈值的线性插值（接近目标时直接设为目标值）
        /// </summary>
        public static float LerpWithThreshold(float from, float to, float t, float threshold = 0.01f)
        {
            float result = Mathf.Lerp(from, to, t);
            if (Mathf.Abs(result - to) < threshold)
            {
                return to;
            }
            return result;
        }

        /// <summary>
        /// 将角度标准化到0-360范围
        /// </summary>
        public static float NormalizeAngle(float angle)
        {
            while (angle < 0) angle += 360;
            while (angle >= 360) angle -= 360;
            return angle;
        }

        /// <summary>
        /// 将旋转状态标准化到0-3范围
        /// </summary>
        public static int NormalizeRotation(int rotation)
        {
            while (rotation < 0) rotation += 4;
            return rotation % 4;
        }

        /// <summary>
        /// 旋转Vector2Int（顺时针90度）
        /// </summary>
        public static Vector2Int RotateCW(Vector2Int point)
        {
            return new Vector2Int(point.y, -point.x);
        }

        /// <summary>
        /// 旋转Vector2Int（逆时针90度）
        /// </summary>
        public static Vector2Int RotateCCW(Vector2Int point)
        {
            return new Vector2Int(-point.y, point.x);
        }

        /// <summary>
        /// 计算百分比修正值
        /// </summary>
        /// <param name="baseValue">基础值</param>
        /// <param name="modifier">修正百分比（如-0.1表示-10%）</param>
        public static float ApplyPercentageModifier(float baseValue, float modifier)
        {
            return baseValue * (1f + modifier);
        }

        /// <summary>
        /// 计算多个百分比修正的叠加
        /// 支持衰减机制：第二个起效果打7折，第三个起打5折
        /// </summary>
        public static float ApplyStackedModifiers(float baseValue, float[] modifiers, bool useDecay = true)
        {
            float totalModifier = 0f;
            
            for (int i = 0; i < modifiers.Length; i++)
            {
                float modifier = modifiers[i];
                if (useDecay && i > 0)
                {
                    // 第2个起衰减
                    float decayFactor = i == 1 ? 0.7f : 0.5f;
                    modifier *= decayFactor;
                }
                totalModifier += modifier;
            }
            
            return baseValue * (1f + totalModifier);
        }

        /// <summary>
        /// 随机打乱数组（Fisher-Yates洗牌算法）
        /// </summary>
        public static void Shuffle<T>(T[] array)
        {
            for (int i = array.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (array[i], array[j]) = (array[j], array[i]);
            }
        }

        /// <summary>
        /// 检查坐标是否在网格范围内
        /// </summary>
        public static bool IsInGridBounds(int x, int y, int width, int height)
        {
            return x >= 0 && x < width && y >= 0 && y < height;
        }

        /// <summary>
        /// 检查Vector2Int坐标是否在网格范围内
        /// </summary>
        public static bool IsInGridBounds(Vector2Int pos, int width, int height)
        {
            return IsInGridBounds(pos.x, pos.y, width, height);
        }
    }
}
