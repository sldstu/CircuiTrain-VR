Shader "CircuiTrain/Workshop Part Glow"
{
    Properties
    {
        _Tint ("Blue tint", Color) = (0.12,0.65,1,0.62)
        _Pulse ("Pulse", Float) = 1
        _Inflate ("World shell thickness", Float) = 0.001
        _Rim ("Surface rim", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 normalWS:TEXCOORD0; float3 positionWS:TEXCOORD1; float2 uv:TEXCOORD2; };
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Pulse, _Inflate, _Rim;
            CBUFFER_END
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.normalWS=TransformObjectToWorldNormal(v.normalOS);
                o.positionWS=TransformObjectToWorld(v.positionOS.xyz)+o.normalWS*_Inflate;
                o.positionCS=TransformWorldToHClip(o.positionWS);
                o.uv=v.uv;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half rim=pow(1-saturate(abs(dot(normalize(i.normalWS),GetWorldSpaceNormalizeViewDir(i.positionWS)))),1.8);
                half edge=pow(saturate(1-abs(i.uv.y*2-1)),.65);
                half alpha=lerp(edge,.35+rim*.65,_Rim)*_Tint.a*_Pulse;
                return half4(_Tint.rgb*(1+rim*.35*_Rim),alpha);
            }
            ENDHLSL
        }
    }
}
