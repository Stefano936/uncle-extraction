using UnityEngine;

namespace UncleExtraction
{
    /// Levantarse animado del tio articulado (sesion 21, UE-15). Antes, pasado el tiempo en el piso, aparecia de pie de
    /// golpe (TeleportTo). Ahora pasa por dos tramos: del piso a agachado (rodillas dobladas, torso adelante, manos hacia
    /// las rodillas) y de agachado a de pie, ~1,3 s en total. Las partes se mueven de forma cinematica en el anfitrion (como
    /// al subir al carrito) y los clientes lo ven por las partes replicadas. Se interpolan los ANGULOS de cada articulacion y
    /// se reconstruye la cadena desde la cadera (las piezas no se separan a mitad de camino).
    /// Si un jugador lo agarra mientras se levanta, se corta: vuelve a la fisica y sigue en el piso. -ueInstantGetUp vuelve
    /// al levantarse instantaneo para comparar.
    public class UncleGetUp : MonoBehaviour
    {
        public static bool Enabled => !QaArgs.Has("-ueInstantGetUp");
        public const float ToCrouch = 0.7f, ToStand = 0.6f;

        NpcBody body; Rigidbody root; RagdollPart[] parts; int n;
        int[] parent, order; Vector3[] offP, offC; Quaternion[] standLocal, crouchLocal; // locales respecto del padre (raiz = -1)
        Quaternion[] from; Quaternion fromRootRot, toRootRot; Vector3 fromRootPos, toRootPos;
        float t0; bool active;
        Vector3[][] lowPts; Vector3[] rootLowPts; // esquinas de los colliders, en el marco de cada parte (piso: nada por debajo)
        public bool Active => active;
        /// Progreso 0..1 (pruebas y diagnostico).
        public float Progress01 => active ? Mathf.Clamp01((Time.time - t0) / (ToCrouch + ToStand)) : 0f;
        public const float CrouchDrop = 0.42f; // la cadera baja al agacharse

        /// Con el cuerpo en la pose de reposo (Awake de NpcBody).
        public void Init(NpcBody b, Rigidbody rootBody, RagdollPart[] ps)
        {
            body = b; root = rootBody; parts = ps; n = ps.Length; var t = b.transform;
            parent = new int[n]; offP = new Vector3[n]; offC = new Vector3[n]; standLocal = new Quaternion[n]; crouchLocal = new Quaternion[n]; from = new Quaternion[n];
            var restRot = new Quaternion[n]; var restPos = new Vector3[n];
            for (int i = 0; i < n; i++) { restRot[i] = ps[i] ? ps[i].restLocalRot : Quaternion.identity; restPos[i] = ps[i] ? ps[i].restLocalPos : Vector3.zero; }
            for (int i = 0; i < n; i++)
            {
                var p = ps[i]; var cb = p && p.joint ? p.joint.connectedBody : null;
                parent[i] = cb ? System.Array.FindIndex(ps, q => q && q.GetComponent<Rigidbody>() == cb) : -1;
                Vector3 pivot = p && p.joint ? t.InverseTransformPoint(p.transform.TransformPoint(p.joint.anchor)) : restPos[i];
                Quaternion pr = parent[i] >= 0 ? restRot[parent[i]] : Quaternion.identity; Vector3 pp = parent[i] >= 0 ? restPos[parent[i]] : Vector3.zero;
                offP[i] = Quaternion.Inverse(pr) * (pivot - pp);
                offC[i] = Quaternion.Inverse(restRot[i]) * (pivot - restPos[i]);
                standLocal[i] = Quaternion.Inverse(pr) * restRot[i];
            }
            // puntos bajos de cada pieza: las 8 esquinas de la caja de cada collider, en el marco local de la parte
            Vector3[] Corners(Transform tr, Rigidbody rbody)
            {
                var list = new System.Collections.Generic.List<Vector3>();
                foreach (var c in rbody.GetComponents<Collider>())
                {
                    if (c.isTrigger) continue; var bb = c.bounds;
                    for (int k2 = 0; k2 < 8; k2++)
                    {
                        var w = new Vector3((k2 & 1) == 0 ? bb.min.x : bb.max.x, (k2 & 2) == 0 ? bb.min.y : bb.max.y, (k2 & 4) == 0 ? bb.min.z : bb.max.z);
                        list.Add(Quaternion.Inverse(tr.rotation) * (w - tr.position));
                    }
                }
                return list.ToArray();
            }
            lowPts = new Vector3[n][];
            for (int i = 0; i < n; i++) lowPts[i] = ps[i] ? Corners(ps[i].transform, ps[i].GetComponent<Rigidbody>()) : new Vector3[0];
            rootLowPts = Corners(rootBody.transform, rootBody);
            // orden: padres antes que hijos
            order = new int[n]; var done = new bool[n]; int k = 0;
            for (int pass = 0; pass < n && k < n; pass++)
                for (int i = 0; i < n; i++) if (!done[i] && (parent[i] < 0 || done[parent[i]])) { done[i] = true; order[k++] = i; }
            // pose agachada: deltas en el marco de la raiz, llevados al marco del padre en reposo
            Vector3 up = Vector3.up, fwd = (Quaternion.Inverse(t.rotation) * b.Forward).normalized, right = Vector3.Cross(up, fwd).normalized, down = -up;
            Quaternion Swing(Vector3 a, Vector3 toward, float deg) { float r = deg * Mathf.Deg2Rad; return Quaternion.FromToRotation(a, a * Mathf.Cos(r) + toward * Mathf.Sin(r)); }
            int Idx(string role) => System.Array.FindIndex(ps, q => q && q.role == role);
            for (int i = 0; i < n; i++) crouchLocal[i] = standLocal[i];
            void Bend(int i, Quaternion rootRot)
            {
                if (i < 0) return; Quaternion pr = parent[i] >= 0 ? restRot[parent[i]] : Quaternion.identity;
                crouchLocal[i] = (Quaternion.Inverse(pr) * rootRot * pr) * crouchLocal[i];
            }
            foreach (var s in new[] { ".L", ".R" })
            {
                Bend(Idx("thigh" + s), Swing(down, fwd, 72f));      // muslos adelante
                Bend(Idx("calf" + s), Swing(down, -fwd, 118f));     // rodillas dobladas (los pies quedan bajo la cadera)
                Bend(Idx("upper_arm" + s), Swing(down, fwd, 50f));  // manos hacia las rodillas
                Bend(Idx("forearm" + s), Swing(down, fwd, 25f));
            }
            Bend(Idx("chest"), Swing(up, fwd, 38f));                // torso adelante (contrapeso)
            Bend(Idx("head"), Swing(fwd, up, 25f));                 // mira al frente
        }

        /// Empieza a levantarse hacia la pose de pie en (pos, rot). El cuerpo queda cinematico hasta terminar o cortarse.
        public void Begin(Vector3 pos, Quaternion rot)
        {
            body.SetKinematic(true);
            fromRootPos = root.position; fromRootRot = root.rotation;
            for (int i = 0; i < n; i++)
            {
                if (!parts[i]) { from[i] = Quaternion.identity; continue; }
                Quaternion pw = parent[i] >= 0 && parts[parent[i]] ? parts[parent[i]].transform.rotation : root.rotation;
                from[i] = Quaternion.Inverse(pw) * parts[i].transform.rotation;
            }
            toRootPos = pos; toRootRot = rot; t0 = Time.time; active = true;
            Debug.Log($"[Npc] se levanta (animado) hacia {pos}");
        }

        /// Corta la secuencia: vuelve a la fisica en la pose actual (sigue en el piso).
        public void Abort(string why)
        {
            if (!active) return; active = false;
            body.SetKinematic(false);
            foreach (var b in body.AllBodies) { b.linearVelocity = Vector3.zero; b.angularVelocity = Vector3.zero; }
            Debug.Log($"[Npc] deja de levantarse ({why})");
        }

        /// Capturas: -ueUncleFall s acuesta al tio (anfitrion) a los s segundos, boca arriba hacia el salon; el cerebro lo
        /// levanta solo pasado standUpDelay.
        System.Collections.IEnumerator Start()
        {
            var a = QaArgs.All;
            for (int i = 0; i < a.Length - 1; i++)
                if (a[i] == "-ueUncleFall")
                {
                    float at = float.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture);
                    float t1 = Time.time; while (Time.time - t1 < at) yield return null;
                    if (!NetAuth.IsServer || !body) yield break;
                    Vector3 c = body.SpawnPosition + body.Forward * 0.2f; c.y = body.SpawnPosition.y + 0.25f;
                    body.TeleportTo(c, Quaternion.LookRotation(Vector3.up, -body.Forward)); body.SetFallen("captura");
                    Debug.Log("[Npc] acostado para la captura");
                }
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void FixedUpdate()
        {
            if (!active || !NetAuth.IsServer) return;
            if (body.GrabCount() > 0) { Abort("lo agarraron"); body.OnGetUpAborted(); return; }
            if (body.Posture != NpcPosture.Fallen) { Abort($"postura {body.Posture}"); return; }
            float e = Time.time - t0;
            Vector3 crouchPos = toRootPos + Vector3.down * CrouchDrop;
            Vector3 rp; Quaternion rr; System.Func<int, Quaternion> local;
            if (e < ToCrouch)
            {
                float k = Ease(e / ToCrouch);
                rp = Vector3.Lerp(fromRootPos, crouchPos, k); rr = Quaternion.Slerp(fromRootRot, toRootRot, k);
                local = i => Quaternion.Slerp(from[i], crouchLocal[i], k);
            }
            else if (e < ToCrouch + ToStand)
            {
                float k = Ease((e - ToCrouch) / ToStand);
                rp = Vector3.Lerp(crouchPos, toRootPos, k); rr = toRootRot;
                local = i => Quaternion.Slerp(crouchLocal[i], standLocal[i], k);
            }
            else
            {
                active = false; body.OnGetUpFinished(toRootPos, toRootRot); return;
            }
            Pose(rp, rr, local);
        }

        void Pose(Vector3 rp, Quaternion rr, System.Func<int, Quaternion> local)
        {
            var wp = new Vector3[n]; var wr = new Quaternion[n];
            foreach (int i in order)
            {
                Vector3 pp = parent[i] >= 0 ? wp[parent[i]] : rp; Quaternion pr = parent[i] >= 0 ? wr[parent[i]] : rr;
                wr[i] = pr * local(i);
                Vector3 pivot = pp + pr * offP[i];
                wp[i] = pivot - wr[i] * offC[i];
            }
            // nada por debajo del piso (el punto donde se para): si una esquina queda abajo, subir todo el cuerpo
            float floorY = toRootPos.y, low = float.MaxValue;
            foreach (var c in rootLowPts) low = Mathf.Min(low, (rp + rr * c).y);
            for (int i = 0; i < n; i++) foreach (var c in lowPts[i]) low = Mathf.Min(low, (wp[i] + wr[i] * c).y);
            float lift = low < floorY + 0.01f ? floorY + 0.01f - low : 0f;
            if (lift > 0f) { rp.y += lift; for (int i = 0; i < n; i++) wp[i].y += lift; }
            root.MovePosition(rp); root.MoveRotation(rr);
            for (int i = 0; i < n; i++) if (parts[i]) { var b = parts[i].Body ? parts[i].Body : parts[i].GetComponent<Rigidbody>(); b.MovePosition(wp[i]); b.MoveRotation(wr[i]); }
        }
    }
}
