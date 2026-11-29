// Highlight overlay drawn on top of a part: inflated fresnel rim plus an optional flat fill (used for hover, slot ghosts and the thermal view).
Shader "Hamaabada/Rim"
{
    Properties
    {
        _Color ("Rim color", Color) = (0.2, 1, 0.9, 1)
        _Fill ("Fill amount", Range(0,1)) = 0.08
        _Power ("Rim power", Range(0.5,8)) = 2.5
        _Inflate ("Inflate", Float) = 0.0006
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Rim"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; half _Fill; half _Power; float _Inflate;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; };
            V vert(A i)
            {
                V o;
                float3 w = TransformObjectToWorld(i.pos.xyz);
                float3 n = TransformObjectToWorldNormal(i.n);
                w += n * _Inflate;
                o.pos = TransformWorldToHClip(w);
                o.n = n; o.v = GetWorldSpaceViewDir(w);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                half f = pow(1 - saturate(abs(dot(normalize(i.n), normalize(i.v)))), _Power);
                half a = saturate(f + _Fill) * _Color.a;
                return half4(_Color.rgb, a);
            }
            ENDHLSL
        }
    }
}
