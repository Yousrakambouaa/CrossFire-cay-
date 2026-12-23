Shader "Cay/Printed color" {
 Properties {
 [MainTexture] _BaseMap("Paint",2D)="white"{}
 [MainColor] _BaseColor("Tint",Color)=(1,1,1,1)
 _Ink("Ink",Range(0,1))=0
 _Flow("Flow",Float)=0
 _Cull("Cull",Float)=2
 [HideInInspector] _Fracture("Local impact",Vector)=(0,0,0,0)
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
 float4 _BaseMap_ST, _Fracture; half4 _BaseColor; float _Ink,_Flow;
 CBUFFER_END
 struct V {float4 position:SV_POSITION;float2 uv:TEXCOORD0;half3 n:TEXCOORD1;float3 pos:TEXCOORD2;half fog:TEXCOORD3;};
 V vert(float4 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
 V o;o.pos=TransformObjectToWorld(p.xyz);o.position=TransformWorldToHClip(o.pos);
 o.n=TransformObjectToWorldNormal(n);o.uv=TRANSFORM_TEX(uv,_BaseMap)+_Flow*_Time.y*float2(.011,.018);
 o.fog=ComputeFogFactor(o.position.z);return o;}
 // Zigzag fissures embedded in the FBX surface. No detached planes at grazing angles.
 float fissure(float2 p){
    float x=abs(p.x);
    float fracturePath=p.y-abs(frac(x*8.0+.18)*2-1)*.035+.021;
    float w=max(.001,fwidth(fracturePath)*.6);
    return (1-smoothstep(.004-w,.004+w,abs(fracturePath)))*(1-smoothstep(.065,.26,x));
 }
 half4 frag(V i):SV_Target{
 half3 n=normalize(i.n);
 Light l=GetMainLight(TransformWorldToShadowCoord(i.pos));
 half d=dot(n,l.direction);half v=saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.pos)));
 half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
 UNITY_BRANCH if(_Fracture.w>.5){
    float3 p=TransformWorldToObject(i.pos);
    float2 face=p.xz-_Fracture.xy;
    float2 endFace=float2(p.y,p.z-.17);
    float2 top=float2(p.y,p.x-_Fracture.x);
    float2 q=abs(p.x)>.474 ? endFace : (p.z>.331 ? top : face);
    float forkMask=fissure(float2(q.y,q.x+q.y*.47));
    float fracturePath=max(fissure(float2(q.x,q.y-q.x*.36)),forkMask);
    float pit=1-smoothstep(.015,.034,length(q));
    float chip=(1-smoothstep(.016,.046,length(q)))*.75;
    albedo=lerp(albedo,half3(.64,.5,.36),chip*.63);
    albedo=lerp(albedo,half3(.028,.018,.011),saturate(max(fracturePath,pit)));
 }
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
