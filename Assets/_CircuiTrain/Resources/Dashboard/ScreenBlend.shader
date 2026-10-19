// A UI picture drawn with a "screen" blend: black adds nothing, bright parts glow over what is behind.
// The logo loop's black background so disappears and only the logo shows over the town.
Shader "Hidden/CircuiTrain/ScreenBlend"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Black ("Black level", Range(0,0.3)) = 0.07
        _Gain ("Brightness", Range(0.5,2)) = 1.25
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcColor

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            half _Black, _Gain;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                // The video's "black" is a faint grey after compression: cut it out, then lift the logo.
                c.rgb = saturate((c.rgb - _Black) / (1 - _Black)) * _Gain;
                // Fading the picture fades it toward black, which the blend leaves out.
                c.rgb *= c.a;
                return fixed4(c.rgb, 1);
            }
            ENDCG
        }
    }
}
