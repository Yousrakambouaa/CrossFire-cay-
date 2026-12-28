Shader "Cay/Impact"
{
    Properties
    {
        _MainTex ("Sprite",2D)="white"{}
        _TintColor ("Tint",Color)=(1,1,1,1)
        _Dst ("Destination",Float)=10
        _AlphaOnly ("Alpha mask",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha [_Dst]
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _TintColor;
            half _AlphaOnly;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            V vert(float4 p:POSITION,half4 c:COLOR,float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(p.xyz);
                o.color=c*_TintColor;
                o.uv=uv;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                tex.rgb=lerp(tex.rgb,half3(1,1,1),_AlphaOnly);
                return tex*i.color;
            }
            ENDHLSL
        }
    }
}
