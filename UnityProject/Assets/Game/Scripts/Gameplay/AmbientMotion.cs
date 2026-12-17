using UnityEngine;

namespace UncleExtraction
{
    /// Movimiento de ambientacion (sesion 23): ventiladores de techo, globos que se mecen, neones que parpadean y luces que
    /// respiran. Solo presentacion local: no toca fisica, red ni reglas; cada cliente lo anima por su cuenta (no hace
    /// falta que coincida). Con "reducir movimiento" en opciones los ventiladores giran lento y nada parpadea.
    public class AmbientMotion : MonoBehaviour
    {
        public enum Kind { Spin, Bob, Flicker, Breathe }
        public Kind kind = Kind.Spin;
        [Tooltip("Spin: grados por segundo. Bob: amplitud en metros. Flicker/Breathe: intensidad minima relativa (0-1).")]
        public float amount = 90f;
        public float speed = 1f;
        public Light linkedLight;
        public Renderer linkedRenderer;

        Vector3 basePos; Quaternion baseRot; float phase, baseIntensity, nextGlitch, glitchUntil;
        Color baseEmission; Material instMat;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        float rotorAngle, motionWeight = 1f;
        System.Random flicker;

        void Start()
        {
            basePos = transform.localPosition; baseRot = transform.localRotation;
            phase = (transform.position.x * 1.7f + transform.position.z * 3.1f) % 6.283f;
            if (linkedLight) baseIntensity = linkedLight.intensity;
            if (linkedRenderer && linkedRenderer.sharedMaterial && linkedRenderer.sharedMaterial.HasProperty(EmissionId))
            {
                instMat = linkedRenderer.material; baseEmission = instMat.GetColor(EmissionId);
            }
            rotorAngle = Time.time * amount;
            motionWeight = GameSettings.ReduceMotion ? 0f : 1f;
            if (kind == Kind.Flicker) flicker = new System.Random(Mathf.RoundToInt(phase * 10000f));
            nextGlitch = Time.time + 2f + Mathf.Abs(phase);
        }

        void OnDestroy() { if (instMat) Destroy(instMat); }

        void Update()
        {
            bool calm = GameSettings.ReduceMotion;
            motionWeight = Mathf.MoveTowards(motionWeight, calm ? 0f : 1f, Time.deltaTime * 3f);
            float t = Time.time * speed + phase;
            switch (kind)
            {
                case Kind.Spin:
                    rotorAngle = Mathf.Repeat(rotorAngle + amount * Mathf.Lerp(0.25f, 1f, motionWeight) * Time.deltaTime, 360f);
                    transform.localRotation = baseRot * Quaternion.Euler(0f, rotorAngle, 0f);
                    break;
                case Kind.Bob:
                    float k = Mathf.Lerp(0.3f, 1f, motionWeight);
                    transform.localPosition = basePos + new Vector3(Mathf.Sin(t * 0.7f) * amount * 0.4f, Mathf.Sin(t) * amount, Mathf.Cos(t * 0.55f) * amount * 0.4f) * k;
                    transform.localRotation = baseRot * Quaternion.Euler(Mathf.Sin(t * 0.8f) * 6f * k, Mathf.Sin(t * 0.3f) * 20f * k, Mathf.Cos(t * 0.9f) * 6f * k);
                    break;
                case Kind.Flicker:
                {
                    // tubo de neon viejo: estable casi siempre, con rafagas cortas de cortes
                    float v = 1f;
                    if (!calm)
                    {
                        if (Time.time >= nextGlitch)
                        {
                            glitchUntil = Time.time + Mathf.Lerp(0.15f, 0.6f, (float)flicker.NextDouble());
                            nextGlitch = glitchUntil + Mathf.Lerp(2.5f, 7f, (float)flicker.NextDouble());
                        }
                        if (Time.time < glitchUntil) v = Mathf.Sin((glitchUntil - Time.time) * 43f) < 0f ? amount : 1f;
                    }
                    Apply(v);
                    break;
                }
                case Kind.Breathe:
                    Apply(calm ? 1f : Mathf.Lerp(amount, 1f, 0.5f + 0.5f * Mathf.Sin(t)));
                    break;
            }
        }

        void Apply(float v)
        {
            if (linkedLight) linkedLight.intensity = baseIntensity * v;
            if (instMat) instMat.SetColor(EmissionId, baseEmission * v);
        }
    }
}
