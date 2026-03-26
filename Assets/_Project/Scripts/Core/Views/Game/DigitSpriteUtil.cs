using UnityEngine;

namespace BlockParty.Core.Views.Game
{
    /// <summary>
    /// 程序化数字精灵生成工具（5x7 像素字体）
    /// 供 GridView 和 BlockView 共用
    /// </summary>
    public static class DigitSpriteUtil
    {
        // 5x7 像素字体位图（每个数字 7 行 x 5 列，从上到下）
        private static readonly bool[][,] DigitPatterns = {
            // 0
            new bool[,] {
                {false,true,true,true,false},
                {true,false,false,false,true},
                {true,false,false,true,true},
                {true,false,true,false,true},
                {true,true,false,false,true},
                {true,false,false,false,true},
                {false,true,true,true,false}
            },
            // 1
            new bool[,] {
                {false,false,true,false,false},
                {false,true,true,false,false},
                {false,false,true,false,false},
                {false,false,true,false,false},
                {false,false,true,false,false},
                {false,false,true,false,false},
                {false,true,true,true,false}
            },
            // 2
            new bool[,] {
                {false,true,true,true,false},
                {true,false,false,false,true},
                {false,false,false,false,true},
                {false,false,false,true,false},
                {false,false,true,false,false},
                {false,true,false,false,false},
                {true,true,true,true,true}
            },
            // 3
            new bool[,] {
                {false,true,true,true,false},
                {true,false,false,false,true},
                {false,false,false,false,true},
                {false,false,true,true,false},
                {false,false,false,false,true},
                {true,false,false,false,true},
                {false,true,true,true,false}
            },
            // 4
            new bool[,] {
                {false,false,false,true,false},
                {false,false,true,true,false},
                {false,true,false,true,false},
                {true,false,false,true,false},
                {true,true,true,true,true},
                {false,false,false,true,false},
                {false,false,false,true,false}
            },
            // 5
            new bool[,] {
                {true,true,true,true,true},
                {true,false,false,false,false},
                {true,true,true,true,false},
                {false,false,false,false,true},
                {false,false,false,false,true},
                {true,false,false,false,true},
                {false,true,true,true,false}
            },
            // 6
            new bool[,] {
                {false,true,true,true,false},
                {true,false,false,false,false},
                {true,false,false,false,false},
                {true,true,true,true,false},
                {true,false,false,false,true},
                {true,false,false,false,true},
                {false,true,true,true,false}
            },
            // 7
            new bool[,] {
                {true,true,true,true,true},
                {false,false,false,false,true},
                {false,false,false,true,false},
                {false,false,true,false,false},
                {false,false,true,false,false},
                {false,false,true,false,false},
                {false,false,true,false,false}
            },
            // 8
            new bool[,] {
                {false,true,true,true,false},
                {true,false,false,false,true},
                {true,false,false,false,true},
                {false,true,true,true,false},
                {true,false,false,false,true},
                {true,false,false,false,true},
                {false,true,true,true,false}
            },
            // 9
            new bool[,] {
                {false,true,true,true,false},
                {true,false,false,false,true},
                {true,false,false,false,true},
                {false,true,true,true,true},
                {false,false,false,false,true},
                {false,false,false,false,true},
                {false,true,true,true,false}
            }
        };

        public static Sprite CreateDigitSprite(int digit)
        {
            if (digit < 0 || digit > 9) digit = 0;

            int texSize = 32;
            var tex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;

            var pixels = new Color[texSize * texSize];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Color.clear;

            var pattern = DigitPatterns[digit];
            int pixelScale = 3;
            int fontW = 5 * pixelScale;
            int fontH = 7 * pixelScale;
            int startX = (texSize - fontW) / 2;
            int startY = (texSize - fontH) / 2;

            for (int row = 0; row < 7; row++)
            {
                for (int col = 0; col < 5; col++)
                {
                    if (!pattern[row, col]) continue;
                    for (int dy = 0; dy < pixelScale; dy++)
                    {
                        for (int dx = 0; dx < pixelScale; dx++)
                        {
                            int tx = startX + col * pixelScale + dx;
                            int ty = startY + (6 - row) * pixelScale + dy;
                            if (tx >= 0 && tx < texSize && ty >= 0 && ty < texSize)
                                pixels[ty * texSize + tx] = Color.white;
                        }
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), texSize);
        }
    }
}
