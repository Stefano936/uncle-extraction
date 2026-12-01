using System.Linq;
using UnityEngine;

namespace UncleExtraction
{
    /// Pose de preparacion y de golpe de los cuatro ataques sobre el tio articulado (senal anticipable, GDD 06). Mueve los
    /// objetivos de las articulaciones (slerp drive) en el ANFITRION: la pose es fisica y llega a los clientes con las
    /// partes replicadas, asi que se ve igual en todos y nunca va adelantada o atrasada respecto del golpe, que sigue
    /// decidiendo NpcBrain con su reloj (la pose no decide impactos). Empujon y patada salen de los clips del kit
    /// (Push_Prototype, Kick_Prototype) muestreados al construir; manotazo y sacudida, de poses autorizadas a mano.
    /// Solo de pie: caido o cargado, las articulaciones vuelven a reposo (cuerpo flojo).
    public class UncleAttackPose : MonoBehaviour, IResettable
    {
        [System.Serializable] public class Pose { public string name = ""; public Quaternion[] targets = new Quaternion[0]; }

        public NpcBrain brain; public NpcBody body;
        public Pose slapWindup = new Pose(), slapStrike = new Pose(), pushWindup = new Pose(), pushStrike = new Pose();
        public Pose kickWindup = new Pose(), kickStrike = new Pose(), shakeWindup = new Pose(), shakeStrike = new Pose();
        /// Variantes del lado IZQUIERDO del tio (sesion 14): las de arriba son del derecho. El cerebro elige el miembro libre.
        public Pose slapWindupL = new Pose(), slapStrikeL = new Pose(), kickWindupL = new Pose(), kickStrikeL = new Pose();
        static Pose Pick(Pose right, Pose left, AttackSide s) => s == AttackSide.Left && left != null && left.targets.Length > 0 ? left : right;
        public string pushSource = "", kickSource = "";

        Quaternion[] current;
        /// Pose que se esta aplicando ("" = reposo). Para pruebas y diagnostico.
        public string ActivePose { get; private set; } = "";

        void Awake() { if (!brain) brain = GetComponent<NpcBrain>(); if (!body) body = GetComponent<NpcBody>(); }

        // ---------- Reposo con los brazos bajos (sesion 21) ----------
        /// La pose de reposo del rig tiene los brazos abiertos en «A» (unos 45°): de lejos el tio se veia rigido. De pie y sin
        /// atacar, los brazos cuelgan casi pegados al cuerpo (brazo ~18° de la vertical, antebrazo apenas adelante). Es una pose
        /// FISICA (objetivo de las articulaciones en el anfitrion): los puntos de agarre del antebrazo se mueven con el brazo,
        /// asi que lo que se ve y lo que se agarra siguen coincidiendo. Aferrado a la barra el brazo queda libre (no pelea con
        /// el anclaje) y en el piso el cuerpo sigue flojo. Se calcula al empezar con las rotaciones de reposo de la escena (sin
        /// regenerar escenas). -ueArmsA vuelve a la «A» para comparar.
        public static bool LowerArms => !QaArgs.Has("-ueArmsA");
        public static readonly Vector3 RestUpperArm = new Vector3(0.33f, -0.94f, 0.06f), RestForearm = new Vector3(0.15f, -0.97f, 0.18f);
        Pose rest;
        public bool HasRestPose => rest != null && rest.targets.Length > 0;

        UncleMotion motion;
        void Start()
        {
            if (body && body.Articulated && LowerArms) rest = BuildRest();
            if (body && body.Articulated && Expressive) BuildAccents();
            if (body && body.Articulated)
            {   // sesion 21: capa de movimiento propio (paso, respiracion, mirada, resistencia, equilibrio), con el mismo reposo
                motion = GetComponent<UncleMotion>(); if (!motion) motion = gameObject.AddComponent<UncleMotion>();
                motion.Init(body, brain);
            }
        }

        Pose BuildRest()
        {
            var parts = body.parts; int n = parts.Length; var t = transform; float fs = body.FaceSign;
            var restRot = new Quaternion[n]; for (int i = 0; i < n; i++) restRot[i] = parts[i] ? parts[i].transform.rotation : Quaternion.identity;
            int Parent(int i) { var cb = parts[i] && parts[i].joint ? parts[i].joint.connectedBody : null; return cb ? System.Array.FindIndex(parts, p => p && p.GetComponent<Rigidbody>() == cb) : -1; }
            int Idx(string role) => System.Array.FindIndex(parts, p => p && p.role == role);
            Vector3 Face(Vector3 d) => new Vector3(d.x * fs, d.y, d.z * fs);
            Vector3 Mirror(Vector3 d) => new Vector3(-d.x, d.y, d.z);
            string R = fs < 0f ? ".R" : ".L", L = fs < 0f ? ".L" : ".R";
            var dirs = new (string role, Vector3 dir)[] { ("upper_arm" + R, RestUpperArm), ("forearm" + R, RestForearm), ("upper_arm" + L, Mirror(RestUpperArm)), ("forearm" + L, Mirror(RestForearm)) };
            var world = (Quaternion[])restRot.Clone();
            foreach (var (role, dir) in dirs)
            {
                int i = Idx(role); if (i < 0) return null;
                Vector3 axis = restRot[i] * Vector3.up; // eje del segmento: +y local de la parte
                world[i] = Quaternion.FromToRotation(axis, t.TransformDirection(Face(dir).normalized)) * restRot[i];
            }
            var targets = new Quaternion[n];
            for (int i = 0; i < n; i++)
            {
                int pi = Parent(i);
                Quaternion parRest = pi >= 0 ? restRot[pi] : t.rotation, parPose = pi >= 0 ? world[pi] : t.rotation;
                Quaternion startLocal = Quaternion.Inverse(parRest) * restRot[i], targetLocal = Quaternion.Inverse(parPose) * world[i];
                targets[i] = Quaternion.Inverse(targetLocal) * startLocal;
            }
            return new Pose { name = "rest_arms_down", targets = targets };
        }

        // ---------- Silueta de cada ataque (sesion 21, UE-15) ----------
        /// Antes cada ataque movia solo la extremidad que golpea y el resto del cuerpo quedaba quieto: de lejos el manotazo,
        /// el empujon y la patada se parecian. Ahora acompañan el torso, la cabeza y la extremidad libre que no golpea:
        /// manotazo = gira el torso hacia atras y lo lanza (el otro brazo hace contrapeso); empujon = se echa atras y se tira
        /// adelante; patada = se inclina atras y abre los brazos para no caerse; sacudida = cabeza atras al inhalar.
        /// Es una capa sobre la pose de siempre (la extremidad que golpea, el reloj, el area y HitZone no cambian), en el
        /// anfitrion y fisica como el resto. Una extremidad que un jugador tiene sujeta NO se mueve por esta capa (no pelea
        /// con el agarre). -ueOldAttackPoses: solo la extremidad que golpea (comparar).
        public static bool Expressive => !QaArgs.Has("-ueOldAttackPoses");
        /// Capa extra de una fase: objetivo por parte y que partes define (las demas usan la pose de siempre).
        public class Accent { public string name = ""; public Quaternion[] targets; public bool[] mask; }
        Accent aSlapW, aSlapS, aSlapWL, aSlapSL, aPushW, aPushS, aKickW, aKickS, aKickWL, aKickSL, aShakeW;
        /// Parte -> extremidad anatomica (0 brazo der, 1 brazo izq, 2 pierna der, 3 pierna izq, -1 torso/cabeza).
        int[] limbOfPart;
        /// Capa activa ("" = ninguna). Para pruebas.
        public string ActiveAccent { get; private set; } = "";
        bool[] driven = new bool[0];
        /// La capa de silueta movio esa parte en el ultimo paso (pruebas: una extremidad sujeta queda fuera).
        public bool AccentDrives(int part) => part >= 0 && part < driven.Length && driven[part];

        void BuildAccents()
        {
            var parts = body.parts; int n = parts.Length; var t = transform; float fs = body.FaceSign;
            string R = fs < 0f ? ".R" : ".L", L = fs < 0f ? ".L" : ".R";
            limbOfPart = new int[n];
            for (int i = 0; i < n; i++)
            {
                string r = parts[i] ? parts[i].role : "";
                bool right = r.EndsWith(R), left = r.EndsWith(L);
                limbOfPart[i] = r.StartsWith("upper_arm") || r.StartsWith("forearm") ? (right ? 0 : left ? 1 : -1)
                              : r.StartsWith("thigh") || r.StartsWith("calf") ? (right ? 2 : left ? 3 : -1) : -1;
            }
            Quaternion face = t.rotation * (fs < 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity);
            // escrito para el lado DERECHO en el marco de la cara (+z adelante, +x derecha del tio); el izquierdo se espeja.
            // Rol con «+» = extremidad del lado que ataca; con «-» = la del otro lado.
            Accent Make(string name, bool left, Vector3 chest, Vector3 head, params (string role, Vector3 dir)[] limbs)
            {
                Vector3 E(Vector3 e) => left ? new Vector3(e.x, -e.y, -e.z) : e;
                Vector3 D(Vector3 d) => left ? new Vector3(-d.x, d.y, d.z) : d;
                string Side(string role) => role.EndsWith("+") ? role.TrimEnd('+') + (left ? L : R) : role.EndsWith("-") ? role.TrimEnd('-') + (left ? R : L) : role;
                return BuildAccent(name, face, E(chest), E(head), limbs.Select(l => (Side(l.role), D(l.dir))).ToArray());
            }
            var counterUp = new Vector3(-0.45f, -0.5f, 0.75f); var counterFore = new Vector3(-0.2f, 0.3f, 1f);
            var pullUp = new Vector3(-0.5f, -0.8f, -0.35f); var pullFore = new Vector3(-0.3f, -0.8f, 0.2f);
            aSlapW  = Make("slap_windup", false, new Vector3(-6f, 18f, 0f), new Vector3(0f, -14f, 0f), ("upper_arm-", counterUp), ("forearm-", counterFore));
            aSlapS  = Make("slap_strike", false, new Vector3(9f, -20f, 0f), new Vector3(0f, 12f, 0f), ("upper_arm-", pullUp), ("forearm-", pullFore));
            aSlapWL = Make("slap_windup_l", true, new Vector3(-6f, 18f, 0f), new Vector3(0f, -14f, 0f), ("upper_arm-", counterUp), ("forearm-", counterFore));
            aSlapSL = Make("slap_strike_l", true, new Vector3(9f, -20f, 0f), new Vector3(0f, 12f, 0f), ("upper_arm-", pullUp), ("forearm-", pullFore));
            aPushW  = Make("push_windup", false, new Vector3(-18f, 0f, 0f), new Vector3(12f, 0f, 0f));
            aPushS  = Make("push_strike", false, new Vector3(24f, 0f, 0f), new Vector3(-10f, 0f, 0f));
            var armOutW = new Vector3(0.85f, -0.4f, 0.15f); var armOutS = new Vector3(0.95f, 0.05f, -0.2f);
            Vector3 M(Vector3 d) => new Vector3(-d.x, d.y, d.z);
            // pierna que patea: rodilla recogida alta al prepararse y pierna estirada al frente al golpear (con la cadera que
            // flexiona hasta 95, ver NpcBody.HipFlexLimit; con el tope de 40 de antes esto no se veia)
            // (relativo a la pelvis: al echar el pecho atras el equilibrio la inclina ~13 grados hacia adelante y se come esa parte)
            var thighW = new Vector3(0.05f, -0.05f, 1f); var calfW = new Vector3(0f, -1f, -0.15f);
            var thighS = new Vector3(0.05f, -0.2f, 1f); var calfS = new Vector3(0f, -0.2f, 1f);
            aKickW  = Make("kick_windup", false, new Vector3(-12f, 0f, 0f), new Vector3(10f, 0f, 0f), ("upper_arm+", armOutW), ("upper_arm-", M(armOutW)), ("thigh+", thighW), ("calf+", calfW));
            aKickS  = Make("kick_strike", false, new Vector3(-18f, 0f, 0f), new Vector3(14f, 0f, 0f), ("upper_arm+", armOutS), ("upper_arm-", M(armOutS)), ("thigh+", thighS), ("calf+", calfS));
            aKickWL = Make("kick_windup_l", true, new Vector3(-12f, 0f, 0f), new Vector3(10f, 0f, 0f), ("upper_arm+", armOutW), ("upper_arm-", M(armOutW)), ("thigh+", thighW), ("calf+", calfW));
            aKickSL = Make("kick_strike_l", true, new Vector3(-18f, 0f, 0f), new Vector3(14f, 0f, 0f), ("upper_arm+", armOutS), ("upper_arm-", M(armOutS)), ("thigh+", thighS), ("calf+", calfS));
            aShakeW = Make("shake_windup", false, Vector3.zero, new Vector3(-16f, 0f, 0f));
            int ci = System.Array.FindIndex(parts, p => p && p.role == "chest"); if (ci >= 0) aShakeW.mask[ci] = false; // el pecho ya lo pone su pose
        }

        /// Rotaciones de mundo deseadas desde el reposo: torso y cabeza giran (Euler en el marco de la cara; los hijos
        /// acompañan) y las extremidades listadas apuntan a su direccion (el antebrazo acompaña al brazo). Objetivos de
        /// articulacion como en BuildRest; mascara = torso, cabeza y extremidades listadas con sus hijos.
        Accent BuildAccent(string name, Quaternion face, Vector3 chestEuler, Vector3 headEuler, (string role, Vector3 dir)[] limbs)
        {
            var parts = body.parts; int n = parts.Length; var t = transform;
            var restRot = new Quaternion[n]; for (int i = 0; i < n; i++) restRot[i] = parts[i] ? parts[i].transform.rotation : Quaternion.identity;
            var parent = new int[n];
            for (int i = 0; i < n; i++) { var cb = parts[i] && parts[i].joint ? parts[i].joint.connectedBody : null; parent[i] = cb ? System.Array.FindIndex(parts, p => p && p.GetComponent<Rigidbody>() == cb) : -1; }
            int Idx(string role) => System.Array.FindIndex(parts, p => p && p.role == role);
            var world = (Quaternion[])restRot.Clone(); var mask = new bool[n];
            void Turn(int i, Quaternion w) { world[i] = w * world[i]; for (int c = 0; c < n; c++) if (parent[c] == i) Turn(c, w); }
            Quaternion InFace(Vector3 e) => face * Quaternion.Euler(e) * Quaternion.Inverse(face);
            int chest = Idx("chest"), head = Idx("head");
            if (chest >= 0) { Turn(chest, InFace(chestEuler)); mask[chest] = true; }
            if (head >= 0) { Turn(head, InFace(headEuler)); mask[head] = true; }
            foreach (var (role, dir) in limbs)
            {
                int i = Idx(role); if (i < 0) continue;
                Turn(i, Quaternion.FromToRotation(world[i] * Vector3.up, face * dir.normalized)); mask[i] = true;
                for (int c = 0; c < n; c++) if (parent[c] == i) mask[c] = true;
            }
            var targets = new Quaternion[n];
            for (int i = 0; i < n; i++)
            {
                int pi = parent[i];
                Quaternion parRest = pi >= 0 ? restRot[pi] : t.rotation, parPose = pi >= 0 ? world[pi] : t.rotation;
                Quaternion startLocal = Quaternion.Inverse(parRest) * restRot[i], targetLocal = Quaternion.Inverse(parPose) * world[i];
                targets[i] = Quaternion.Inverse(targetLocal) * startLocal;
            }
            return new Accent { name = name, targets = targets, mask = mask };
        }

        Accent AccentFor(out NpcBrain.Limbs held)
        {
            held = default;
            if (aSlapW == null || !brain || !body || body.Posture != NpcPosture.Upright) return null;
            var id = brain.CurrentAttack.id; bool left = brain.Side == AttackSide.Left;
            if (brain.State == NpcState.Windup)
            {
                held = brain.HeldLimbs();
                return id == AttackId.Slap ? (left ? aSlapWL : aSlapW) : id == AttackId.Push ? aPushW : id == AttackId.Kick ? (left ? aKickWL : aKickW) : aShakeW;
            }
            if (brain.State == NpcState.Attack)
            {
                held = brain.HeldLimbs();
                return id == AttackId.Slap ? (left ? aSlapSL : aSlapS) : id == AttackId.Push ? aPushS : id == AttackId.Kick ? (left ? aKickSL : aKickS) : null;
            }
            return null;
        }
        static bool Held(NpcBrain.Limbs h, int limb) => limb == 0 ? h.rightArm : limb == 1 ? h.leftArm : limb == 2 ? h.rightLeg : limb == 3 && h.leftLeg;

        Pose Target(out float rate)
        {
            rate = 4f; // vuelta a reposo
            if (!brain || !body || body.Posture != NpcPosture.Upright) { rate = 20f; return null; }
            var id = brain.CurrentAttack.id;
            if (brain.State == NpcState.Windup)
            {
                rate = 1f / Mathf.Max(0.2f, brain.CurrentAttack.windup * 0.45f); // llega a la pose antes de la mitad de la preparacion
                return id == AttackId.Slap ? Pick(slapWindup, slapWindupL, brain.Side) : id == AttackId.Push ? pushWindup : id == AttackId.Kick ? Pick(kickWindup, kickWindupL, brain.Side) : shakeWindup;
            }
            if (brain.State == NpcState.Attack)
            {
                rate = 14f; // golpe rapido (ventana activa ~0,2 s)
                return id == AttackId.Slap ? Pick(slapStrike, slapStrikeL, brain.Side) : id == AttackId.Push ? pushStrike : id == AttackId.Kick ? Pick(kickStrike, kickStrikeL, brain.Side) : shakeStrike;
            }
            if (brain.State == NpcState.Anchor || brain.IsAnchored) return null; // aferrado: el brazo no pelea con el anclaje
            return HasRestPose ? rest : null;
        }

        void FixedUpdate()
        {
            if (!NetAuth.IsServer || body == null || !body.Articulated) return;
            var parts = body.parts;
            if (current == null || current.Length != parts.Length) { current = new Quaternion[parts.Length]; for (int i = 0; i < current.Length; i++) current[i] = Quaternion.identity; }
            var pose = Target(out float rate);
            bool shaking = pose == shakeStrike && pose != null;
            float k = 1f - Mathf.Exp(-rate * Time.fixedDeltaTime);
            ActivePose = pose != null && pose != rest ? pose.name : ""; // el reposo con brazos bajos no cuenta como pose activa
            bool attacking = brain && (brain.State == NpcState.Windup || brain.State == NpcState.Attack);
            if (motion) motion.Step(Time.fixedDeltaTime, !attacking);
            NpcBrain.Limbs held = default; var accent = shaking ? null : AccentFor(out held);
            ActiveAccent = accent != null ? accent.name : "";
            if (driven.Length != parts.Length) driven = new bool[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i]; if (!p || !p.joint) continue;
                Quaternion goal = pose != null && pose.targets.Length == parts.Length ? pose.targets[i] : Quaternion.identity;
                // capa de silueta (no toca una extremidad sujeta por un jugador)
                driven[i] = accent != null && accent.mask[i] && (limbOfPart[i] < 0 || !Held(held, limbOfPart[i]));
                if (driven[i]) goal = accent.targets[i];
                if (shaking)
                {   // sacudida: el torso y los brazos alternan entre la pose y su opuesta (~6 Hz)
                    float s = Mathf.Sin(Time.time * 38f);
                    goal = Quaternion.SlerpUnclamped(Quaternion.identity, goal, s);
                    current[i] = goal;
                }
                else current[i] = Quaternion.Slerp(current[i], goal, k);
                p.joint.targetRotation = motion ? motion.Apply(i, current[i]) : current[i];
            }
        }

        /// Deja todas las articulaciones en reposo (reinicio de ronda).
        public void Relax()
        {
            if (body == null || !body.Articulated) return;
            foreach (var p in body.parts) if (p && p.joint) p.joint.targetRotation = Quaternion.identity;
            if (current != null) for (int i = 0; i < current.Length; i++) current[i] = Quaternion.identity;
            ActivePose = "";
        }

        public void ResetState() => Relax();
    }
}
