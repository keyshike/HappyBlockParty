Shader "BlockParty/NeonBlock"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        
        [Header(Glow)]
        _GlowColor ("Glow Color", Color) = (1,1,1,0.5)
        _GlowIntensity ("Glow Intensity", Range(0, 2)) = 1.0
        _GlowSize ("Glow Size", Range(0, 0.5)) = 0.15
        
        [Header(Inner)]
        _InnerBrightness ("Inner Brightness", Range(0.5, 2)) = 1.2
        _EdgeBrightness ("Edge Brightness", Range(1, 3)) = 1.8
    }

    SubShader
    {
        Tags 
        { 
            "Queue"="Transparent" 
            "IgnoreProjector"="True" 
            "RenderType"="Transparent" 
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _GlowColor;
            float _GlowIntensity;
            float _GlowSize;
            float _InnerBrightness;
            float _EdgeBrightness;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Sample main texture
                fixed4 tex = tex2D(_MainTex, i.uv);
                
                // Calculate distance from center for edge glow
                float2 center = i.uv - 0.5;
                float dist = length(center) * 2.0; // 0 at center, ~1.4 at corners
                
                // Edge brightness
                float edgeFactor = smoothstep(0.3, 0.9, dist);
                float brightness = lerp(_InnerBrightness, _EdgeBrightness, edgeFactor);
                
                // Base color with brightness
                fixed4 col = tex * i.color;
                col.rgb *= brightness;
                
                // Outer glow (sample at edges)
                float2 glowUV = i.uv;
                float glowDist = 0.0;
                
                // Sample in 8 directions for glow
                float glowSamples = 0.0;
                for (int j = 0; j < 8; j++)
                {
                    float angle = j * 0.785398; // 45 degrees
                    float2 offset = float2(cos(angle), sin(angle)) * _GlowSize;
                    float sample = tex2D(_MainTex, i.uv + offset).a;
                    glowSamples += sample;
                }
                glowSamples /= 8.0;
                
                // Add glow where texture is transparent but nearby pixels aren't
                float glowMask = saturate(glowSamples - tex.a) * _GlowIntensity;
                fixed4 glow = _GlowColor * i.color;
                glow.a = glowMask * _GlowColor.a;
                
                // Combine
                col.rgb = col.rgb + glow.rgb * glow.a;
                col.a = max(col.a, glow.a * 0.5);
                
                // Premultiply alpha
                col.rgb *= col.a;
                
                return col;
            }
            ENDCG
        }
    }
}
