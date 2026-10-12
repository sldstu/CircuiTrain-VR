Shader "CircuiTrain/Current Flow"
{
    // Current drawn along a wire, seen through whatever covers it. Mode 0: a dark trace marks the
    // path and bright beads with comet tails run along it the way the current goes, readable on white
    // insulation and dark wood alike. Mode 1: a live conductor that carries nothing, a slow red pulse.
    // Along the line uv.x is in metres (LineRenderer tile mode), across it uv.y runs 0..1.
    Properties
    {
        _Color ("Colour", Color) = (1,0.82,0.25,1)
        _Phase ("Phase (beads travelled)", Float) = 0
        _Density ("Beads per metre", Float) = 24
        _Base ("Trace strength", Float) = 0.45
        _Mode ("0 flow, 1 live", Float) = 0
        _Pulse ("Live pulse 0..1", Float) = 1
        _Alpha ("Alpha", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Phase, _Density, _Base, _Mode, _Pulse, _Alpha;
            CBUFFER_END
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
                o.uv=v.uv; o.color=v.color;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half across=abs(i.uv.y*2-1);
                half body=1-smoothstep(.62h,1,across);
                half core=1-smoothstep(0,.55h,across);
                // A bead: a bright head with a tail fading behind it, moving toward +uv.x.
                float f=frac(i.uv.x*_Density-_Phase);
                half bead=smoothstep(0,.6h,f)*(1-smoothstep(.6h,.7h,f));
                half3 trace=_Color.rgb*.32h;
                half3 hot=lerp(_Color.rgb,half3(1,1,.92h),core*.65h);
                half traceA=body*_Base, beadA=bead*body;
                half3 flowColour=lerp(trace,hot,saturate(beadA*1.4h));
                half flowA=saturate(traceA+beadA);
                half liveA=body*(.30h+.45h*_Pulse);
                half3 colour=lerp(flowColour,_Color.rgb*(.55h+.45h*core),saturate(_Mode));
                half a=lerp(flowA,liveA,saturate(_Mode))*saturate(_Alpha)*i.color.a;
                return half4(colour*a,a);
            }
            ENDHLSL
        }
    }
}
