Shader "DarknessSurvival/Screen"
{
    Properties
    {
        _TileData ("Tile Data", 2D) = "black" {}
        _MapW ("Map Width", Float) = 15
        _MapH ("Map Height", Float) = 15
        _PlayerX ("Player X", Float) = 1
        _PlayerY ("Player Y", Float) = 1
        _Vision ("Vision Radius", Float) = 3
        _FogData ("Fog Data", 2D) = "black" {}
        _Time2 ("Game Time", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float2 uv : TEXCOORD0; float4 vertex : SV_POSITION; float3 worldPos : TEXCOORD1; };

            sampler2D _TileData;
            sampler2D _FogData;
            float _MapW, _MapH, _PlayerX, _PlayerY, _Vision, _Time2;
            float4 _TileData_TexelSize;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // Noise
            float hash(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x),
                            lerp(hash(i + float2(0,1)), hash(i + float2(1,1)), f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0, a = 0.5;
                for (int i = 0; i < 5; i++) { v += a * noise(p); p *= 2.0; a *= 0.5; }
                return v;
            }

            float4 tile_floor(float2 uv, float light)
            {
                float n = fbm(uv * 8.0);
                float n2 = fbm(uv * 16.0 + 100.0);

                float3 col = float3(0.14, 0.12, 0.09) + n * 0.06;

                // Cracks
                float cx = abs(sin(uv.x * 12.56));
                float cy = abs(sin(uv.y * 12.56));
                float crack = 1.0 - smoothstep(0.94, 0.98, min(cx, cy));
                col = lerp(col, float3(0.06, 0.05, 0.04), crack * 0.4);

                // Moss
                float moss = smoothstep(0.55, 0.7, fbm(uv * 6.0 + 50.0));
                col = lerp(col, float3(0.08, 0.18, 0.06), moss * 0.25);

                col += n2 * 0.015;
                return float4(col * light, 1);
            }

            float4 tile_wall(float2 uv, float light)
            {
                float n = fbm(uv * 10.0);

                // Bricks
                float row = floor(uv.y * 3.0);
                float bx = frac(uv.x * 3.0 + fmod(row, 2.0) * 0.5);
                float by = frac(uv.y * 3.0);
                float mortar = smoothstep(0.0, 0.06, by) * smoothstep(1.0, 0.94, by)
                             * smoothstep(0.0, 0.06, bx) * smoothstep(1.0, 0.94, bx);

                float3 brick = lerp(float3(0.15, 0.08, 0.20), float3(0.25, 0.18, 0.32), n * 0.6);
                float3 col = lerp(float3(0.10, 0.06, 0.14), brick, mortar);

                // Depth
                col *= 0.85 + uv.y * 0.3;

                // Moisture
                float drip = smoothstep(0.65, 0.8, fbm(float2(uv.x * 8.0, uv.y * 3.0) + 200.0));
                col = lerp(col, float3(0.05, 0.03, 0.08), drip * 0.35);

                // Top highlight
                col += smoothstep(0.92, 1.0, uv.y) * 0.06;

                return float4(col * light, 1);
            }

            float4 tile_stairs(float2 uv, float light, float t)
            {
                float n = fbm(uv * 8.0);
                float3 col = float3(0.12, 0.10, 0.08) + n * 0.04;

                // Steps
                float steps = smoothstep(0.45, 0.55, frac(uv.y * 6.0));
                col *= 0.85 + steps * 0.3;

                // Glow
                float dist = length(uv - 0.5);
                float glow = 1.0 - smoothstep(0.0, 0.35, dist);
                float pulse = sin(t * 3.0) * 0.3 + 0.7;
                col += float3(0.05, 0.3, 0.04) * glow * pulse;

                return float4(col * light, 1);
            }

            float4 tile_resource(float2 uv, float light, float t)
            {
                float n = fbm(uv * 8.0);
                float3 col = float3(0.12, 0.10, 0.08) + n * 0.04;

                float vein = smoothstep(0.5, 0.65, fbm(uv * 12.0 + 300.0));
                col = lerp(col, float3(0.50, 0.35, 0.15), vein * 0.7);

                float sparkle = pow(noise(uv * 40.0 + t * 0.5), 8.0);
                col += sparkle * 0.25;

                return float4(col * light, 1);
            }

            float4 tile_shop(float2 uv, float light, float t)
            {
                float n = fbm(uv * 8.0);
                float3 col = float3(0.18, 0.10, 0.28) + n * 0.06;

                float dist = length(uv - 0.5);
                float circle = 1.0 - abs(dist - 0.25) * 12.0;
                circle = max(0, circle);
                float pulse = sin(t * 2.0) * 0.3 + 0.7;
                col += float3(0.2, 0.1, 0.35) * circle * pulse * 0.5;

                float border = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
                col *= 0.7 + smoothstep(0.0, 0.08, border) * 0.4;

                return float4(col * light, 1);
            }

            float4 tile_boss(float2 uv, float light, float t)
            {
                float n = fbm(uv * 8.0);
                float3 col = float3(0.25, 0.06, 0.06) + n * 0.08;

                float blood = smoothstep(0.55, 0.7, fbm(uv * 6.0 + 400.0));
                col = lerp(col, float3(0.4, 0.02, 0.02), blood * 0.6);

                float dist = length(uv - 0.5);
                float aura = 1.0 - smoothstep(0.0, 0.4, dist);
                float pulse = sin(t * 4.0) * 0.3 + 0.7;
                col += float3(0.2, 0, 0) * aura * pulse * 0.5;

                return float4(col * light, 1);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // World position = tile coordinate
                float2 worldPos = i.worldPos.xy;

                // Tile coordinates
                int tx = floor(worldPos.x);
                int ty = floor(worldPos.y);

                // UV within tile
                float2 tileUV = frac(worldPos);

                // Out of bounds
                if (tx < 0 || tx >= _MapW || ty < 0 || ty >= _MapH)
                    return float4(0, 0, 0, 1);

                // Sample tile data from texture
                float2 dataUV = float2((tx + 0.5) / _MapW, (ty + 0.5) / _MapH);
                float4 tileInfo = tex2D(_TileData, dataUV);
                int tileType = (int)(tileInfo.r * 255.0);
                float fogState = tileInfo.g; // 0=hidden, 0.5=seen, 1=visible

                // Hidden = black
                if (fogState < 0.1) return float4(0, 0, 0, 1);

                // Lighting from player distance
                float dist = length(float2(tx - _PlayerX, ty - _PlayerY));
                float light = 1.0 - smoothstep(0.0, _Vision, dist);
                light = pow(max(light, 0.0), 0.7) * 1.2;

                // Fog dimming (seen but not current)
                float visMult = fogState < 0.8 ? 0.35 : 1.0;
                light *= visMult;

                // Ambient minimum
                light = max(light, 0.06);

                float t = _Time.y;

                // Render tile
                float4 col;
                if (tileType == 0) col = tile_floor(tileUV, light);
                else if (tileType == 1) col = tile_wall(tileUV, light);
                else if (tileType == 2) col = tile_stairs(tileUV, light, t);
                else if (tileType == 3) col = tile_resource(tileUV, light, t);
                else if (tileType == 4) col = tile_shop(tileUV, light, t);
                else if (tileType == 5) col = tile_boss(tileUV, light, t);
                else col = tile_floor(tileUV, light);

                // Vignette from light distance
                float vignette = smoothstep(_Vision * 1.3, _Vision * 0.3, dist);
                col.rgb *= vignette;

                return col;
            }
            ENDCG
        }
    }
}
