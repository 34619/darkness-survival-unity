Shader "Hidden/DarknessVignette"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Intensity ("Intensity", Float) = 0.5
        _Smoothness ("Smoothness", Float) = 0.3
        _Color ("Color", Color) = (0, 0, 0, 1)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Intensity;
            float _Smoothness;
            float4 _Color;

            fixed4 frag (v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float dist = length(uv - 0.5);
                float vignette = smoothstep(_Smoothness, _Intensity + _Smoothness, dist);
                fixed4 col = tex2D(_MainTex, uv);
                col.rgb = lerp(col.rgb, _Color.rgb, vignette * _Intensity);
                return col;
            }
            ENDCG
        }
    }
}
