// Bruma del bar (sesion 23): haces de luz falsos bajo focos y colgantes, y motas de polvo. Aditivo, sin escribir
// profundidad: suma color sobre lo que hay detras. El haz se desvanece hacia la punta (uv.y), hacia los bordes vistos de
// costado (fresnel invertido) y al acercarse a superficies opacas (fundido suave contra el suelo y las paredes, si la
// camara tiene textura de profundidad). Sin luces ni sombras: solo presentacion.
Shader "UncleExtraction/Haze"
{
    Properties
    {
        _MainTex ("Mask (particulas)", 2D) = "white" {}
        _Color ("Color", Color) = (1, 0.75, 0.45, 1)
        _Intensity ("Intensity", Float) = 0.12
        _EdgePower ("Edge softness", Float) = 2.0
        _UseMask ("Use mask texture", Float) = 0
        _NearFade ("Near camera fade (m)", Float) = 1.2
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Lighting Off Cull Off ZWrite Off ZTest LEqual
        Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; float dist : TEXCOORD3; UNITY_FOG_COORDS(4) };
            sampler2D _MainTex; float4 _MainTex_ST; float4 _Color; float _Intensity, _EdgePower, _UseMask, _NearFade;
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal); o.v = _WorldSpaceCameraPos - wp; o.dist = length(o.v);
                UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                half a;
                if (_UseMask > 0.5) a = tex2D(_MainTex, i.uv).a;
                else
                {
                    float facing = abs(dot(normalize(i.n), normalize(i.v)));   // 1 = de frente, 0 = borde rasante
                    a = pow(saturate(facing), _EdgePower) * saturate(1.0 - i.uv.y) * saturate(i.uv.y * 6.0);
                }
                a *= saturate((i.dist - 0.3) / max(_NearFade, 0.01));        // no empaña la camara al atravesarlo
                half4 c = half4(_Color.rgb * i.color.rgb * (_Intensity * a * i.color.a), 0);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, half4(0, 0, 0, 0));
                return c;
            }
            ENDCG
        }
    }
}
