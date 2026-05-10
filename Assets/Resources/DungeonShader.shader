Shader "DarknessSurvival/Dungeon"
{
    Properties
    {
        _TileData ("Tile Data", 2D) = "black" {}
        _NoiseAtlas ("Noise Atlas", 2D) = "gray" {}
        _MapW ("Map Width", Float) = 15
        _MapH ("Map Height", Float) = 15
        _PlayerX ("Player X", Float) = 1
        _PlayerY ("Player Y", Float) = 1
        _Vision ("Vision Radius", Float) = 7
    }
    SubShader
    {
        Tags { "Queue"="Geometry-1" "RenderType"="Opaque" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; float3 worldPos : TEXCOORD1; };

            sampler2D _TileData;
            sampler2D _NoiseAtlas;
            float _MapW, _MapH, _PlayerX, _PlayerY, _Vision;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // Hash / Noise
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

            // Sample noise atlas (seamless, no repetition)
            float4 sampleNoise(float2 worldPos)
            {
                float2 uv = worldPos * 0.05; // Scale: 1 tile = 0.05 of atlas
                return tex2D(_NoiseAtlas, uv);
            }

            // Floor: organic stone with cracks and moss
            float3 tile_floor(float2 worldPos, float light)
            {
                float4 n = sampleNoise(worldPos);
                float detail = n.r;   // fine noise
                float medium = n.g;   // medium noise
                float large = n.b;    // large variation

                // Base stone color with organic variation
                float3 col = float3(0.12, 0.10, 0.08) + large * 0.06;
                col += (detail - 0.5) * 0.03;

                // Stone slab edges (organic grid)
                float2 local = frac(worldPos);
                float edgeX = abs(local.x - 0.5) * 2.0;
                float edgeY = abs(local.y - 0.5) * 2.0;
                float edge = max(edgeX, edgeY);
                float groove = smoothstep(0.78, 0.95, edge);
                col = lerp(col, float3(0.04, 0.03, 0.025), groove * 0.7);

                // Moss patches
                float moss = smoothstep(0.58, 0.72, medium + large * 0.3);
                col = lerp(col, float3(0.10, 0.20, 0.07), moss * 0.3);

                // Grain
                col += (detail - 0.5) * 0.015;

                return col * light;
            }

            // Wall: brick pattern with depth and moisture
            float3 tile_wall(float2 worldPos, float light)
            {
                float4 n = sampleNoise(worldPos);
                float detail = n.r;
                float medium = n.g;

                // Brick pattern
                float2 local = frac(worldPos);
                float row = floor(worldPos.y * 3.0);
                float bx = frac(local.x * 3.0 + fmod(abs(row), 2.0) * 0.5);
                float by = frac(local.y * 3.0);
                float mortar = smoothstep(0.0, 0.06, by) * smoothstep(1.0, 0.94, by)
                             * smoothstep(0.0, 0.06, bx) * smoothstep(1.0, 0.94, bx);

                // Colors
                float3 brick = lerp(float3(0.18, 0.10, 0.22), float3(0.28, 0.20, 0.35), detail * 0.7);
                float3 col = lerp(float3(0.12, 0.07, 0.16), brick, mortar);

                // Depth shading
                col *= 0.85 + local.y * 0.3;

                // Moisture stains
                float drip = smoothstep(0.60, 0.75, medium);
                col = lerp(col, float3(0.06, 0.04, 0.10), drip * 0.3);

                // Top highlight
                col += smoothstep(0.90, 1.0, local.y) * 0.05;

                return col * light;
            }

            // Stairs: steps with green glow
            float3 tile_stairs(float2 worldPos, float light, float t)
            {
                float4 n = sampleNoise(worldPos);
                float2 local = frac(worldPos);

                float3 col = float3(0.14, 0.12, 0.09) + n.r * 0.04;

                // Steps
                float steps = smoothstep(0.45, 0.55, frac(local.y * 6.0));
                col *= 0.85 + steps * 0.3;

                // Green glow
                float dist = length(local - 0.5);
                float glow = 1.0 - smoothstep(0.0, 0.4, dist);
                float pulse = sin(t * 3.0) * 0.3 + 0.7;
                col += float3(0.05, 0.35, 0.04) * glow * pulse;

                return col * light;
            }

            // Resource: ore veins with sparkle
            float3 tile_resource(float2 worldPos, float light, float t)
            {
                float4 n = sampleNoise(worldPos);
                float2 local = frac(worldPos);

                float3 col = float3(0.14, 0.12, 0.09) + n.r * 0.04;

                // Ore veins
                float vein = smoothstep(0.50, 0.65, n.a);
                col = lerp(col, float3(0.55, 0.40, 0.18), vein * 0.7);

                // Sparkle
                float sparkle = pow(noise(worldPos * 40.0 + t * 0.5), 8.0);
                col += sparkle * 0.25;

                return col * light;
            }

            // Shop: purple rune circle
            float3 tile_shop(float2 worldPos, float light, float t)
            {
                float4 n = sampleNoise(worldPos);
                float2 local = frac(worldPos);

                float3 col = float3(0.20, 0.12, 0.30) + n.r * 0.06;

                // Rune circle
                float dist = length(local - 0.5);
                float circle = 1.0 - abs(dist - 0.25) * 12.0;
                circle = max(0, circle);
                float pulse = sin(t * 2.0) * 0.3 + 0.7;
                col += float3(0.2, 0.1, 0.4) * circle * pulse * 0.5;

                // Border glow
                float border = min(min(local.x, 1.0 - local.x), min(local.y, 1.0 - local.y));
                col *= 0.7 + smoothstep(0.0, 0.08, border) * 0.4;

                return col * light;
            }

            // Boss: blood red with danger aura
            float3 tile_boss(float2 worldPos, float light, float t)
            {
                float4 n = sampleNoise(worldPos);
                float2 local = frac(worldPos);

                float3 col = float3(0.28, 0.07, 0.07) + n.r * 0.08;

                // Blood pools
                float blood = smoothstep(0.55, 0.70, n.a);
                col = lerp(col, float3(0.45, 0.03, 0.03), blood * 0.6);

                // Danger aura
                float dist = length(local - 0.5);
                float aura = 1.0 - smoothstep(0.0, 0.45, dist);
                float pulse = sin(t * 4.0) * 0.3 + 0.7;
                col += float3(0.25, 0, 0) * aura * pulse * 0.5;

                return col * light;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 worldPos = i.worldPos.xz;
                int tx = floor(worldPos.x);
                int ty = floor(worldPos.y);

                // Out of bounds
                if (tx < 0 || tx >= _MapW || ty < 0 || ty >= _MapH)
                    return float4(0, 0, 0, 1);

                // Sample tile data
                float2 dataUV = float2((tx + 0.5) / _MapW, (ty + 0.5) / _MapH);
                float4 tileInfo = tex2D(_TileData, dataUV);
                int tileType = (int)(tileInfo.r * 255.0);
                float fogState = tileInfo.g;

                // Hidden = black
                if (fogState < 0.1) return float4(0, 0, 0, 1);

                // Lighting from player distance (warm lantern)
                float dist = length(float2(tx - _PlayerX, ty - _PlayerY));
                float light = 1.0 - smoothstep(0.0, _Vision, dist);
                light = pow(max(light, 0.0), 0.8) * 0.9;

                // Warm lantern color
                float3 lightColor = float3(1.0, 0.80, 0.50);

                // Fog dimming
                float visMult = fogState < 0.8 ? 0.25 : 1.0;
                light *= visMult;
                light = max(light, 0.03);

                float t = _Time.y;

                // Render tile using world position (no repetition!)
                float3 col;
                if (tileType == 0) col = tile_floor(worldPos, 1.0);
                else if (tileType == 1) col = tile_wall(worldPos, 1.0);
                else if (tileType == 2) col = tile_stairs(worldPos, 1.0, t);
                else if (tileType == 3) col = tile_resource(worldPos, 1.0, t);
                else if (tileType == 4) col = tile_shop(worldPos, 1.0, t);
                else if (tileType == 5) col = tile_boss(worldPos, 1.0, t);
                else col = tile_floor(worldPos, 1.0);

                // Apply warm lighting
                col *= light * lightColor;

                // Strong light vignette
                float vignette = smoothstep(_Vision * 1.4, _Vision * 0.2, dist);
                col *= vignette;

                // Scattered candle/torch lights on floor tiles
                if (tileType == 0)
                {
                    // Check nearby grid cells for pseudo-random candle positions
                    for (int cy = -2; cy <= 2; cy++)
                    {
                        for (int cx = -2; cx <= 2; cx++)
                        {
                            int checkX = tx + cx;
                            int checkY = ty + cy;
                            // Deterministic random: does this cell have a candle?
                            float candleRand = frac(sin(checkX * 12.9898 + checkY * 78.233) * 43758.5453);
                            if (candleRand > 0.92) // ~8% of cells have candles
                            {
                                float2 candlePos = float2(checkX + 0.5, checkY + 0.5);
                                float cDist = length(worldPos - candlePos);
                                float cLight = 1.0 - smoothstep(0.0, 2.5, cDist);
                                cLight = pow(cLight, 2.0);
                                float3 candleColor = float3(1.0, 0.7, 0.3);
                                col += candleColor * cLight * 0.25 * (1.0 - vignette + 0.3);
                            }
                        }
                    }
                }

                return float4(col, 1);
            }
            ENDCG
        }
    }
}
