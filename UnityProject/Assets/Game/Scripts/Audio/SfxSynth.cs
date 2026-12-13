using System.Collections.Generic;
using UnityEngine;

namespace UncleExtraction
{
    /// Efectos de sonido sintetizados por el juego (procedencia propia, sin archivos de terceros; CREDITS_ASSETS.md).
    /// Son provisionales pero funcionales: cada ataque tiene una senal distinta en ritmo y altura (no solo volumen),
    /// para reconocerla sin mirar (biblia 03, seccion 08: «las senales de peligro tambien usan sonido»).
    /// Deterministas (semilla fija): el mismo id da siempre la misma forma de onda.
    public static class SfxSynth
    {
        public const int Rate = 44100;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        public static readonly string[] Ids = { "grab", "release", "release_neutral", "impact", "whoosh", "cue_slap", "cue_push", "cue_kick", "cue_shake", "van_close", "door_creak", "success", "timeout", "ui", "ping", "grab_try", "slip", "strain", "cart_roll", "cart_bump", "latch", "ambience", "win_sting", "clink", "glass_crash", "bell", "grab_reject", "grab_far", "van_blocked",
            "step_tile_0", "step_tile_1", "step_tile_2", "step_street_0", "step_street_1", "step_street_2", "step_van_0", "step_van_1", "step_van_2", "drag_scrape", "street_night", "van_idle" };

        public static AudioClip Get(string id)
        {
            if (cache.TryGetValue(id, out var c) && c) return c;
            float[] d = Make(id);
            float peak = 0f; foreach (var v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
            if (peak > 0.9f) for (int i = 0; i < d.Length; i++) d[i] *= 0.9f / peak; // sin saturar (el impacto sumaba 1,13)
            c = AudioClip.Create("sfx_" + id, d.Length, 1, Rate, false); c.SetData(d, 0);
            cache[id] = c; return c;
        }

        static float[] Buf(float seconds) => new float[Mathf.Max(1, (int)(seconds * Rate))];
        static float Env(float t, float a, float dur) => t < a ? t / a : Mathf.Exp(-5f * (t - a) / Mathf.Max(0.01f, dur - a));

        static float[] Make(string id)
        {
            var rng = new System.Random(id.GetHashCode());
            float N() => (float)(rng.NextDouble() * 2.0 - 1.0);
            float[] b; float lp = 0f;
            // ---- sesion 25: pasos (tres variantes por piso; la semilla sale del id) y raspado del arrastre ----
            if (id.StartsWith("step_")) return Step(id.Substring(5, id.LastIndexOf('_') - 5), rng);
            if (id == "drag_scrape") return DragScrape(rng);
            if (id == "street_night") return StreetNight(rng);
            if (id == "van_idle") return VanIdle(rng);
            switch (id)
            {
                case "grab":   // tela que se tensa: ruido filtrado corto
                    b = Buf(0.12f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; lp += 0.25f * (N() - lp); b[i] = lp * Env(t, 0.01f, 0.12f) * 0.8f; } break;
                case "release": // soltar: chasquido mas agudo
                    b = Buf(0.08f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; lp += 0.6f * (N() - lp); b[i] = lp * Env(t, 0.003f, 0.08f) * 0.5f; } break;
                case "release_neutral": // roce breve sin el chasquido ni el barrido del resbalon
                    b = Buf(0.105f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; lp += 0.18f * (N() - lp); b[i] = lp * Env(t, 0.012f, 0.105f) * 0.65f; } break;
                case "impact": // golpe seco exagerado (sin sonido de lesion): seno grave + ruido
                    b = Buf(0.35f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; float f = Mathf.Lerp(120f, 55f, t / 0.35f); b[i] = (Mathf.Sin(2 * Mathf.PI * f * t) * 0.9f + N() * 0.35f * Mathf.Exp(-30f * t)) * Env(t, 0.004f, 0.35f); } break;
                case "whoosh": // golpe lanzado: barrido de ruido
                    b = Buf(0.25f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; float k = Mathf.Lerp(0.05f, 0.5f, t / 0.25f); lp += k * (N() - lp); b[i] = lp * Mathf.Sin(Mathf.PI * t / 0.25f) * 0.7f; } break;
                case "cue_slap": b = Tones(new[] { 880f, 1320f }, 0.09f, 0.04f); break;              // dos notas agudas rapidas
                case "cue_push": b = Sweep(180f, 360f, 0.45f); break;                                  // subida grave larga
                case "cue_kick": b = Tones(new[] { 440f, 330f, 440f }, 0.1f, 0.03f); break;            // tres notas medias
                case "cue_shake": b = Tremolo(520f, 14f, 0.5f); break;                                 // vibrato rapido
                case "van_close": b = Buf(0.5f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; b[i] = (Mathf.Sin(2 * Mathf.PI * 70f * t) + 0.4f * N() * Mathf.Exp(-40f * t)) * Env(t, 0.003f, 0.5f) * 0.9f; } break;
                case "door_creak": b = Buf(0.4f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; float f = 300f + 60f * Mathf.Sin(t * 30f); b[i] = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t)) * 0.12f * Mathf.Sin(Mathf.PI * t / 0.4f); } break;
                case "ping": b = Tones(new[] { 988f, 1318f }, 0.07f, 0.02f); break;                       // marcador de un compañero
                // ---- sesion 15: sensacion del agarre, del carrito y del cierre; ambiente de bar ----
                case "grab_try": b = Buf(0.09f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; lp += 0.25f * (N() - lp); b[i] = lp * Mathf.Sin(Mathf.PI * t / 0.09f) * 0.5f; } break; // roce de tela
                case "slip": { b = Buf(0.22f); float ph = 0f; for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; ph += 2 * Mathf.PI * Mathf.Lerp(1100f, 420f, t / 0.22f) / Rate; lp += 0.4f * (N() - lp); b[i] = (Mathf.Sin(ph) * 0.35f + lp * 0.25f) * Env(t, 0.004f, 0.22f); } break; } // se resbala
                case "strain": { b = Buf(0.55f); float ph = 0f; for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; float f = 105f + 14f * Mathf.Sin(t * 23f); ph += 2 * Mathf.PI * f / Rate; float saw = (ph / (2 * Mathf.PI)) % 1f * 2f - 1f; b[i] = saw * 0.22f * Mathf.Sin(Mathf.PI * t / 0.55f) * (0.7f + 0.3f * Mathf.Sin(t * 61f)); } break; } // tela que cruje
                case "cart_roll": { b = Buf(1.0f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; float tick = Mathf.Exp(-60f * ((t * 17f) % 1f) / 17f); lp += 0.08f * (N() - lp); b[i] = lp * 0.5f + N() * 0.12f * tick + Mathf.Sin(2 * Mathf.PI * 55f * t) * 0.08f; } break; } // ruedas y traqueteo (bucle)
                case "cart_bump": b = Buf(0.28f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; b[i] = (Mathf.Sin(2 * Mathf.PI * 85f * t) * 0.7f + N() * 0.35f * Mathf.Exp(-70f * t) + Mathf.Sin(2 * Mathf.PI * 1900f * t) * 0.08f * Mathf.Exp(-40f * t)) * Env(t, 0.002f, 0.28f); } break; // golpe contra el marco
                case "latch": b = Buf(0.42f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; float c1 = Mathf.Exp(-90f * t), c2 = t > 0.07f ? Mathf.Exp(-110f * (t - 0.07f)) : 0f; b[i] = (Mathf.Sin(2 * Mathf.PI * 2400f * t) * 0.4f + N() * 0.3f) * (c1 + c2) + Mathf.Sin(2 * Mathf.PI * 70f * t) * 0.6f * Env(t, 0.003f, 0.42f); } break; // pestillo: clac-clac y golpe
                case "ambience":
                {   // sesion 25: murmullo de bar de 16 s sin costura (antes 8 s con un bajon audible en cada vuelta): seis
                    // "voces" de ruido en la banda de la voz, cada una con su ritmo de silabas y sus pausas, vasos que suenan
                    // sueltos y un fondo grave de salon. Se calcula 2 s de mas y la cola se funde con el principio.
                    const float len = 16f, fade = 2f; b = Buf(len + fade); int n = (int)(len * Rate), f = (int)(fade * Rate);
                    for (int v = 0; v < 6; v++)
                    {
                        float center = 320f + v * 95f, a1 = Mathf.Exp(-2f * Mathf.PI * center * 0.7f / Rate), a2 = Mathf.Exp(-2f * Mathf.PI * center * 1.4f / Rate);
                        float syl = 3.2f + v * 0.55f, phase = (float)rng.NextDouble() * 6.28f, talk = 0f, l1 = 0f, l2 = 0f;
                        float nextSwitch = (float)rng.NextDouble() * 2f; bool speaking = rng.NextDouble() < 0.6;
                        for (int i = 0; i < b.Length; i++)
                        {
                            float t = i / (float)Rate;
                            if (t > nextSwitch) { speaking = !speaking; nextSwitch = t + (speaking ? 1.2f + (float)rng.NextDouble() * 2.5f : 0.4f + (float)rng.NextDouble() * 1.4f); }
                            talk += ((speaking ? 1f : 0.15f) - talk) * 0.0004f;
                            float x = N(); l1 = a1 * l1 + (1f - a1) * x; l2 = a2 * l2 + (1f - a2) * x;   // banda entre dos pasa-bajos
                            float s = Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * syl * t + phase + 1.7f * Mathf.Sin(0.9f * t + v)));
                            b[i] += (l1 - l2) * talk * (0.35f + 0.65f * s * s) * 2.2f;
                        }
                    }
                    float m1 = 0f, m2 = 0f;                                                                          // voces del otro lado del salon:
                    for (int i = 0; i < b.Length; i++) { m1 += 0.2f * (b[i] - m1); m2 += 0.2f * (m1 - m2); b[i] = m2 * 1.7f; } // sin siseo (~1,6 kHz)
                    for (int i = 0; i < b.Length; i++) { lp += 0.003f * (N() - lp); b[i] += lp * 0.9f; }           // fondo grave
                    for (int k = 0; k < 9; k++)
                    {   // vasos y botellas sueltos
                        int c0 = (int)((0.5f + k * 1.7f + (float)rng.NextDouble() * 1.1f) * Rate); float fr = 2300f + (float)rng.NextDouble() * 1600f, vol = 0.05f + (float)rng.NextDouble() * 0.07f;
                        for (int m = 0; m < 12000 && c0 + m < b.Length; m++) { float t = m / (float)Rate; b[c0 + m] += (Mathf.Sin(2 * Mathf.PI * fr * t) + 0.4f * Mathf.Sin(2 * Mathf.PI * fr * 2.76f * t)) * vol * Mathf.Exp(-22f * t); }
                    }
                    for (int i = 0; i < f; i++)
                    {   // costura: la cola entra fundida a potencia constante (un fundido lineal de dos tramos distintos baja a la mitad en el medio)
                        float w = i / (float)f * Mathf.PI * 0.5f; b[i] = b[i] * Mathf.Sin(w) + b[n + i] * Mathf.Cos(w);
                    }
                    var o = new float[n]; System.Array.Copy(b, o, n); b = o; break;
                }
                case "win_sting": { b = Buf(1.1f); float[] f = { 392f, 494f, 587f, 784f }; for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; float v = 0f; for (int k = 0; k < f.Length; k++) { float on = t - k * 0.06f; if (on > 0f) { float ph = 2 * Mathf.PI * f[k] * on; v += (Mathf.Sin(ph) + 0.35f * Mathf.Sin(2 * ph) + 0.15f * Mathf.Sin(3 * ph)) * Env(on, 0.01f, 1.0f) * 0.22f; } } b[i] = v; } break; } // remate breve
                case "clink": b = Buf(0.3f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; b[i] = (Mathf.Sin(2 * Mathf.PI * 3100f * t) * 0.4f + Mathf.Sin(2 * Mathf.PI * 4650f * t) * 0.2f) * Mathf.Exp(-22f * t); } break;
                case "glass_crash": b = Buf(0.9f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; float grit = N() * Mathf.Exp(-6f * t) * 0.5f; float ping = Mathf.Sin(2 * Mathf.PI * (2800f + 900f * Mathf.Sin(t * 40f)) * t) * 0.2f * Mathf.Exp(-9f * t); b[i] = grit + ping; } break;
                case "bell": b = Buf(1.6f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; float e = Mathf.Exp(-2.6f * t); b[i] = (Mathf.Sin(2 * Mathf.PI * 1760f * t) * 0.32f + Mathf.Sin(2 * Mathf.PI * 2640f * t) * 0.18f * Mathf.Exp(-4f * t) + Mathf.Sin(2 * Mathf.PI * 4230f * t) * 0.1f * Mathf.Exp(-7f * t)) * e + N() * 0.2f * Mathf.Exp(-160f * t); } break; // campana de mostrador (sesion 17)
                // ---- sesion 22: respuestas propias del agarre (UE-12) y del cierre cortado (UE-13) ----
                case "grab_reject": b = Buf(0.17f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; float k = t < 0.075f ? t : t - 0.075f; float hz = t < 0.075f ? 235f : 175f; lp += 0.3f * (N() - lp); b[i] = (Mathf.Sin(2 * Mathf.PI * hz * k) * 0.6f + lp * 0.35f * Mathf.Exp(-120f * k)) * Mathf.Min(1f, k / 0.002f) * Mathf.Exp(-48f * k); } break; // toc-toc seco que baja: «no»
                case "grab_far": b = Buf(0.17f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; float w = Mathf.Sin(Mathf.PI * t / 0.17f); float n = N(); lp += Mathf.Lerp(0.12f, 0.45f, w) * (n - lp); b[i] = (n - lp) * w * w * 0.3f; } break; // manotazo al aire: soplido agudo sin tela
                case "van_blocked": b = Buf(0.4f); for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; float k = t < 0.13f ? t : t - 0.13f; float g = t < 0.13f ? 1f : 0.6f; b[i] = g * (Mathf.Sin(2 * Mathf.PI * 118f * k) * 0.5f * Mathf.Exp(-16f * k) + (Mathf.Sin(2 * Mathf.PI * 347f * k) * 0.24f + Mathf.Sin(2 * Mathf.PI * 561f * k) * 0.16f) * Mathf.Exp(-24f * k) + N() * 0.25f * Mathf.Exp(-110f * k)) * Mathf.Min(1f, k / 0.002f); } break; // chapa que rebota dos veces
                case "success": b = Tones(new[] { 523f, 659f, 784f, 1046f }, 0.14f, 0.02f); break;
                case "timeout": b = Tones(new[] { 392f, 311f, 233f }, 0.22f, 0.04f); break;
                default: b = Tones(new[] { 1000f }, 0.03f, 0f); break;                               // ui
            }
            return b;
        }

        /// Un paso: golpe del taco (y apoyo de la punta) mas lo que suena el piso, con cuerpo en los medios (en un parlante
        /// chico un golpe grave solo no se oye). Baldosa: chasquido seco. Vereda: arenilla. Camioneta: madera hueca.
        static float[] Step(string floor, System.Random rng)
        {
            float N() => (float)(rng.NextDouble() * 2.0 - 1.0);
            float jit = 1f + 0.07f * N(), toeAt = 0.042f + 0.012f * (float)rng.NextDouble();
            var b = Buf(floor == "van" ? 0.3f : 0.2f); float hi = 0f, lo = 0f, last = 0f, ph = 0f, ph2 = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate, toe = t - toeAt;
                float n = N(); hi += 0.435f * (n - hi); lo += 0.095f * (n - lo); float band = hi - lo;   // ~700 Hz a 4 kHz
                float spark = hi - last; last = hi;
                float f = 112f * jit * (1f + 0.5f * Mathf.Exp(-60f * t)); ph += 2f * Mathf.PI * f / Rate;
                float thump = (Mathf.Sin(ph) + 0.35f * Mathf.Sin(2.4f * ph) * Mathf.Exp(-40f * t)) * Mathf.Exp(-45f * t) * 0.42f
                            + (toe > 0f ? Mathf.Sin(ph * 1.3f) * Mathf.Exp(-55f * toe) * 0.18f : 0f);
                float v;
                if (floor == "tile")
                    v = thump + band * (Mathf.Exp(-110f * t) * 1.5f + (toe > 0f ? Mathf.Exp(-140f * toe) * 0.75f : 0f)) + spark * Mathf.Exp(-260f * t) * 0.3f;
                else if (floor == "street")
                    v = thump * 0.9f + band * (Mathf.Exp(-42f * t) * 0.75f + (toe > 0f ? Mathf.Exp(-28f * toe) * 0.45f : 0f)) * (0.45f + 0.55f * Mathf.Abs(N()))
                        + spark * Mathf.Exp(-70f * t) * 0.15f;
                else
                {   // madera hueca: dos modos de la caja y el golpe en los medios
                    ph2 += 2f * Mathf.PI * 205f * jit / Rate;
                    v = thump * 1.1f + Mathf.Sin(ph2) * Mathf.Exp(-22f * t) * 0.34f + Mathf.Sin(ph2 * 2.07f) * Mathf.Exp(-30f * t) * 0.22f
                        + band * Mathf.Exp(-85f * t) * 0.9f + (toe > 0f ? Mathf.Sin(ph2 * 1.1f) * Mathf.Exp(-40f * toe) * 0.14f : 0f);
                }
                b[i] = v * Mathf.Clamp01(t / 0.0015f) * Mathf.Clamp01((b.Length - i) / 400f);
            }
            return b;
        }

        /// Cuerpo arrastrado por el piso: tela y suelas que rozan a tirones (medios, no siseo). Bucle de 2 s sin costura.
        static float[] DragScrape(System.Random rng)
        {
            float N() => (float)(rng.NextDouble() * 2.0 - 1.0);
            const float len = 2f, fade = 0.4f; var b = Buf(len + fade); int n = (int)(len * Rate), f = (int)(fade * Rate);
            float hi = 0f, hi2 = 0f, lo = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate, x = N();
                hi += 0.3f * (x - hi); hi2 += 0.3f * (hi - hi2); lo += 0.042f * (x - lo);   // ~300 Hz a 2,5 kHz
                // tirones irregulares pero periodicos en 2 s (frecuencias multiplos de 0,5 Hz)
                float grain = 0.55f + 0.25f * Mathf.Sin(2f * Mathf.PI * 3f * t) + 0.15f * Mathf.Sin(2f * Mathf.PI * 7.5f * t + 1.3f) + 0.1f * Mathf.Sin(2f * Mathf.PI * 11.5f * t + 0.4f);
                b[i] = (hi2 - lo) * grain * 2.6f;
            }
            for (int i = 0; i < f; i++) { float w = i / (float)f * Mathf.PI * 0.5f; b[i] = b[i] * Mathf.Sin(w) + b[n + i] * Mathf.Cos(w); }
            var o = new float[n]; System.Array.Copy(b, o, n); return o;
        }

        /// Calle de noche (sesion 25): bucle de 24 s sin costura. Retumbo lejano de la ciudad, viento suave que sube y baja y
        /// tres autos que pasan a distintas distancias (el motor baja de tono al alejarse, como un Doppler). Los ruidos de fondo
        /// se calculan 2 s de mas y la cola se funde con el principio; las pasadas estan lejos de la costura.
        static float[] StreetNight(System.Random rng)
        {
            float N() => (float)(rng.NextDouble() * 2.0 - 1.0);
            float A(float hz) => 1f - Mathf.Exp(-2f * Mathf.PI * hz / Rate);
            const float len = 24f, fade = 2f; var b = Buf(len + fade); int n = (int)(len * Rate), f = (int)(fade * Rate);
            var cars = new[] { (at: 5.0f, w: 2.4f, f0: 58f, g: 1.0f), (at: 12.6f, w: 3.2f, f0: 47f, g: 0.55f), (at: 19.2f, w: 1.9f, f0: 67f, g: 0.8f) };
            float[] lo = new float[cars.Length], hi = new float[cars.Length], hl = new float[cars.Length], ph = new float[cars.Length];
            float city = 0f, city2 = 0f, w1 = 0f, w2 = 0f, wl = 0f;
            float aCity = A(120f), aW = A(900f), aWl = A(250f), aHi = A(5000f), aHl = A(1800f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate, x = N();
                city += aCity * (x - city); city2 += aCity * (city - city2);                  // retumbo de la ciudad, muy grave
                w1 += aW * (x - w1); w2 += aW * (w1 - w2); wl += aWl * (x - wl);            // viento: banda de 250 a 900 Hz
                float gust = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 3f * t / len + 0.7f) * Mathf.Sin(2f * Mathf.PI * 5f * t / len + 2.1f), 2f);
                float v = city2 * 2.4f + (w2 - wl) * gust * 0.5f;
                for (int c = 0; c < cars.Length; c++)
                {
                    var car = cars[c]; float u = (t - car.at) / car.w, g = Mathf.Exp(-u * u) * car.g; if (g < 1e-4f) continue;
                    // rueda sobre el asfalto: banda que se abre al acercarse; motor que baja de tono al pasar
                    float cut = 260f + 1100f * g; lo[c] += A(cut) * (x - lo[c]);
                    hi[c] += aHi * (x - hi[c]); hl[c] += aHl * (x - hl[c]);
                    float fq = car.f0 * (1f - 0.07f * (float)System.Math.Tanh(u * 1.6f));
                    ph[c] += 2f * Mathf.PI * fq / Rate;
                    float engine = Mathf.Sin(ph[c]) * 0.5f + Mathf.Sin(ph[c] * 2f) * 0.3f + Mathf.Sin(ph[c] * 3f) * 0.12f;
                    v += (lo[c] * 1.4f + (hi[c] - hl[c]) * 0.35f * g + engine * 0.1f) * g;
                }
                b[i] = v;
            }
            for (int i = 0; i < f; i++) { float w = i / (float)f * Mathf.PI * 0.5f; b[i] = b[i] * Mathf.Sin(w) + b[n + i] * Mathf.Cos(w); }
            var o = new float[n]; System.Array.Copy(b, o, n);
            float peak = 0f; foreach (var s in o) peak = Mathf.Max(peak, Mathf.Abs(s));
            if (peak > 0f) for (int i = 0; i < n; i++) o[i] *= 0.8f / peak;
            return o;
        }

        /// Motor diesel de la camioneta en ralenti (sesion 25): 4 cilindros a ~780 rpm, 26 explosiones por segundo, una
        /// algo mas floja (le da caracter), con el golpeteo del diesel. Bucle de 2 s exacto: cada explosion se suma con la
        /// vuelta al principio, asi el final empalma solo.
        static float[] VanIdle(System.Random rng)
        {
            float N() => (float)(rng.NextDouble() * 2.0 - 1.0);
            const float len = 2f; const int fires = 52; int n = (int)(len * Rate); var o = new float[n];
            int pulse = (int)(0.09f * Rate);
            for (int k = 0; k < fires; k++)
            {
                int start = (int)((k * len / fires + 0.0012f * N()) * Rate + n) % n;
                float amp = (0.85f + 0.15f * N()) * (k % 4 == 2 ? 0.78f : 1f);
                float ph = 0f, lp = 0f, lp2 = 0f;
                for (int j = 0; j < pulse; j++)
                {
                    float tau = j / (float)Rate, x = N(); lp += 0.35f * (x - lp); lp2 += 0.12f * (x - lp2);
                    ph += 2f * Mathf.PI * (78f + 30f * Mathf.Exp(-tau * 40f)) / Rate;
                    float body = Mathf.Sin(ph) * Mathf.Exp(-tau * 38f) * 0.42f;
                    // golpeteo del diesel en los medios: es lo que se oye en un parlante chico (el bombo grave solo no)
                    float mid = (Mathf.Sin(ph * 5.4f) * 0.6f + Mathf.Sin(ph * 9.1f) * 0.4f) * Mathf.Exp(-tau * 75f) * 0.34f;
                    float knock = (lp - lp2) * Mathf.Exp(-tau * 170f) * 1.1f;   // banda de ~900 Hz a 3 kHz
                    o[(start + j) % n] += (body + mid + knock) * amp * Mathf.Clamp01(tau / 0.0008f);
                }
            }
            // ronroneo continuo del bloque (bucle exacto: seno de 13 Hz entero en 2 s) y un poco de escape
            // el escape es ruido: se calcula 0,3 s de mas y la cola se funde con el principio (si no, salta en cada vuelta)
            int f = (int)(0.3f * Rate); var exs = new float[n + f]; float ex = 0f;
            for (int i = 0; i < exs.Length; i++) { ex += 0.05f * (N() - ex); exs[i] = ex; }
            for (int i = 0; i < f; i++) { float w = i / (float)f * Mathf.PI * 0.5f; exs[i] = exs[i] * Mathf.Sin(w) + exs[n + i] * Mathf.Cos(w); }
            for (int i = 0; i < n; i++) { float t = i / (float)Rate; o[i] += Mathf.Sin(2f * Mathf.PI * 13f * t) * 0.05f + exs[i] * 0.25f; }
            float peak = 0f; foreach (var s in o) peak = Mathf.Max(peak, Mathf.Abs(s));
            if (peak > 0f) for (int i = 0; i < n; i++) o[i] *= 0.85f / peak;
            return o;
        }

        static float[] Tones(float[] f, float each, float gap)
        {
            var b = Buf(f.Length * (each + gap));
            for (int n = 0; n < f.Length; n++)
            {
                int s = (int)(n * (each + gap) * Rate);
                for (int i = 0; i < (int)(each * Rate) && s + i < b.Length; i++) { float t = i / (float)Rate; b[s + i] = (Mathf.Sin(2 * Mathf.PI * f[n] * t) * 0.6f + Mathf.Sin(4 * Mathf.PI * f[n] * t) * 0.15f) * Env(t, 0.005f, each); }
            }
            return b;
        }
        static float[] Sweep(float f0, float f1, float dur)
        {
            var b = Buf(dur); float ph = 0f;
            for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; ph += 2 * Mathf.PI * Mathf.Lerp(f0, f1, t / dur) / Rate; b[i] = Mathf.Sin(ph) * 0.6f * Mathf.Min(1f, t / 0.05f) * Mathf.Min(1f, (dur - t) / 0.05f); }
            return b;
        }
        static float[] Tremolo(float f, float rate, float dur)
        {
            var b = Buf(dur);
            for (int i = 0; i < b.Length; i++) { float t = i / (float)Rate; b[i] = Mathf.Sin(2 * Mathf.PI * f * t) * 0.55f * (0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * rate * t)) * Mathf.Min(1f, (dur - t) / 0.05f); }
            return b;
        }
    }
}
