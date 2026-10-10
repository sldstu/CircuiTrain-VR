Shader "Hidden/CircuiTrain/Workshop Background Blur"
{
    Properties { _MainTex ("Scene", 2D)="white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float2 _Direction;
            half4 Frag(v2f_img i):SV_Target
            {
                float2 step=_MainTex_TexelSize.xy*_Direction*3.5;
                half4 c=tex2D(_MainTex,i.uv)*.4;
                c+=(tex2D(_MainTex,i.uv+step)+tex2D(_MainTex,i.uv-step))*.24;
                c+=(tex2D(_MainTex,i.uv+step*2)+tex2D(_MainTex,i.uv-step*2))*.06;
                return half4(c.rgb,1);
            }
            ENDHLSL
        }
    }
}
