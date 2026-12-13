using UnityEngine;

namespace UncleExtraction
{
    /// Pasos (sesion 25). Antes nadie hacia ruido al caminar: ni la tripulacion ni el tio. Ahora cada uno pisa con su peso y
    /// segun el piso: baldosa en el bar (taco que golpea), vereda (arenilla) o la caja de la camioneta (madera hueca).
    /// Si al tio lo arrastran por el piso, raspa (tela y zapatos).
    /// Solo presentacion y en cada par por su cuenta: mide cuanto se movio lo que ya se ve (posiciones replicadas), sin estado
    /// nuevo en la red. Cada personaje tiene su propia fuente de sonido: los pasos nunca le roban la voz a un aviso de ataque.
    /// -ueNoSteps: sin pasos (comparar).
    public class Footsteps : MonoBehaviour
    {
        public enum Floor { Tile, Street, Van }
        public static bool Enabled => !QaArgs.Has("-ueNoSteps");

        /// Peso del que camina: 1 = persona; el tio pisa mas grave y mas fuerte.
        public float weight = 1f;
        /// El propio jugador se oye mas cerca y mas bajo (no tapa a los demas).
        public bool own;
        /// Fuente de la posicion (si es nula, este transform) y si ahora esta parado caminando.
        public Transform tracked;
        public System.Func<bool> walking = () => true;
        /// Si es no nula y da verdadero, esta tirado y lo estan arrastrando: raspa en lugar de pisar.
        public System.Func<bool> dragged;
        /// Volumen relativo del momento (agachado pisa despacio).
        public System.Func<float> gain = () => 1f;

        public int Steps { get; private set; }
        public Floor LastFloor { get; private set; }
        public AudioSource Source => src;

        AudioSource src, scrape; Vector3 last; float dist, speed; int variant; bool started;

        public static Footsteps Attach(GameObject host, float weight, bool own, Transform tracked = null)
        {
            if (!Enabled || !host) return null;
            var f = host.GetComponent<Footsteps>(); if (!f) f = host.AddComponent<Footsteps>();
            f.weight = weight; f.own = own; f.tracked = tracked; return f;
        }

        Transform T => tracked ? tracked : transform;

        void Start()
        {
            var go = new GameObject("Footsteps_Source"); go.transform.SetParent(transform, false);
            src = go.AddComponent<AudioSource>(); src.playOnAwake = false; src.dopplerLevel = 0f;
            src.spatialBlend = own ? 0.35f : 1f; src.rolloffMode = AudioRolloffMode.Logarithmic; src.minDistance = 1.5f; src.maxDistance = 22f;
            variant = Mathf.Abs(GetInstanceID()) % 3;
        }

        /// Piso bajo un punto: adentro de la caja de la camioneta, del lado del bar o en la calle.
        public static Floor FloorAt(Vector3 p)
        {
            var zone = ExtractionZone.Instance;
            if (zone)
            {
                var box = zone.GetComponent<BoxCollider>();
                if (box && box.bounds.Contains(new Vector3(p.x, Mathf.Max(p.y, box.bounds.min.y + 0.05f), p.z))) return Floor.Van;
            }
            var layout = LevelLayout.Current;
            return layout && p.z < layout.doorZ ? Floor.Street : Floor.Tile;
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || !src) return;
            Vector3 p = T.position;
            if (!started) { last = p; started = true; return; }
            Vector3 d = p - last; last = p; d.y = 0f;
            float step = d.magnitude; if (step > 2f) { dist = 0f; return; } // reubicado (reinicio, teletransporte)
            speed = Mathf.Lerp(speed, step / dt, 1f - Mathf.Exp(-10f * dt));
            bool drag = dragged != null && dragged();
            Scrape(drag, p);
            if (drag || !walking()) { dist = 0f; return; }
            if (speed < 0.35f) { dist = Mathf.Min(dist, 0.3f); return; }
            dist += step;
            // paso mas largo cuanto mas rapido; el tio da pasos cortos y pesados
            float stride = Mathf.Lerp(0.55f, 0.95f, Mathf.Clamp01(speed / 4.5f)) * Mathf.Lerp(1f, 0.85f, Mathf.Clamp01(weight - 1f));
            if (dist < stride) return;
            dist -= stride;
            var floor = FloorAt(p); LastFloor = floor;
            float vol = Mathf.Lerp(0.22f, 0.5f, Mathf.Clamp01(speed / 4f)) * Mathf.Lerp(1f, 1.5f, Mathf.Clamp01(weight - 1f)) * (own ? 0.55f : 1f) * gain();
            variant = (variant + 1 + Random.Range(0, 2)) % 3;
            src.transform.position = new Vector3(p.x, p.y - (tracked ? 0.8f : 0f), p.z);
            src.pitch = Random.Range(0.92f, 1.08f) / Mathf.Lerp(1f, 1.25f, Mathf.Clamp01(weight - 1f));
            src.PlayOneShot(SfxSynth.Get(Id(floor, variant)), vol * GameSettings.EffectsVolume);
            Steps++;
        }

        public static string Id(Floor f, int v) => (f == Floor.Van ? "step_van_" : f == Floor.Street ? "step_street_" : "step_tile_") + v;

        /// Arrastre: bucle de raspado con volumen y tono por velocidad (como las ruedas del carrito).
        void Scrape(bool drag, Vector3 p)
        {
            if (dragged == null) return;
            if (!scrape)
            {
                var go = new GameObject("Drag_Scrape"); go.transform.SetParent(transform, false);
                scrape = go.AddComponent<AudioSource>(); scrape.clip = SfxSynth.Get("drag_scrape"); scrape.loop = true; scrape.playOnAwake = false;
                scrape.spatialBlend = 1f; scrape.rolloffMode = AudioRolloffMode.Logarithmic; scrape.minDistance = 1.5f; scrape.maxDistance = 20f; scrape.dopplerLevel = 0f; scrape.volume = 0f;
            }
            scrape.transform.position = p;
            float target = drag ? Mathf.Clamp01((speed - 0.15f) / 1.6f) * 0.55f * GameSettings.EffectsVolume : 0f;
            scrape.volume = Mathf.MoveTowards(scrape.volume, target, Time.deltaTime * 3f);
            scrape.pitch = 0.85f + Mathf.Clamp01(speed / 3f) * 0.35f;
            if (scrape.volume > 0.001f && !scrape.isPlaying) scrape.Play(); else if (scrape.volume <= 0.001f && scrape.isPlaying) scrape.Stop();
        }
        public float ScrapeVolume => scrape ? scrape.volume : 0f;
    }
}
