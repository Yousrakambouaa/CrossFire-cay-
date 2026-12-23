Shader "Cay/Printed color" {
 Properties {
 [MainTexture] _BaseMap("Paint",2D)="white"{}
 [MainColor] _BaseColor("Tint",Color)=(1,1,1,1)
 _Ink("Ink",Range(0,1))=0
 _Flow("Flow",Float)=0
 _Cull("Cull",Float)=2
 _Cutoff("Cutoff",Float)=0
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 Cull [_Cull]
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST; half4 _BaseColor; float _Ink,_Flow;
 CBUFFER_END
 struct V {float4 position:SV_POSITION;float2 uv:TEXCOORD0;half3 n:TEXCOORD1;float3 pos:TEXCOORD2;half fog:TEXCOORD3;};
 V vert(float4 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
 V o;o.pos=TransformObjectToWorld(p.xyz);o.position=TransformWorldToHClip(o.pos);
 o.n=TransformObjectToWorldNormal(n);o.uv=TRANSFORM_TEX(uv,_BaseMap)+_Flow*_Time.y*float2(.011,.018);
 o.fog=ComputeFogFactor(o.position.z);return o;}
 half4 frag(V i):SV_Target{
 half3 n=normalize(i.n);
 Light l=GetMainLight(TransformWorldToShadowCoord(i.pos));
 half d=dot(n,l.direction);half v=saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.pos)));
 half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
 half3 tone=lerp(half3(.62,.69,.8),half3(1.12,1.06,.99),(.7*smoothstep(-.13,.02,d)+.3*saturate(d))*l.shadowAttenuation);
 half3 c=albedo*tone;
 c=lerp(c,half3(.012,.018,.028),_Ink*(1-smoothstep(.08,.23,v)));
 return half4(MixFog(c,i.fog),1);}
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
