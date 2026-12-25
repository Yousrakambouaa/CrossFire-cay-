Shader "Cay/Printed color" {
 Properties {
 [MainTexture] _BaseMap("Paint",2D)="white"{}
 [MainColor] _BaseColor("Tint",Color)=(1,1,1,1)
 _Ink("Ink",Range(0,1))=0
 _Stone("Concrete fill",Range(0,1))=0
 _Flow("Flow",Float)=0
 _Cull("Cull",Float)=2
 [HideInInspector] _Fracture("Local impact",Vector)=(0,0,0,0)
 [HideInInspector] _FirstScar("First impact",Vector)=(0,0,0,0)
 [HideInInspector] _Glazing("Vehicle window band",Vector)=(0,0,0,0)
 _Cutoff("Cutoff",Float)=0
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 Cull [_Cull]
 HLSLPROGRAM
 #pragma vertex vert
 #pragma multi_compile_local _ CAY_SCENERY
 #pragma multi_compile_instancing
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
 CBUFFER_START(UnityPerMaterial)
 float4 _Glazing, _BaseMap_ST, _Fracture, _FirstScar; half4 _BaseColor; float _Ink,_Flow,_Stone;
 CBUFFER_END
 struct V {float4 position:SV_POSITION;float2 uv:TEXCOORD0;half3 n:TEXCOORD1;float3 pos:TEXCOORD2;half fog:TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct Attributes { float4 position:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
 V vert(Attributes input){
 UNITY_SETUP_INSTANCE_ID(input);
 float4 p=input.position;
 float3 n=input.normal;
 float2 uv=input.uv;
 // Close the imported bevels at mortar joints without extending past the
 // original unit-width, 0.369293-high FBX bounds or shifting either painted face.
 if(_Stone>0){
    p.x=clamp(p.x*1.018,-.5,.5);
    p.z=clamp((p.z-.1846465)*1.04+.1846465,0,.369293);
 }
 V o; UNITY_TRANSFER_INSTANCE_ID(input,o); o.pos=TransformObjectToWorld(p.xyz);o.position=TransformWorldToHClip(o.pos);
 o.n=TransformObjectToWorldNormal(n);o.uv=TRANSFORM_TEX(uv,_BaseMap)+_Flow*_Time.y*float2(.011,.018);
 o.fog=ComputeFogFactor(o.position.z);return o;}
 // Zigzag fissures embedded in the FBX surface. No detached planes at grazing angles.
 float fissure(float2 p){
    float x=abs(p.x);
    float fracturePath=p.y-abs(frac(x*8.0+.18)*2-1)*.035+.021;
    float w=max(.001,fwidth(fracturePath)*.6);
    return (1-smoothstep(.006-w,.006+w,abs(fracturePath)))*(1-smoothstep(.065,.26,x));
 }
 // Project through the block so both broad faces share the exact same fracture.
 float crack(float2 local, float4 mark){
    float2 q=(local-mark.xy)/lerp(.42,1.33,mark.z);
    float pit=1-smoothstep(.012,.029,length(q));
    float split=max(fissure(float2(q.x,q.y-q.x*.36)),fissure(float2(q.y,q.x+q.y*.47)));
    split=max(split,fissure(float2(-q.x,q.y+q.x*.72+.009))*.77);
    return saturate(max(pit,split))*smoothstep(.015,.26,mark.z);
 }
 half4 frag(V i):SV_Target{
 UNITY_SETUP_INSTANCE_ID(i);
 half3 n=normalize(i.n);
 Light l=GetMainLight(TransformWorldToShadowCoord(i.pos));
 half d=dot(n,l.direction);half v=saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.pos)));
 half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
 #if defined(CAY_SCENERY)
 // Window band, rubber trim and reflected sky on the untextured vehicle meshes.
 if(_Glazing.w > 0){
    half h=(i.pos.y-_Glazing.x)/_Glazing.y;
    if(h<.2) albedo*=.24;
    if(h>.48 && h<_Glazing.z && n.y<.88)
        albedo=lerp(half3(.017,.036,.067),half3(.18,.38,.48),saturate((h-.52)*2.4));
    if(abs(h-.47)<.022) albedo=half3(.02,.021,.033);
 }
 // Keep the ground plane and silhouettes distinct in the haze.
 albedo*=lerp(.73,1.0,saturate(i.pos.y*.62+abs(n.y)*.67));
 #endif
 // Compensate for the baked shade on the rear atlas island in linear color.
 albedo*=1+_Stone*1.04*smoothstep(.48,.94,n.z);
 UNITY_BRANCH if(_Fracture.w>.5){
    float2 local=i.pos.xy-TransformObjectToWorld(float3(0,0,0)).xy;
    float damage=max(crack(local,_Fracture),crack(local,_FirstScar));
    float lip=crack(local+float2(.0035,.004),_Fracture);
    albedo=lerp(albedo,half3(.78,.63,.46),lip*.52);
    albedo=lerp(albedo,half3(.019,.012,.009),damage*.97);
 }
 half3 tone=lerp(half3(.62,.69,.8),half3(1.12,1.06,.99),(.7*smoothstep(-.13,.02,d)+.3*saturate(d))*l.shadowAttenuation);
 // Keep painted masonry legible on the unlit side of the course.
 tone=lerp(tone,half3(1.02,1.0,.98),_Stone);
 half3 c=albedo*tone;
 c=lerp(c,half3(.012,.018,.028),_Ink*(1-smoothstep(.08,.23,v)));
 return half4(MixFog(c,i.fog),1);}
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
