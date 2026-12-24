Shader "Cay/Grip ink"
{
    Properties { [MainTexture] _BaseMap("Character paint",2D)="white"{} }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct Output { float4 position:SV_POSITION; float2 uv:TEXCOORD0; half3 normal:TEXCOORD1;
                float3 world:TEXCOORD2; half occlusion:TEXCOORD3; half fog:TEXCOORD4; };
            Output vert(float4 p:POSITION,float3 normal:NORMAL,float2 uv:TEXCOORD0,half4 color:COLOR)
            {
                Output o;
                o.position=TransformObjectToHClip(p.xyz);
                o.world=TransformObjectToWorld(p.xyz);
                o.normal=TransformObjectToWorldNormal(normal);
                o.uv=uv;
                o.occlusion=color.r;
                o.fog=ComputeFogFactor(o.position.z);
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                half3 n=normalize(i.normal);
                half v=saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.world)));
                half d=dot(n,GetMainLight().direction);
                half3 paint=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half light=saturate(.35+.40*d+.25*v);
                half3 c=paint*lerp(half3(.45,.36,.35),half3(1.19,1.16,1.14),
                    .48*light+.38*smoothstep(.31,.39,light)+.14*smoothstep(.77,.84,light));
                half shade=saturate(i.occlusion*1.38);
                c*=1-shade*half3(.74,.87,.91);
                half ink=max(1-smoothstep(.09,.31,v),smoothstep(.49,.82,i.occlusion));
                c=lerp(c,half3(.025,.012,.011),ink*.89);
                return half4(MixFog(c,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
