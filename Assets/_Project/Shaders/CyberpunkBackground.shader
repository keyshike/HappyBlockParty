Shader "BlockParty/CyberpunkBackground"
{
    Properties
    {
        [Header(Colors)]
        _TopColor ("Top Color", Color) = (0.08, 0.04, 0.18, 1)
        _MidColor ("Mid Color", Color) = (0.04, 0.06, 0.15, 1)
        _BottomColor ("Bottom Color", Color) = (0.02, 0.03, 0.08, 1)
        
        [Header(Nebula)]
        _NebulaColor1 ("Nebula Color 1", Color) = (0.15, 0.08, 0.25, 1)
        _NebulaColor2 ("Nebula Color 2", Color) = (0.05, 0.12, 0.22, 1)
        _NebulaIntensity ("Nebula Intensity", Range(0, 1)) = 0.4
        _NebulaScale ("Nebula Scale", Float) = 2.0
        _NebulaSpeed ("Nebula Speed", Float) = 0.02
        
        [Header(Grid)]
        _GridColor ("Grid Color", Color) = (0.2, 0.6, 0.8, 0.08)
        _GridSize ("Grid Size", Float) = 1.0
        _GridThickness ("Grid Thickness", Range(0.001, 0.05)) = 0.015
        _GridFadeStart ("Grid Fade Start", Range(0, 1)) = 0.2
        _GridFadeEnd ("Grid Fade End", Range(0, 1)) = 0.8
        
        [Header(Stars)]
        _StarDensity ("Star Density", Range(0, 500)) = 150
        _StarBrightness ("Star Brightness", Range(0, 2)) = 1.0
        _StarTwinkleSpeed ("Star Twinkle Speed", Float) = 2.0
        
        [Header(Vignette)]
        _VignetteIntensity ("Vignette Intensity", Range(0, 1)) = 0.4
        _VignetteSmooth ("Vignette Smoothness", Range(0.1, 2)) = 0.8
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Background" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float4 worldPos : TEXCOORD1;
            };

            // Properties
            fixed4 _TopColor;
            fixed4 _MidColor;
            fixed4 _BottomColor;
            fixed4 _NebulaColor1;
            fixed4 _NebulaColor2;
            float _NebulaIntensity;
            float _NebulaScale;
            float _NebulaSpeed;
            fixed4 _GridColor;
            float _GridSize;
            float _GridThickness;
            float _GridFadeStart;
            float _GridFadeEnd;
            float _StarDensity;
            float _StarBrightness;
            float _StarTwinkleSpeed;
            float _VignetteIntensity;
            float _VignetteSmooth;

            // Hash function for randomness
            float hash(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            // 2D noise function
            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f); // smoothstep
                
                float a = hash(i);
                float b = hash(i + float2(1.0, 0.0));
                float c = hash(i + float2(0.0, 1.0));
                float d = hash(i + float2(1.0, 1.0));
                
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Fractal Brownian Motion for nebula
            float fbm(float2 p, int octaves)
            {
                float value = 0.0;
                float amplitude = 0.5;
                float frequency = 1.0;
                
                for (int i = 0; i < octaves; i++)
                {
                    value += amplitude * noise(p * frequency);
                    amplitude *= 0.5;
                    frequency *= 2.0;
                }
                return value;
            }

            // Star field
            float stars(float2 uv, float density)
            {
                float2 gv = frac(uv * density) - 0.5;
                float2 id = floor(uv * density);
                
                float star = 0.0;
                float rnd = hash(id);
                
                if (rnd > 0.85) // Only some cells have stars
                {
                    float2 offset = float2(hash(id + 1.0), hash(id + 2.0)) - 0.5;
                    float d = length(gv - offset * 0.5);
                    float brightness = hash(id + 3.0);
                    
                    // Twinkle effect
                    float twinkle = sin(_Time.y * _StarTwinkleSpeed * (0.5 + rnd)) * 0.3 + 0.7;
                    
                    star = smoothstep(0.1, 0.0, d) * brightness * twinkle;
                }
                
                return star;
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                
                // === Base Gradient (3-color) ===
                fixed4 gradientColor;
                if (uv.y < 0.5)
                {
                    gradientColor = lerp(_BottomColor, _MidColor, uv.y * 2.0);
                }
                else
                {
                    gradientColor = lerp(_MidColor, _TopColor, (uv.y - 0.5) * 2.0);
                }
                
                // === Nebula Effect ===
                float2 nebulaUV = uv * _NebulaScale + _Time.y * _NebulaSpeed;
                float nebula1 = fbm(nebulaUV, 5);
                float nebula2 = fbm(nebulaUV * 1.5 + float2(5.2, 1.3), 5);
                
                // Blend two nebula layers
                fixed4 nebulaColor = lerp(_NebulaColor1, _NebulaColor2, nebula2);
                float nebulaMask = smoothstep(0.3, 0.7, nebula1) * _NebulaIntensity;
                
                fixed4 col = lerp(gradientColor, gradientColor + nebulaColor * 0.5, nebulaMask);
                
                // === Grid (center area only) ===
                float2 gridUV = i.worldPos.xy / _GridSize;
                float2 gridFrac = frac(gridUV);
                
                float lineX = step(gridFrac.x, _GridThickness) + step(1.0 - _GridThickness, gridFrac.x);
                float lineY = step(gridFrac.y, _GridThickness) + step(1.0 - _GridThickness, gridFrac.y);
                float grid = saturate(lineX + lineY);
                
                // Fade grid towards edges (only visible in center)
                float2 center = abs(uv - 0.5) * 2.0;
                float gridFade = 1.0 - smoothstep(_GridFadeStart, _GridFadeEnd, max(center.x, center.y));
                
                col.rgb += grid * _GridColor.rgb * _GridColor.a * gridFade;
                
                // === Stars ===
                float starField = stars(uv, _StarDensity) * _StarBrightness;
                // Add smaller dimmer stars
                starField += stars(uv * 1.7 + float2(0.3, 0.7), _StarDensity * 0.7) * _StarBrightness * 0.5;
                
                col.rgb += starField * float3(0.9, 0.95, 1.0);
                
                // === Vignette ===
                float2 vignetteUV = uv - 0.5;
                float vignette = 1.0 - smoothstep(0.3, 0.3 + _VignetteSmooth, length(vignetteUV) * _VignetteIntensity * 2.0);
                col.rgb *= vignette;
                
                return col;
            }
            ENDCG
        }
    }
}
