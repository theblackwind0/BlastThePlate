// The gun wearing a 2D skin: like Lit, but the skin texture is projected flat over the whole
// gun (object-space x/y), and each face's vertex colour only sets how light or dark the skin is
// there, so the gun keeps its shape and shading. Vertices with alpha below 0.9 (the muzzle
// glow) keep their own colour.
Shader "BlastThePlate/LitSkin"
{
    Properties
    {
        _MainTex ("Skin", 2D) = "white" {}
        _Tile ("Tile (uv = xy * Tile.xy + Tile.zw)", Vector) = (0.909, 0.4545, 0.5, 0.25)
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Tile;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wn : TEXCOORD1; float4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.vertex.xy * _Tile.xy + _Tile.zw;
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 vc = i.color.rgb;
                float luma = dot(vc, float3(0.3, 0.59, 0.11));
                float3 skin = tex2D(_MainTex, i.uv).rgb * (0.5 + 0.8 * luma);
                float3 baseCol = i.color.a < 0.9 ? vc : skin;
                float3 n = normalize(i.wn);
                float3 L = normalize(float3(-0.45, 0.75, -0.55));
                float d = saturate(dot(n, L));
                float3 h = normalize(L + float3(0, 0.2, -1));
                float s = pow(saturate(dot(n, h)), 24) * 0.25;
                return fixed4(baseCol * (0.48 + 0.62 * d) + s, 1);
            }
            ENDCG
        }
    }
}
