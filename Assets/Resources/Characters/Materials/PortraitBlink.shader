Shader "TiemVa/PortraitBlink"
{
    Properties
    {
        [PerRendererData] _MainTex ("Portrait",2D)="white"{}
        _Color("Tint",Color)=(1,1,1,1)
        _EyeL("Left eye",Vector)=(0,0,0,0)
        _EyeR("Right eye",Vector)=(0,0,0,0)
        _Blink("Blink",Vector)=(0,0,0,0)
        _EyeTilt("Eye tilt",Float)=0
        _StencilComp("Stencil Comparison",Float)=8
        _Stencil("Stencil ID",Float)=0
        _StencilOp("Stencil Operation",Float)=0
        _StencilWriteMask("Stencil Write Mask",Float)=255
        _StencilReadMask("Stencil Read Mask",Float)=255
        _ColorMask("Color Mask",Float)=15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip("Use Alpha Clip",Float)=0
    }
    SubShader
    {
        Tags{"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False"}
        Stencil{Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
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
            struct appdata{float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            struct v2f{float4 vertex:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float4 world:TEXCOORD1;};
            sampler2D _MainTex;fixed4 _Color;float4 _ClipRect,_EyeL,_EyeR,_Blink;float _EyeTilt;
            v2f vert(appdata v){v2f o;o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color*_Color;o.uv=v.uv;return o;}
            fixed4 CloseEye(fixed4 baseColor,float2 uv,float4 eye,float blink)
            {
                if(eye.z<.001||blink<.005)return baseColor;
                float2 delta=uv-eye.xy;
                float s=sin(_EyeTilt),c=cos(_EyeTilt);
                float2 p=float2(c*delta.x+s*delta.y,-s*delta.x+c*delta.y)/eye.zw;
                float silhouette=1-smoothstep(.90,1.10,dot(p,p));
                float lid=smoothstep(1.0-blink*2.1-.12,1.0-blink*2.1+.12,p.y)*silhouette;
                fixed4 skin=tex2D(_MainTex,eye.xy+float2(eye.z*.55,-eye.w*2.3));
                skin.rgb*=1.025;
                float lineY=-.25+.32*p.x*p.x;
                float lash=(1-smoothstep(.08,.18,abs(p.y-lineY)))*(1-smoothstep(.70,1.0,abs(p.x)))*smoothstep(.70,.98,blink);
                fixed3 eyelid=lerp(skin.rgb,skin.rgb*float3(.36,.25,.23),lash);
                baseColor.rgb=lerp(baseColor.rgb,eyelid,lid);
                return baseColor;
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 col=tex2D(_MainTex,i.uv);
                col=CloseEye(col,i.uv,_EyeL,_Blink.x);col=CloseEye(col,i.uv,_EyeR,_Blink.y);col*=i.color;
                #ifdef UNITY_UI_CLIP_RECT
                col.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(col.a-.001);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
