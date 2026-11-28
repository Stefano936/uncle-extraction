using UnityEngine;

namespace UncleExtraction
{
    /// Movimiento propio del tio articulado (sesion 21, UE-15): una capa ADITIVA sobre los objetivos de las articulaciones
    /// que aplica UncleAttackPose en el anfitrion. Como el resto de las poses, es fisica: los clientes la ven con las partes
    /// replicadas y lo que se ve sigue siendo lo que se agarra (los puntos de agarre viajan con las partes).
    /// - Paso: con el cuerpo de pie y moviendose (camina a su banco o lo arrastran), las piernas alternan y la rodilla se
    ///   dobla al adelantar; los brazos van en contrapunto. La fase avanza con la distancia real recorrida por la pelvis, asi
    ///   que el paso coincide con el desplazamiento (no hay «patinaje» con las piernas quietas).
    /// - Quieto: respiracion, balanceo de borracho, cambio de apoyo cada pocos segundos y cabeza que sigue al jugador cercano.
    /// - Resistencia: agarrado y forcejeando, inclina el torso hacia donde tira (hacia su banco).
    /// - Equilibrio: inclinado cerca del limite de caida, abre los brazos.
    /// Durante la preparacion y el golpe de un ataque mandan las poses del ataque (solo respira y mira). Caido o cargado, nada
    /// (el cuerpo esta flojo). -ueOldMotion la apaga para comparar.
    public class UncleMotion : MonoBehaviour
    {
        public static bool Enabled => !QaArgs.Has("-ueOldMotion");
        /// Capturas: -ueUncleFrom x,z@s pone al tio (anfitrion) en x,z a los s segundos, de espaldas a su banco: vuelve
        /// caminando y se ve el paso en un desplazamiento real.
        System.Collections.IEnumerator Start()
        {
            var a = QaArgs.All;
            for (int i = 0; i < a.Length - 1; i++)
                if (a[i] == "-ueUncleFrom")
                {
                    var spec = a[i + 1].Split('@'); var xz = spec[0].Split(',');
                    var inv = System.Globalization.CultureInfo.InvariantCulture;
                    float at = spec.Length > 1 ? float.Parse(spec[1], inv) : 3f;
                    float t0 = Time.time; while (Time.time - t0 < at) yield return null;
                    if (!NetAuth.IsServer || !body) yield break;
                    var p = new Vector3(float.Parse(xz[0], inv), 0f, float.Parse(xz[1], inv));
                    Vector3 away = p - body.SpawnPosition; away.y = 0f;
                    body.TeleportTo(p, Quaternion.LookRotation((away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward) * body.FaceSign, Vector3.up));
                    Debug.Log($"[Motion] tio llevado a {p} para volver caminando");
                }
        }

        NpcBody body; NpcBrain brain;
        int n; int[] parentIdx; Quaternion[] startLocal, parRest; // parRest: rotacion de reposo del padre, en el marco de la raiz
        Vector3[] restPos;                                          // posicion de reposo de cada parte, en el marco de la raiz
        Vector3 upL = Vector3.up, fwdL = Vector3.forward, rightL = Vector3.right;
        int iChest = -1, iHead = -1; int[] thigh = { -1, -1 }, calf = { -1, -1 }, upperArm = { -1, -1 }, forearm = { -1, -1 }; // [0] lado +right, [1] lado -right
        Quaternion[] delta; bool ready;

        float phase, speedS, amp, idleT, shiftSide = 1f, shiftW, nextShift, flailW, leanW; Vector3 leanDir; Vector2 look; // look: yaw/pitch (grados)
        /// Valores actuales (pruebas y diagnostico).
        public float GaitAmplitude => amp;
        public float GaitPhase => phase;
        public Vector2 HeadLook => look;
        public bool Ready => ready;

        /// Se llama desde UncleAttackPose.Start con las rotaciones de reposo de la escena.
        public void Init(NpcBody b, NpcBrain br)
        {
            body = b; brain = br; var parts = body.parts; n = parts.Length; var t = transform;
            Quaternion rootInv = Quaternion.Inverse(t.rotation);
            var restWorld = new Quaternion[n]; for (int i = 0; i < n; i++) restWorld[i] = parts[i] ? parts[i].transform.rotation : t.rotation;
            parentIdx = new int[n]; startLocal = new Quaternion[n]; parRest = new Quaternion[n]; restPos = new Vector3[n]; delta = new Quaternion[n];
            for (int i = 0; i < n; i++)
            {
                var cb = parts[i] && parts[i].joint ? parts[i].joint.connectedBody : null;
                parentIdx[i] = cb ? System.Array.FindIndex(parts, p => p && p.GetComponent<Rigidbody>() == cb) : -1;
                Quaternion pw = parentIdx[i] >= 0 ? restWorld[parentIdx[i]] : t.rotation;
                startLocal[i] = Quaternion.Inverse(pw) * restWorld[i];
                parRest[i] = rootInv * pw;
                restPos[i] = parts[i] ? t.InverseTransformPoint(parts[i].transform.position) : Vector3.zero;
                delta[i] = Quaternion.identity;
            }
            fwdL = (rootInv * body.Forward).normalized; upL = Vector3.up; rightL = Vector3.Cross(upL, fwdL).normalized;
            int Idx(string role) => System.Array.FindIndex(parts, p => p && p.role == role);
            iChest = Idx("chest"); iHead = Idx("head");
            void Pair(string role, int[] into)
            {   // lado por la posicion de reposo (no por el nombre: el rig del kit mira hacia atras, FaceSign)
                int a = Idx(role + ".L"), c = Idx(role + ".R"); if (a < 0 || c < 0) return;
                bool aRight = Vector3.Dot(restPos[a], rightL) > Vector3.Dot(restPos[c], rightL);
                into[0] = aRight ? a : c; into[1] = aRight ? c : a;
            }
            Pair("thigh", thigh); Pair("calf", calf); Pair("upper_arm", upperArm); Pair("forearm", forearm);
            ready = iChest >= 0 && thigh[0] >= 0 && calf[0] >= 0 && upperArm[0] >= 0;
            idleT = Random.value * 10f; nextShift = Time.time + Random.Range(3f, 6f);
        }

        // ---------- utilidades en el marco de la raiz ----------
        /// Rotacion que lleva la direccion 'from' a 'from*cos + toward*sin' (sin ambiguedad de signo de eje).
        static Quaternion Swing(Vector3 from, Vector3 toward, float deg)
        {
            float r = deg * Mathf.Deg2Rad; return Quaternion.FromToRotation(from, from * Mathf.Cos(r) + toward * Mathf.Sin(r));
        }
        void Add(int i, Quaternion rootRot)
        {   // expresada en el marco del padre (la articulacion la aplica respecto de el)
            if (i < 0) return; delta[i] = (Quaternion.Inverse(parRest[i]) * rootRot * parRest[i]) * delta[i];
        }

        /// Calcula la capa de este paso. limbs: si brazos y piernas son libres (sin ataque en curso).
        public void Step(float dt, bool limbs)
        {
            for (int i = 0; i < n; i++) delta[i] = Quaternion.identity;
            if (!ready || !Enabled || body.Posture != NpcPosture.Upright) { amp = 0f; flailW = 0f; return; }
            var t = transform; Quaternion rootInv = Quaternion.Inverse(t.rotation);
            bool anchored = brain && brain.IsAnchored;
            idleT += dt;

            // ---- velocidad real -> paso ----
            Vector3 v = body.Body.linearVelocity; v.y = 0f; float sp = v.magnitude;
            speedS = Mathf.Lerp(speedS, sp, 1f - Mathf.Exp(-6f * dt));
            float targetAmp = limbs && !anchored ? Mathf.Clamp01((speedS - 0.12f) / 0.7f) : 0f;
            amp = Mathf.Lerp(amp, targetAmp, 1f - Mathf.Exp(-5f * dt));
            phase = Mathf.Repeat(phase + 2f * Mathf.PI * speedS / 1.1f * dt, 2f * Mathf.PI); // un ciclo (dos pasos) cada 1,1 m
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            Vector3 down = -upL;
            if (amp > 0.01f)
            {
                for (int k = 0; k < 2; k++)
                {
                    float sk = k == 0 ? s : -s, ck = k == 0 ? c : -c;               // piernas en oposicion
                    Add(thigh[k], Swing(down, fwdL, 24f * amp * sk));                // muslo adelante/atras
                    Add(calf[k], Swing(down, -fwdL, (6f + 34f * Mathf.Max(0f, ck)) * amp)); // rodilla: se dobla al adelantar
                    Add(upperArm[1 - k], Swing(down, fwdL, 13f * amp * sk));         // brazo contrario en contrapunto
                    Add(forearm[1 - k], Swing(down, fwdL, (8f + 6f * Mathf.Max(0f, sk)) * amp));
                }
                Add(iChest, Swing(fwdL, rightL, 5f * amp * s));                      // torsion del torso con el paso
                Add(iChest, Swing(upL, rightL, 3.5f * amp * s));                     // bamboleo lateral de borracho
            }

            // ---- quieto: respiracion, balanceo y cambio de apoyo ----
            float idle = 1f - amp;
            float breath = Mathf.Sin(idleT * 2f * Mathf.PI * 0.27f);
            Add(iChest, Swing(upL, -fwdL, 1.8f * breath));                           // pecho que se infla (hacia atras al inspirar)
            if (limbs && !anchored && idle > 0.01f)
            {
                float swayR = (Mathf.PerlinNoise(idleT * 0.35f, 1.7f) - 0.5f) * 2f, swayF = (Mathf.PerlinNoise(4.2f, idleT * 0.3f) - 0.5f) * 2f;
                if (Time.time >= nextShift) { shiftSide = -shiftSide; nextShift = Time.time + Random.Range(3.5f, 7f); }
                shiftW = Mathf.MoveTowards(shiftW, shiftSide, dt * 0.8f);
                Add(iChest, Swing(upL, rightL, idle * (3.5f * swayR + 2.5f * shiftW)));  // balanceo lateral + carga hacia un lado
                Add(iChest, Swing(upL, fwdL, idle * 2.5f * swayF));
                int free = shiftW > 0f ? 1 : 0; float w = Mathf.Abs(shiftW) * idle;        // la pierna descargada afloja la rodilla
                Add(thigh[free], Swing(down, fwdL, 6f * w));
                Add(calf[free], Swing(down, -fwdL, 12f * w));
                for (int k = 0; k < 2; k++) Add(upperArm[k], Swing(down, k == 0 ? rightL : -rightL, idle * 1.5f * (breath + 1f))); // brazos se separan al respirar
            }

            // ---- resistencia: inclinarse hacia donde tira ----
            Vector3 rf = body.resistForce; rf.y = 0f;
            float wantLean = rf.sqrMagnitude > 1f && limbs ? 1f : 0f;
            leanW = Mathf.MoveTowards(leanW, wantLean, dt * 2.5f);
            if (rf.sqrMagnitude > 1f) leanDir = (rootInv * rf).normalized;
            if (leanW > 0.01f) Add(iChest, Swing(upL, leanDir, 9f * leanW));

            // ---- perdida de equilibrio: abre los brazos ----
            float tilt01 = Mathf.InverseLerp(body.fallAngleDeg * 0.35f, body.fallAngleDeg * 0.85f, body.TiltDeg);
            flailW = Mathf.MoveTowards(flailW, limbs && !anchored ? tilt01 : 0f, dt * 4f);
            if (flailW > 0.01f)
                for (int k = 0; k < 2; k++)
                {
                    Add(upperArm[k], Swing(down, k == 0 ? rightL : -rightL, 55f * flailW));
                    Add(forearm[k], Swing(down, fwdL, 25f * flailW));
                }

            // ---- mirada: la cabeza sigue al jugador mas cercano (con retraso de borracho) ----
            if (iHead >= 0)
            {
                Vector3 headW = t.TransformPoint(restPos[iHead]); PlayerMotor best = null; float bd = 7f;
                foreach (var pm in PlayerMotor.All) { if (!pm) continue; float d = Vector3.Distance(pm.transform.position, headW); if (d < bd) { bd = d; best = pm; } }
                Vector2 want = new Vector2(12f * Mathf.Sin(idleT * 0.21f), -4f);       // sin nadie cerca: mira alrededor
                if (best)
                {
                    Vector3 to = rootInv * (best.transform.position + Vector3.up * 1.55f - headW);
                    float yaw = Vector3.SignedAngle(fwdL, Vector3.ProjectOnPlane(to, upL), upL);
                    float pitch = Mathf.Atan2(Vector3.Dot(to, upL), Vector3.ProjectOnPlane(to, upL).magnitude) * Mathf.Rad2Deg;
                    want = new Vector2(Mathf.Clamp(yaw, -60f, 60f), Mathf.Clamp(pitch, -25f, 20f));
                }
                look = Vector2.Lerp(look, want, 1f - Mathf.Exp(-2.2f * dt));
                Add(iHead, Swing(fwdL, rightL, look.x));
                Add(iHead, Swing(fwdL, upL, look.y));
            }
        }

        /// Objetivo final de la articulacion i: el de la pose con esta capa encima.
        public Quaternion Apply(int i, Quaternion poseTarget)
        {
            if (!ready || delta == null || i >= n || delta[i] == Quaternion.identity) return poseTarget;
            return poseTarget * Quaternion.Inverse(startLocal[i]) * Quaternion.Inverse(delta[i]) * startLocal[i];
        }
    }
}
