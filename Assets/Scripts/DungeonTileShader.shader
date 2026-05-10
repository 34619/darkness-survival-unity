Shader "DarknessSurvival/DungeonTile"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.2, 0.15, 0.1, 1)
        _NoiseScale ("Noise Scale", Float) = 8.0
        _NoiseStrength ("Noise Strength", Float) = 0.15
        _LightPos ("Light Position", Vector) = (0, 0, 0, 0)
        _LightRadius ("Light Radius", Float) = 8.0
        _LightIntensity ("Light Intensity", Float) = 1.0
        _TileType ("Tile Type (0=floor 1=wall 2=stairs 3=resource 4=shop 5=boss)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 100
        Blend SrcAlpha OneMinusSrcAlpha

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
                float4 color : COLOR;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
                float3 worldPos : TEXCOORD1;
            };

            float4 _BaseColor;
            float _NoiseScale;
            float _NoiseStrength;
            float4 _LightPos;
            float _LightRadius;
            float _LightIntensity;
            float _TileType;

            // Simple hash noise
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
                f = f * f * (3.0 - 2.0 * f); // smoothstep

                float a = hash(i);
                float b = hash(i + float2(1, 0));
                float c = hash(i + float2(0, 1));
                float d = hash(i + float2(1, 1));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * noise(p);
                    p *= 2.0;
                    a *= 0.5;
                }
                return v;
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float dist = length(i.worldPos.xy - _LightPos.xy);

                // Base noise for organic texture
                float n = fbm(uv * _NoiseScale);
                float n2 = fbm(uv * _NoiseScale * 2.0 + 100.0);

                // Tile-specific rendering
                float4 col = _BaseColor;

                if (_TileType < 0.5) // Floor
                {
                    // Stone floor with cracks
                    float cracks = smoothstep(0.48, 0.5, abs(frac(uv.x * 4.0) - 0.5));
                    cracks += smoothstep(0.48, 0.5, abs(frac(uv.y * 4.0) - 0.5));
                    cracks = saturate(cracks);

                    col.rgb = lerp(float3(0.12, 0.10, 0.08), float3(0.08, 0.06, 0.04), cracks);
                    col.rgb += (n - 0.5) * _NoiseStrength;
                    col.rgb += (n2 - 0.5) * _NoiseStrength * 0.5;

                    // Subtle moss patches
                    float moss = smoothstep(0.6, 0.8, fbm(uv * 6.0 + 50.0));
                    col.rgb = lerp(col.rgb, float3(0.08, 0.14, 0.06), moss * 0.3);
                }
                else if (_TileType < 1.5) // Wall
                {
                    // Stone wall with brick pattern
                    float brickH = step(0.5, frac(uv.y * 3.0));
                    float brickV = step(0.5, frac(uv.x * 3.0 + brickH * 0.5));
                    float bricks = max(
                        smoothstep(0.48, 0.5, abs(frac(uv.y * 3.0) - 0.5)),
                        smoothstep(0.48, 0.5, abs(frac(uv.x * 3.0 + step(0.5, frac(uv.y * 3.0)) * 0.5) - 0.5))
                    );

                    // Wall depth and variation
                    float3 wallDark = float3(0.15, 0.08, 0.20);
                    float3 wallLight = float3(0.25, 0.18, 0.30);

                    col.rgb = lerp(wallLight, wallDark, bricks * 0.6);
                    col.rgb += (n - 0.5) * _NoiseStrength * 1.5;
                    col.rgb += (n2 - 0.5) * _NoiseStrength * 0.8;

                    // Dripping moisture
                    float drip = smoothstep(0.7, 0.9, fbm(float2(uv.x * 8.0, uv.y * 2.0) + 200.0));
                    col.rgb = lerp(col.rgb, float3(0.06, 0.04, 0.08), drip * 0.4);

                    // Top edge highlight (3D depth illusion)
                    float topEdge = smoothstep(0.9, 1.0, uv.y);
                    col.rgb += topEdge * 0.08;
                }
                else if (_TileType < 2.5) // Stairs
                {
                    float3 baseCol = float3(0.12, 0.10, 0.08);
                    col.rgb = baseCol + (n - 0.5) * _NoiseStrength;

                    // Green glow center
                    float glow = 1.0 - smoothstep(0.0, 0.5, length(uv - 0.5));
                    float pulse = sin(_Time.y * 3.0) * 0.2 + 0.8;
                    col.rgb += float3(0.1, 0.4, 0.08) * glow * pulse;

                    // Stair steps
                    float steps = smoothstep(0.45, 0.5, abs(frac(uv.y * 5.0) - 0.5));
                    col.rgb -= steps * 0.05;
                }
                else if (_TileType < 3.5) // Resource
                {
                    col.rgb = float3(0.12, 0.10, 0.08) + (n - 0.5) * _NoiseStrength;

                    // Resource indicator (crystal/ore vein)
                    float vein = smoothstep(0.5, 0.7, fbm(uv * 10.0 + 300.0));
                    float3 oreColor = lerp(float3(0.45, 0.30, 0.12), float3(0.6, 0.45, 0.2), n);
                    col.rgb = lerp(col.rgb, oreColor, vein * 0.8);

                    // Subtle sparkle
                    float sparkle = pow(noise(uv * 30.0 + _Time.y), 8.0);
                    col.rgb += sparkle * 0.3;
                }
                else if (_TileType < 4.5) // Shop
                {
                    col.rgb = float3(0.18, 0.10, 0.28) + (n - 0.5) * _NoiseStrength;

                    // Mystical rune circle
                    float circle = abs(length(uv - 0.5) - 0.3);
                    circle = smoothstep(0.02, 0.04, circle);
                    float rune = 1.0 - circle;
                    rune *= smoothstep(0.35, 0.4, length(uv - 0.5)); // inner clear

                    float pulse = sin(_Time.y * 2.0) * 0.3 + 0.7;
                    col.rgb += float3(0.3, 0.15, 0.5) * rune * pulse;

                    // Corner decorations
                    float corner = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
                    float border = smoothstep(0.0, 0.05, corner);
                    col.rgb += (1.0 - border) * float3(0.15, 0.08, 0.25) * 0.5;
                }
                else // Boss
                {
                    col.rgb = float3(0.25, 0.06, 0.06) + (n - 0.5) * _NoiseStrength;

                    // Blood pools
                    float blood = smoothstep(0.55, 0.7, fbm(uv * 8.0 + 400.0));
                    col.rgb = lerp(col.rgb, float3(0.4, 0.02, 0.02), blood * 0.7);

                    // Pulsing danger aura
                    float aura = 1.0 - smoothstep(0.0, 0.5, length(uv - 0.5));
                    float pulse = sin(_Time.y * 4.0) * 0.3 + 0.7;
                    col.rgb += float3(0.3, 0.0, 0.0) * aura * pulse;
                }

                // Lighting from player position
                float light = 1.0 - smoothstep(0.0, _LightRadius, dist);
                light = pow(light, 0.7) * _LightIntensity;

                // Ambient minimum light
                float ambient = 0.08;
                float3 lit = col.rgb * max(light, ambient);

                // Fog of war (dim seen areas)
                float fogDim = i.color.a; // Using vertex color alpha for visibility
                lit *= max(fogDim, ambient);

                // Vignette from light distance
                lit *= smoothstep(_LightRadius * 1.2, _LightRadius * 0.3, dist);

                return float4(lit, 1.0);
            }
            ENDCG
        }
    }
}
