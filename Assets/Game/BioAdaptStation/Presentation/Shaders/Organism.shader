Shader "BioAdaptStation/Chalk Organism"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float4 shape:TEXCOORD1; float4 state:TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float4 shape:TEXCOORD1; float4 state:TEXCOORD2; float4 local:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            fixed4 _Color;
            float4 _ClipRect;
            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.local=v.vertex; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.shape=v.shape; o.state=v.state; o.color=v.color*_Color; return o;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float circle(float2 p, float2 center, float radius) { return length(p-center)-radius; }
            float roundBox(float2 p,float2 halfSize,float radius) { float2 q=abs(p)-halfSize+radius; return min(max(q.x,q.y),0)+length(max(q,0))-radius; }
            fixed4 frag(v2f i):SV_Target
            {
                float2 p=(i.uv-.5)*2;
                float kind=i.shape.x, seed=i.shape.y, infectionFlash=i.shape.w, adapted=i.state.x, crying=i.state.y, pulse=i.state.z, clock=i.state.w;
                float infected=kind>7.5 ? 1-adapted : 0;
                float angle=atan2(p.y,p.x);
                float warp=sin(angle*5+seed)*.014+sin(angle*9-seed*2)*.009;
                float distance=length(p*float2(.99,1.04))-.55-warp;
                if(kind<1.5)
                    distance=length(p)-.43-sin(angle*3+seed)*.085-sin(angle*6-seed)*.014;
                else if(kind<2.5)
                    distance=roundBox(p+float2(sin(p.y*5+seed)*.025,0),float2(.48,.48),.23)-warp;
                else if(kind<3.5)
                    distance=length(p)-(.43+.10*cos(angle*3+1.6)) - warp;
                else if(kind>4.5 && kind<5.5)
                {
                    distance=length((p-float2(0,.18))*float2(1.07,.92))-.45-warp;
                    for(int k=0;k<4;k++)
                    {
                        float x=(k-1.5)*.19;
                        float2 leg=p-float2(x+sin(p.y*8+clock*2+seed+k)*.047,-.36);
                        float legDistance=roundBox(leg,float2(.07,.25),.07);
                        distance=min(distance,legDistance);
                    }
                }
                else if(kind>5.5 && kind<6.5)
                {
                    distance=length(p*float2(1.1,1))-.53-warp;
                    distance=min(distance,circle(p,float2(-.29,.43),.14));
                    distance=min(distance,circle(p,float2(.29,.43),.14));
                }
                else if(kind>6.5 && kind<7.5)
                {
                    distance=length((p-float2(0,-.06))*float2(1,1.06))-.39-warp;
                    distance=min(distance,circle(p,float2(0,.35),.11));
                }
                else if(kind>7.5)
                    distance=length(p)-.45-.057*cos(angle*8+seed)-warp;
                float aa=max(fwidth(distance)*.9,.012);
                float fill=1-smoothstep(-aa,aa,distance);
                float rim=exp(-abs(distance+.025)*38);
                float glow=exp(-max(distance,0)*10)*(1-fill);
                float grain=hash(floor(i.uv*140)+seed);
                float brightness=.36+.035*sin(p.x*3+p.y*2+seed)+.026*(grain-.5);
                if(kind<1.5) brightness=.95;
                if(kind>7.5) brightness=.075+.025*grain;
                brightness=lerp(brightness,.98,adapted)+pulse*.065;
                float edgeShade=saturate(distance+.13)*.36;
                float3 rgb=(brightness-edgeShade+rim*.05).xxx;
                rgb+=rim*infected*.66;
                float eyeWidth=kind>6.5 && kind<7.5 ? .085 : .125;
                float eyeY=kind>4.5 && kind<5.5 ? .22 : .065;
                float eyes=min(circle(p,float2(-eyeWidth,eyeY),.046),circle(p,float2(eyeWidth,eyeY),.046));
                float eyeFill=1-smoothstep(-.009,.009,eyes);
                if(kind>1.5) rgb=lerp(rgb,float3(.10,.115,.108),eyeFill*fill);
                float mouth=circle(p,float2(0,-.085),.027);
                if(kind>1.5) rgb=lerp(rgb,float3(.2,.21,.2),(1-smoothstep(-.007,.007,mouth))*fill*.8);
                if(kind<1.5)
                {
                    float nucleus=circle(p,float2(-.06,.015),.105);
                    rgb+=exp(-abs(nucleus)*25)*.07;
                }
                if(infected>.5)
                {
                    float spores=0;
                    for(int s=0;s<8;s++)
                    {
                        float a=s*6.283185/8+seed;
                        float2 pos=float2(cos(a),sin(a))*.29;
                        spores=max(spores,1-smoothstep(.046,.066,length(p-pos)));
                    }
                    rgb=lerp(rgb,.88.xxx,spores*fill);
                    rgb=lerp(rgb,.98.xxx,smoothstep(.15,.9,infectionFlash)*fill);
                }
                if(crying>.5)
                {
                    float tears=1-smoothstep(.015,.03,abs(abs(p.x)-eyeWidth));
                    tears*=step(-.17,p.y)*step(-.015,p.y);
                    rgb=lerp(rgb,1,tears*.7);
                }
                float breathing=.5+.5*sin(clock*2.4+seed);
                float adaptedOutline=(1-smoothstep(.012,.042,abs(distance-.045)))*(1-fill)*adapted;
                float adaptedGlow=exp(-max(distance,0)*6.5)*(1-fill)*adapted*(.42+breathing*.07);
                float2 sparklePosition=p-float2(.63,.57);
                float sparkle=1-smoothstep(.018,.028,abs(sparklePosition.x)*abs(sparklePosition.y)*7+dot(sparklePosition,sparklePosition)*.32);
                sparkle*=1-smoothstep(.19,.23,length(sparklePosition));
                float adaptedMarker=sparkle*adapted;
                float infectionRadius=.67+sin(clock*3+seed)*.018;
                float infectionRing=(1-smoothstep(.018,.045,abs(length(p)-infectionRadius)))*smoothstep(-.1,.22,cos(angle*8+seed))*infected;
                float alpha=fill+glow*(kind<1.5 ? .36 : .03)+glow*pulse*.12;
                alpha+=adaptedOutline*.68+adaptedGlow+adaptedMarker+infectionRing*.82;
                rgb=lerp(rgb,float3(.92,.94,.92),1-fill);
                rgb=lerp(rgb,1,adaptedMarker);
                fixed4 result=fixed4(rgb,alpha)*i.color;
                #ifdef UNITY_UI_CLIP_RECT
                result.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(result.a-.001);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
