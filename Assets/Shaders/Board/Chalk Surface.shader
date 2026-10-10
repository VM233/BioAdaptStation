Shader "BioAdaptStation/Chalk Surface"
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
            fixed4 _Color; float4 _ClipRect;
            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.local=v.vertex; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.shape=v.shape; o.state=v.state; o.color=v.color*_Color; return o;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            float roundBox(float2 p,float2 b,float r) { float2 q=abs(p)-b+r; return min(max(q.x,q.y),0)+length(max(q,0))-r; }
            float segment(float2 p,float2 a,float2 b) { float2 delta=b-a; return length(p-a-delta*saturate(dot(p-a,delta)/dot(delta,delta))); }
            fixed4 frag(v2f i):SV_Target
            {
                float2 p=(i.uv-.5)*2; float style=i.shape.x, seed=i.shape.y, aspect=max(i.shape.z,.1), progress=i.state.x;
                float grain=hash(floor(i.uv*600)+seed);
                float wobble=(sin(p.x*39+seed)+sin(p.y*35-seed)+sin(p.x*17+p.y*21))*.0025;
                float2 q=p*float2(aspect,1);
                if(style<.5)
                {
                    float clock=i.state.w;
                    float horizontal=sin(p.y*7+clock*1.7+p.x*2.2+seed)*.7+sin(p.y*14-clock*2.3-p.x*1.4-seed)*.3;
                    float vertical=sin(p.x*6.5-clock*1.5+p.y*2.3+seed*.7)*.7+sin(p.x*13+clock*2.1-p.y*1.7+seed)*.3;
                    q-=float2(horizontal*aspect,vertical)*i.state.x;
                    q-=q*i.state.y*.038;
                }
                float distance=roundBox(q,float2(aspect*.94,.94),style<.5 ? .18 : .085)+wobble;
                float aa=max(fwidth(distance),.003);
                float fill=1-smoothstep(-aa,aa,distance);
                float3 rgb; float alpha;
                if(style<.5)
                {
                    float inner=roundBox(q,float2(aspect*.86,.855),.11)+wobble;
                    float edge=exp(-abs(distance+.03)*65);
                    float broad=exp(-max(distance,0)*45);
                    float surface=.15+.018*(grain-.5)+.022*(p.y+.3);
                    float border=(1-smoothstep(-.004,.004,inner))*fill;
                    float flow=sin(p.y*8+p.x*6-i.state.w*2.4)*.012*saturate(i.state.x*50);
                    rgb=(surface+edge*(.08+flow)-border*.045).xxx;
                    alpha=fill+broad*(1-fill)*.15;
                }
                else if(style<1.5)
                {
                    float inset=roundBox(q,float2(aspect*.9,.9),.065)+wobble;
                    float rim=exp(-abs(inset)*65);
                    float scribble=sin(p.x*60+seed)*sin(p.y*77-seed)*.004;
                    float drift=sin(i.state.w*1.3+seed+p.y*3)*.01;
                    rgb=(.235+.013*(grain-.5)+.01*sin(seed)+.013*p.y+rim*.035+scribble+drift).xxx;
                    alpha=fill;
                }
                else if(style<2.5)
                {
                    float edge=exp(-abs(distance+.023)*95);
                    float corner=saturate((abs(p.x)+abs(p.y)-1.20)*4);
                    float ring=1-smoothstep(.012,.028,abs(distance+.024));
                    float glow=exp(-abs(distance+.024)*24)*.17;
                    rgb=(.84+corner*.16).xxx;
                    alpha=ring*(.4+progress*.55)+glow;
                    alpha+=fill*.018;
                    rgb=lerp(rgb,.44.xxx,saturate(i.state.y));
                }
                else if(style<3.5)
                {
                    float band=exp(-p.y*p.y*7);
                    float sweep=exp(-pow((i.uv.x-progress)*5,2));
                    rgb=.96.xxx; alpha=band*(.13+sweep*.48)*(1-smoothstep(.85,1,abs(p.x)));
                }
                else if(style<4.5)
                {
                    float radius=.63+progress*.19; float ring=1-smoothstep(.012,.045,abs(length(p)-radius));
                    rgb=.93.xxx; alpha=ring*.72+exp(-abs(length(p)-radius)*24)*.13;
                }
                else if(style<5.5)
                {
                    float star=min(abs(p.x)+abs(p.y),min(abs(p.x)*.7+abs(p.y)*2,abs(p.x)*2+abs(p.y)*.7));
                    alpha=(1-smoothstep(.22,.55,star))*.9; rgb=.98.xxx;
                }
                else if(style<6.5)
                {
                    float angle=atan2(p.y,p.x);
                    float radius=.64+progress*.13+sin(angle*8+seed)*.035;
                    float ring=1-smoothstep(.018,.055,abs(length(p)-radius));
                    float breaks=smoothstep(-.25,.08,cos(angle*8+seed));
                    rgb=.98.xxx; alpha=ring*breaks*.9;
                }
                else if(style<7.5)
                {
                    float radius=length(p);
                    float ring=1-smoothstep(.025,.11,abs(radius-.53));
                    rgb=lerp(.045.xxx,.96.xxx,ring);
                    alpha=1-smoothstep(.58,.68,radius);
                }
                else if(style<8.5)
                {
                    float count=max(seed,1);
                    float spacing=min(1.7*aspect/count,1.1);
                    float index=clamp(floor(q.x/spacing+(count-1)*.5+.5),0,count-1);
                    float2 center=float2((index-(count-1)*.5)*spacing,0);
                    float dot=1-smoothstep(.22,.32,length(q-center));
                    float filled=1-step(progress,index);
                    rgb=lerp(.36.xxx,.98.xxx,filled);
                    alpha=dot*lerp(.7,1,filled);
                }
                else if(style<9.5)
                {
                    float2 cell=floor((p+1)*float2(1.5,1));
                    float index=clamp(cell.x,0,2)+clamp(cell.y,0,1)*3;
                    float code=fmod(max(seed-1,0)*5+5,63)+1;
                    float bit=fmod(floor(code/pow(2,index)),2);
                    float2 center=float2((clamp(cell.x,0,2)-1)*.57,(clamp(cell.y,0,1)-.5)*.69);
                    float dot=1-smoothstep(.15,.23,length(p-center));
                    rgb=.98.xxx; alpha=dot*bit;
                }
                else if(style<10.5)
                {
                    float arrow=min(segment(p,float2(-.48,0),float2(.48,0)),min(segment(p,float2(.15,.34),float2(.48,0)),segment(p,float2(.15,-.34),float2(.48,0))));
                    float ring=1-smoothstep(.015,.045,abs(distance+.024));
                    rgb=.98.xxx; alpha=max(1-smoothstep(.035,.075,arrow),ring*.7);
                }
                else if(style<11.5)
                {
                    float arc=(1-smoothstep(.035,.075,abs(length(p)-.48)))*(1-step(.16,p.x)*step(.3,p.y));
                    float arrow=min(segment(p,float2(.14,.49),float2(.56,.49)),segment(p,float2(.56,.49),float2(.56,.1)));
                    float ring=1-smoothstep(.015,.045,abs(distance+.024));
                    rgb=.98.xxx; alpha=max(max(arc,1-smoothstep(.035,.075,arrow)),ring*.7);
                }
                else
                {
                    float cross=min(segment(p,float2(-.4,-.4),float2(.4,.4)),segment(p,float2(-.4,.4),float2(.4,-.4)));
                    rgb=.98.xxx; alpha=1-smoothstep(.04,.08,cross);
                }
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
