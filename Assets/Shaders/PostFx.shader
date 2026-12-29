Shader "Hidden/DragonBlaze/PostFx"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;
    float _BloomThreshold;
    float _BloomKnee;
    float _BloomIntensity;
    float _BloomRadius;
    float _Exposure;
    float _Contrast;
    float _Saturation;
    float _Vignette;
    float _VignetteSoftness;
    float _Grain;
    float _GrainSeed;
    float4 _Tint;
    float4 _Lift;
    float4 _VignetteColor;

    struct v2f
    {
        float4 pos : SV_POSITION;
        float2 uv : TEXCOORD0;
    };

    v2f vert(appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord;
        return o;
    }

    float Luma(float3 c)
    {
        return dot(c, float3(0.2126, 0.7152, 0.0722));
    }

    // Pass 0: bright-pass downsample source for bloom.
    fixed4 fragBright(v2f i) : SV_Target
    {
        float3 c = tex2D(_MainTex, i.uv).rgb;
        float br = max(c.r, max(c.g, c.b));
        float soft = clamp((br - _BloomThreshold + _BloomKnee) / max(2.0 * _BloomKnee, 1e-4), 0.0, 1.0);
        soft = soft * soft * _BloomKnee;
        float contrib = max(soft, br - _BloomThreshold) / max(br, 1e-4);
        return fixed4(c * contrib, 1.0);
    }

    // Pass 1: separable horizontal blur.
    fixed4 fragBlurH(v2f i) : SV_Target
    {
        float2 d = float2(_MainTex_TexelSize.x * _BloomRadius, 0.0);
        float3 c = tex2D(_MainTex, i.uv).rgb * 0.2270270270;
        c += (tex2D(_MainTex, i.uv + d * 1.3846153846).rgb + tex2D(_MainTex, i.uv - d * 1.3846153846).rgb) * 0.3162162162;
        c += (tex2D(_MainTex, i.uv + d * 3.2307692308).rgb + tex2D(_MainTex, i.uv - d * 3.2307692308).rgb) * 0.0702702703;
        return fixed4(c, 1.0);
    }

    // Pass 2: separable vertical blur.
    fixed4 fragBlurV(v2f i) : SV_Target
    {
        float2 d = float2(0.0, _MainTex_TexelSize.y * _BloomRadius);
        float3 c = tex2D(_MainTex, i.uv).rgb * 0.2270270270;
        c += (tex2D(_MainTex, i.uv + d * 1.3846153846).rgb + tex2D(_MainTex, i.uv - d * 1.3846153846).rgb) * 0.3162162162;
        c += (tex2D(_MainTex, i.uv + d * 3.2307692308).rgb + tex2D(_MainTex, i.uv - d * 3.2307692308).rgb) * 0.0702702703;
        return fixed4(c, 1.0);
    }

    // Pass 3: bloom composite + color grading + vignette + film grain.
    fixed4 fragComposite(v2f i) : SV_Target
    {
        float3 c = tex2D(_MainTex, i.uv).rgb;
        float3 bloom = tex2D(_BloomTex, i.uv).rgb;
        c += bloom * _BloomIntensity;

        c *= _Exposure;
        c *= _Tint.rgb;

        float l = Luma(c);
        c = lerp(float3(l, l, l), c, _Saturation);
        c = (c - 0.5) * _Contrast + 0.5;
        c += _Lift.rgb * (1.0 - saturate(l));

        float2 p = i.uv - 0.5;
        float v = saturate(length(p * float2(1.0, 0.85)) * 1.42);
        float vig = smoothstep(max(1.0 - _VignetteSoftness, 1e-3), 1.0, v) * _Vignette;
        c = lerp(c, _VignetteColor.rgb, vig);

        float n = frac(sin(dot(i.uv * _ScreenParams.xy + _GrainSeed, float2(12.9898, 78.233))) * 43758.5453) - 0.5;
        c += n * _Grain;

        return fixed4(max(c, 0.0), 1.0);
    }
    ENDCG

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBright
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBlurH
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBlurV
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragComposite
            ENDCG
        }
    }
    Fallback Off
}
