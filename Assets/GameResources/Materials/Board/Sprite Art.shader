Shader "BioAdaptStation/Sprite Art"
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
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float4 state:TEXCOORD1; };
            struct v2f { float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float4 state:TEXCOORD1; float4 local:TEXCOORD2; };
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            float4 _ClipRect;
            v2f vert(appdata v)
            {
                v2f o;
                o.local=v.vertex;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.color=v.color*_Color;
                o.uv=v.uv;
                o.state=v.state;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 source=tex2D(_MainTex,i.uv);
                float2 offset=_MainTex_TexelSize.xy*2;
                float edge=max(max(tex2D(_MainTex,i.uv+float2(offset.x,0)).a,tex2D(_MainTex,i.uv-float2(offset.x,0)).a),max(tex2D(_MainTex,i.uv+float2(0,offset.y)).a,tex2D(_MainTex,i.uv-float2(0,offset.y)).a));
                float halo=max(0,edge-source.a)*saturate(i.state.x)*.55;
                float3 glow=i.state.z>1.5 ? float3(1,.34,.52) : i.state.z>.5 ? float3(.58,1,.08) : float3(.24,.65,.9);
                float alpha=saturate(source.a+halo);
                float3 rgb=(source.rgb*source.a+glow*halo)/max(alpha,.0001);
                rgb=lerp(rgb,1,saturate(i.state.y)*.94);
                fixed4 result=fixed4(rgb*i.color.rgb,alpha*i.color.a);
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
