Shader "Cay/Printed color" {
 Properties {
 [MainTexture] _BaseMap("Paint",2D)="white"{}
 [MainColor] _BaseColor("Tint",Color)=(1,1,1,1)
 _Ink("Ink",Range(0,1))=0
 _Stone("Concrete fill",Range(0,1))=0
 _Flow("Flow",Float)=0
 _Cull("Cull",Float)=2
 [HideInInspector] _RestX("Rest horizontal",Vector)=(0,0,0,0)
 [HideInInspector] _RestY("Rest vertical",Vector)=(0,0,0,0)
 [HideInInspector] _Fracture("Local impact",Vector)=(0,0,0,0)
 [HideInInspector] _Studio("Crew lighting",Float)=0
 [HideInInspector] _DockFinish("Dock paint",Float)=0
 [HideInInspector] _MiddleScar("Second impact",Vector)=(0,0,0,0)
 [HideInInspector] _HitTime("Impact time",Float)=0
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
 float4 _RestX, _RestY, _MiddleScar, _Glazing, _BaseMap_ST, _Fracture, _FirstScar; half4 _BaseColor; float _Ink,_Flow,_Stone,_HitTime,_DockFinish,_Studio;
 CBUFFER_END
 struct V {float4 position:SV_POSITION;float2 uv:TEXCOORD0;half3 n:TEXCOORD1;float3 pos:TEXCOORD2;half fog:TEXCOORD3;float2 rest:TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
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
 o.rest=float2(dot(_RestX,p),dot(_RestY,p));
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
 // Thin tears follow the weave. Hay separates along uneven bands of straw.
 half3 tear(half3 paint,float2 local,float4 mark,float wear){
    float2 q=(local-mark.xy)/(.069+.078*wear);
    bool hay=mark.w>4.5;
    q.x+=q.y*(hay?.29:.43);
    q.y+=q.x*(hay?-.18:.25);
    float2 strand=hay?q.yx:q.xy;
    strand.y+=.041*sin(strand.x*4+mark.x*22)+.016*sin(strand.x*11+mark.y*17);
    float lane=floor(strand.y*10+strand.x*.72);
    float seed=frac(lane*.617+abs(lane)*.193+mark.x*7+floor(abs(lane)*.5)*.41);
    float along=abs(strand.x+.45*(seed-.5));
    float extent=(hay?1.45:1.03)*(1-saturate(abs(strand.y)*1.4))*(.39+seed*.82);
    float edge=abs(strand.y+.06*sin(strand.x*9));
    float seam=1-smoothstep(.008,.052,abs(frac(strand.y*10+strand.x*(.23+seed*.9))-.48)*.12);
    float fibers=(1-smoothstep(extent,extent+.045,along))*seam*smoothstep(.01,.15,extent);
    fibers*=.42+.58*seed;
    float split=1-smoothstep(.028,.09,edge+along*(hay?.24:.14)-.094+.055*seed);
    half3 glint=hay?half3(1,.66,.105):half3(.92,.59,.26);
    paint=lerp(paint,paint*(hay?.29:.16),saturate(split+fibers*.41));
    paint=lerp(paint,glint,fibers*(hay?.75:.43)*(1-.87*split));
    if(!hay){
        float run=abs(q.x-.36*q.y+.037*sin(q.y*12));
        paint=lerp(paint,glint,.55*(1-smoothstep(.02,.17,run))*smoothstep(.07,.24,-q.y)*(1-smoothstep(.39,1.85,-q.y)));
    }
    return paint;
 }
 // Recessed enamel with an exposed steel rim. The same XY projection
 // is visible from the firing line and from behind the case.
 half3 dent(half3 paint,float2 local,float4 mark,float wear){
    float2 q=(local-mark.xy)/(.062+.092*wear);
    float r=length(q*float2(.92,1.08))+.07*abs(frac(q.x*3+q.y)*2-1);
    half edge=1-smoothstep(.045,.19,abs(r-.78));
    half3 bowl=lerp(half3(.012,.018,.03),half3(.39,.5,.59),saturate(.39-q.y*.8+q.x*.48));
    bowl*=smoothstep(.15,.38,r);
    paint=lerp(paint,bowl,1-smoothstep(.6,.87,r));
    return lerp(paint,half3(.74,.78,.8),edge*saturate(.5+q.y-q.x*.31));
 }
 half4 frag(V i):SV_Target{
 UNITY_SETUP_INSTANCE_ID(i);
 half3 n=normalize(i.n);
 Light l=GetMainLight(TransformWorldToShadowCoord(i.pos));
 half d=dot(n,l.direction);half v=saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.pos)));
 float2 paintUV=i.uv;
 #if defined(CAY_SCENERY)
 if(_DockFinish>0){
    float3 q=i.pos-TransformObjectToWorld(float3(0,0,0));
    paintUV=abs(n.y)>.7?q.xz:float2(abs(n.x)>.7?q.z:q.x,q.y);
    paintUV*=_DockFinish==1?.74:.34;
 }
 #endif
 half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,paintUV).rgb;
 #if defined(CAY_SCENERY)
 if(_DockFinish>0){
    half shade=dot(albedo,half3(.28,.57,.15));
    albedo=clamp(.36+1.85*shade,.36,1.24);
 }
 #endif
 albedo*=_BaseColor.rgb;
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
    float4 latest=_Fracture;
    latest.z*=lerp(.62,1,smoothstep(0,.14,_Time.y-_HitTime));
    if(latest.w>=4){
       albedo=tear(albedo,i.rest,_FirstScar,latest.z);
       if(_MiddleScar.w>0) albedo=tear(albedo,i.rest,_MiddleScar,latest.z);
       if(latest.w>0 && any(abs(latest.xy-_FirstScar.xy)>.001) && any(abs(latest.xy-_MiddleScar.xy)>.001))
           albedo=tear(albedo,i.rest,latest,latest.z);
    }else if(latest.w==2){
       albedo*=1-.22*latest.z;
       albedo=dent(albedo,local,_FirstScar,latest.z);
       if(_MiddleScar.w>0) albedo=dent(albedo,local,_MiddleScar,latest.z);
       albedo=dent(albedo,local,latest,latest.z);
    }else{
    if(latest.w==3){
       albedo*=1-.23*latest.z;
       local.y*=2.5;
       latest.y*=2.5;
    }
    float4 first=_FirstScar;
    if(latest.w==3) first.y*=2.5;
    float damage=max(crack(local,latest),crack(local,first));
    float lip=crack(local+float2(.0035,.004),latest);
    albedo=lerp(albedo,half3(.78,.63,.46),lip*.52);
    albedo=lerp(albedo,half3(.019,.012,.009),damage*.97);
    }
 }
 half3 tone=lerp(half3(.62,.69,.8),half3(1.12,1.06,.99),(.7*smoothstep(-.13,.02,d)+.3*saturate(d))*l.shadowAttenuation);
 // Keep painted masonry legible on the unlit side of the course.
 tone=lerp(tone,half3(1.02,1.0,.98),_Stone);
 half3 c=albedo*tone;
 if(_Studio>0){
    half rim=1-smoothstep(.16,.61,v);
    c=c*half3(1.09,1.06,1.04)+rim*rim*half3(.55,.29,.095)*saturate(n.y*.6-n.x*.75+.17);
 }
 c=lerp(c,half3(.012,.018,.028),_Ink*(1-smoothstep(.08,.23,v)));
 return half4(MixFog(c,i.fog),1);}
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
