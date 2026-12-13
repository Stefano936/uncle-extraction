// Cielo de noche de la calle (sesion 25). Antes era el cielo procedural de Unity con poca exposicion: un azul plano.
// Ahora: degrade de anil en el cenit a un azul mas claro, resplandor calido de ciudad pegado al horizonte (luz de sodio
// que rebota en la bruma), estrellas escasas y quietas (sin titilar: no distraen) que se apagan cerca del horizonte, y
// una luna con halo en la direccion de la luz de luna de la escena (_MoonDir lo pone el constructor). Solo presentacion:
// no ilumina nada (la luz ambiente de la escena es Trilight, no sale del cielo).
Shader "UncleExtraction/NightSky"
{
    Properties
    {
        _ZenithColor ("Zenith", Color) = (0.035, 0.045, 0.1, 1)
        _MidColor ("Above the horizon", Color) = (0.085, 0.1, 0.19, 1)
        _GlowColor ("City glow", Color) = (0.42, 0.24, 0.13, 1)
        _GlowHeight ("City glow height", Float) = 0.11
        _GroundColor ("Below the horizon", Color) = (0.03, 0.03, 0.045, 1)
        _StarDensity ("Star density", Range(0, 0.02)) = 0.0035
        _StarBrightness ("Star brightness", Float) = 0.9
        _MoonDir ("Moon direction", Vector) = (-0.5, 0.62, 0.6, 0)
        _MoonColor ("Moon", Color) = (0.95, 0.93, 0.85, 1)
        _MoonSize ("Moon radius (deg)", Float) = 1.25
        _HaloColor ("Moon halo", Color) = (0.25, 0.3, 0.45, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            float4 _ZenithColor, _MidColor, _GlowColor, _GroundColor, _MoonColor, _HaloColor, _MoonDir;
            float _GlowHeight, _StarDensity, _StarBrightness, _MoonSize;

            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }

            float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise2(float2 q)
            {   // ruido de valor suave para las manchas de la luna
                float2 c = floor(q), f = frac(q); f = f * f * (3.0 - 2.0 * f);
                float a = Hash(float3(c, 1.0)), b = Hash(float3(c + float2(1, 0), 1.0)), e = Hash(float3(c + float2(0, 1), 1.0)), g = Hash(float3(c + 1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(e, g, f.x), f.y);
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y, up = saturate(h);
                // degrade: azul claro sobre el horizonte que sube a anil; resplandor de ciudad que cae rapido con la altura
                float3 col = lerp(_MidColor.rgb, _ZenithColor.rgb, smoothstep(0.02, 0.7, up));
                col += _GlowColor.rgb * exp(-up / max(_GlowHeight, 1e-3));
                // debajo del horizonte (casi siempre tapado por los edificios): oscuro, sin corte duro
                col = lerp(col, _GroundColor.rgb, saturate(-h * 6.0));

                // estrellas: una celda de una grilla sobre la esfera; pocas celdas tienen una, con brillo y lugar al azar
                float3 p = d * 260.0, cell = floor(p);
                float r = Hash(cell);
                if (r > 1.0 - _StarDensity)
                {
                    float3 at = (float3(Hash(cell + 3.1), Hash(cell + 7.7), Hash(cell + 11.3)) - 0.5) * 0.5;
                    float k = smoothstep(0.32, 0.0, length(frac(p) - 0.5 - at));
                    float tint = Hash(cell + 19.0);
                    float3 star = lerp(float3(0.75, 0.82, 1.0), float3(1.0, 0.9, 0.75), tint) * (0.35 + 0.65 * Hash(cell + 23.0));
                    col += star * k * _StarBrightness * smoothstep(0.12, 0.45, h); // la bruma de la ciudad las tapa abajo
                }

                // luna: disco con borde suave, manchas (mares) y halo frio
                float3 md = normalize(_MoonDir.xyz);
                float m = dot(d, md);
                float c0 = cos(radians(_MoonSize)), c1 = cos(radians(_MoonSize * 0.85));
                float disc = smoothstep(c0, c1, m);
                float3 mt = normalize(cross(md, float3(0, 1, 0.001))), mb = cross(mt, md);
                float2 mq = float2(dot(d, mt), dot(d, mb)) / max(radians(_MoonSize), 1e-4);  // -1..1 sobre el disco
                float maria = Noise2(mq * 2.3 + 4.1) * 0.6 + Noise2(mq * 5.1 + 9.7) * 0.4;
                float3 moon = _MoonColor.rgb * (1.0 - 0.28 * smoothstep(0.45, 0.75, maria));
                float halo = pow(saturate(m), 900.0) * 0.5 + pow(saturate(m), 60.0) * 0.16;
                col = col * (1.0 - disc) + moon * disc * 0.78 + _HaloColor.rgb * halo; // sin saturar: se ven los mares
                return half4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
