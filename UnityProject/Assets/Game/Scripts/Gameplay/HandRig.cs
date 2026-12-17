using UnityEngine;
using UnityEngine.Rendering;

namespace UncleExtraction
{
    /// Mano visible del jugador (sesion 13; reemplaza el cubo). Se arma en tiempo de ejecucion sobre el objeto Hand_L/Hand_R
    /// que ya existe en el prefab: palma, cuatro dedos y pulgar con piel, y el puño de la manga que lleva el color del
    /// estado (libre, agarrando, tensión). Los dedos se cierran al agarrar, quedan a medias mientras el agarre está pendiente
    /// y se abren al soltar; el suavizado no depende de los FPS. Solo presentación: no tiene colisión ni afecta la física.
    /// Forma de la mano al agarrar segun la superficie (sesion 21, UE-15). Solo presentacion: no cambia alcance, capacidad
    /// ni fisica del punto de agarre.
    public enum HandGrip { Open, Bar, Limb, Hook, Fabric, Cup }

    public class HandRig : MonoBehaviour
    {
        /// Forma cerrada de cada agarre: angulo de los dedos (y cuanto mas el siguiente), pulgar (cierre y giro hacia la palma)
        /// y muñeca (inclinacion y giro). Open es la mano de antes (la misma para todo).
        struct Shape { public float finger, step, thumb, thumbYaw, pitch, roll; public Shape(float f, float s, float t, float ty, float p, float r) { finger = f; step = s; thumb = t; thumbYaw = ty; pitch = p; roll = r; } }
        static readonly Shape[] Shapes =
        {
            new Shape( 95f, 3f, 35f, 38f,   0f,  0f), // Open: generica
            new Shape(108f, 2f, 70f, 12f,   0f,  0f), // Bar: asa, manija, respaldo: puño cerrado alrededor, pulgar por debajo
            new Shape( 76f, 5f, 50f, 20f,   8f,  0f), // Limb: antebrazo, tobillo: rodea algo grueso, dedos menos cerrados
            new Shape(125f, 0f,  4f, 55f,  28f,  0f), // Hook: cinturon: dedos en gancho por dentro, pulgar estirado afuera, muñeca hacia abajo
            new Shape(132f, 6f, 78f,  4f,  -8f, 18f), // Fabric: ropa del hombro: puño apretado con la tela, pulgar encima
            new Shape( 56f, 7f, 28f, 75f,   0f, 70f), // Cup: vaso: mano de costado, dedos curvos y pulgar enfrentado
        };
        /// -ueOldHands: misma mano para todo (comparar).
        public static bool PerSurface => !QaArgs.Has("-ueOldHands");
        /// Agarrando, la mano apunta desde el hombro hacia el punto (se ve desde los ojos). -ueOldHandView: alineada con la camara (comparar).
        public static bool ShoulderAim => !QaArgs.Has("-ueOldHandView");
        /// Agarre segun el punto (por su id; los puntos nuevos sin perfil quedan con la mano generica, y una prueba lo avisa).
        public static HandGrip GripFor(string socketId)
        {
            if (!PerSurface || string.IsNullOrEmpty(socketId)) return HandGrip.Open;
            string id = socketId.ToLowerInvariant();
            if (id.StartsWith("belt")) return HandGrip.Hook;
            if (id.StartsWith("shoulder") || id.StartsWith("collar") || id.StartsWith("shirt")) return HandGrip.Fabric;
            if (id.StartsWith("forearm") || id.StartsWith("ankle") || id.StartsWith("wrist")) return HandGrip.Limb;
            if (id.StartsWith("glass")) return HandGrip.Cup;
            if (id.EndsWith("handle") || id.StartsWith("chair") || id.StartsWith("rail")) return HandGrip.Bar;
            return HandGrip.Open;
        }
        public HandGrip Grip { get; private set; } = HandGrip.Open;
        Shape shape = Shapes[0]; float inner = 1f;
        public static readonly Color Skin = new Color(0.86f, 0.66f, 0.52f);
        Transform[] fingers, tips; Transform thumb, thumbTip; Renderer cuff; Transform root, pose, sleeveRoot, forearm;
        /// 0..1: cuanto se corre la manga hacia atras y se alarga el antebrazo para que la mano propia se vea al agarrar (PlayerHands).
        public float Reveal { get; set; }
        public const float RevealBack = 0.075f;
        float curl, wristStrain, pulseAt = -9f;
        /// Respuesta inmediata al clic (sesion 15): apreton y empujon cortos, locales, antes de la confirmacion del anfitrion.
        public void Pulse() { pulseAt = Time.time; }
        public void CancelPulse() { pulseAt = -9f; }
        public const float PulseTime = 0.14f;
        /// Agarre rechazado (sesion 22, UE-12): la mano se abre del todo y retrocede un instante. Con Reducir movimiento solo se abre.
        public void Refuse() { pulseAt = -9f; refusedAt = Time.time; Refusals++; }
        public int Refusals { get; private set; }
        public const float RefuseTime = 0.28f, RefuseBack = 0.035f;
        public bool Refusing => Time.time - refusedAt < RefuseTime;
        float refusedAt = -9f;
        public Renderer Cuff => cuff;
        public float Curl => curl;

        /// Construye la mano dentro de 'hand' (el cubo original queda oculto). hand: 0 = izquierda, 1 = derecha.
        public static HandRig Build(Transform hand, int side)
        {
            var old = hand.GetComponent<Renderer>();
            Material baseMat = old ? old.sharedMaterial : null;
            if (old) old.enabled = false;
            var go = new GameObject("HandRig"); go.transform.SetParent(hand, false);
            var ps = hand.localScale;
            // compensa la escala no uniforme del cubo para trabajar en metros
            go.transform.localScale = new Vector3(1f / Mathf.Max(1e-4f, ps.x), 1f / Mathf.Max(1e-4f, ps.y), 1f / Mathf.Max(1e-4f, ps.z));
            var rig = go.AddComponent<HandRig>();
            var skin = baseMat ? new Material(baseMat) : new Material(Shader.Find("Universal Render Pipeline/Lit")); skin.color = Skin; skin.name = "HandSkin";
            var sleeve = baseMat ? new Material(baseMat) : new Material(Shader.Find("Universal Render Pipeline/Lit")); sleeve.name = "HandCuff";
            var fabric = baseMat ? new Material(baseMat) : new Material(Shader.Find("Universal Render Pipeline/Lit")); fabric.name = "Sleeve"; fabric.color = new Color(0.16f, 0.2f, 0.27f);
            fabric.color = new Color(0.11f, 0.13f, 0.17f); // tela oscura mate (el material base del cubo era metalico: parecian caños)
            // sesion 21: campera de jean gastada con trama y relieve (antes un cilindro casi negro, siempre a la vista)
            var jean = Resources.Load<Material>("Materials/Player_Sleeve"); if (jean) { fabric = new Material(jean) { name = "Sleeve" }; }
            foreach (var m in new[] { fabric, skin, sleeve }) { if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", m == skin ? 0.32f : m == fabric && jean ? 0.12f : 0.08f); }
            float inner = side == 0 ? 1f : -1f; // el pulgar va hacia el centro de la pantalla

            rig.inner = inner;
            rig.root = go.transform;
            var pose = new GameObject("GripPose").transform;
            pose.SetParent(go.transform, false);
            rig.pose = pose;
            // manga: capsula larga que sale por abajo del cuadro (sin tapas planas a la vista) y puño fino con el color de estado
            // el antebrazo sale hacia la esquina inferior de su lado (como un brazo real), corto: no cruza el cuadro al mirar abajo
            // sesion 21: manga y puño cuelgan de un nodo que se corre hacia atras al agarrar (Reveal)
            var sr = new GameObject("SleeveRoot").transform; sr.SetParent(pose, false); rig.sleeveRoot = sr;
            var arm = new GameObject("ArmPivot").transform; arm.SetParent(sr, false); arm.localPosition = new Vector3(0, -0.004f, -0.085f);
            arm.localRotation = Quaternion.Euler(-28f, 18f * inner, 0f);
            if (!sleeveMesh) sleeveMesh = ToonMesh.Loft("Sleeve", new[]
            {
                new Vector4(-0.295f, 0f, 0f, 0f), new Vector4(-0.275f, 0.047f, 0.044f, 0f),
                new Vector4(-0.19f, 0.051f, 0.048f, 0f), new Vector4(-0.12f, 0.047f, 0.044f, 0.002f),
                new Vector4(-0.096f, 0.049f, 0.046f, 0.001f), new Vector4(-0.081f, 0.045f, 0.041f, -0.002f),
                new Vector4(-0.066f, 0.048f, 0.045f, 0f), new Vector4(-0.025f, 0.042f, 0.04f, 0f),
                new Vector4(-0.022f, 0f, 0f, 0f)
            }, 24, 3);
            if (!foldMesh) foldMesh = ToonMesh.Loft("RolledDenim", new[]
            {
                new Vector4(-0.059f, 0.044f, 0.042f, 0f), new Vector4(-0.055f, 0.053f, 0.05f, 0f),
                new Vector4(-0.047f, 0.055f, 0.052f, 0f), new Vector4(-0.041f, 0.052f, 0.049f, 0f),
                new Vector4(-0.032f, 0.056f, 0.052f, 0.001f), new Vector4(-0.014f, 0.054f, 0.051f, 0f),
                new Vector4(-0.009f, 0.049f, 0.046f, 0f), new Vector4(-0.008f, 0.032f, 0.03f, 0f)
            }, 28, 3);
            Sculpt(arm, "Sleeve", fabric, sleeveMesh);
            Sculpt(arm, "Sleeve_Roll", fabric, foldMesh);
            rig.cuff = Part(PrimitiveType.Capsule, "Cuff", sr, new Vector3(0, -0.002f, -0.088f), Quaternion.Euler(90, 0, 0), new Vector3(0.104f, 0.03f, 0.096f), sleeve);
            rig.forearm = Part(PrimitiveType.Capsule, "Forearm", pose, new Vector3(0, 0f, -0.06f), Quaternion.Euler(90, 0, 0), new Vector3(0.066f, 0.03f, 0.056f), skin).transform;
            if (!palmMesh) palmMesh = ToonMesh.Loft("Palm", new[]
            {
                new Vector4(-0.058f, 0f, 0f, 0f), new Vector4(-0.046f, 0.031f, 0.017f, 0f),
                new Vector4(-0.023f, 0.038f, 0.018f, 0.001f), new Vector4(0.005f, 0.043f, 0.016f, 0f),
                new Vector4(0.028f, 0.042f, 0.014f, -0.002f), new Vector4(0.04f, 0.038f, 0.011f, -0.003f),
                new Vector4(0.044f, 0f, 0f, -0.003f)
            }, 24, 3, 2.5f);
            Sculpt(pose, "Palm", skin, palmMesh);
            Part(PrimitiveType.Sphere, "ThumbBase", pose, new Vector3(0.029f * inner, -0.006f, -0.014f),
                Quaternion.Euler(0f, 23f * inner, 0f), new Vector3(0.032f, 0.03f, 0.055f), skin);
            Part(PrimitiveType.Sphere, "Wrist", pose, new Vector3(0, 0.002f, -0.045f), Quaternion.identity, new Vector3(0.07f, 0.04f, 0.05f), skin);
            // sesion 25: cada dedo en dos falanges que reparten el cierre (antes un palito rigido que giraba entero desde el
            // nudillo: al agarrar parecian varillas, no una mano cerrada) y un nudillo marcado en el dorso
            rig.fingers = new Transform[4]; rig.tips = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float x = (-0.03f + i * 0.02f) * inner;
                float len = i == 1 || i == 2 ? 0.068f : 0.056f; // medio y anular mas largos
                float r = i == 0 ? 0.0175f : 0.019f; // el meñique (lejos del pulgar) algo mas fino
                var pivot = new GameObject("Finger" + i).transform; pivot.SetParent(pose, false); pivot.localPosition = new Vector3(x, 0.004f, 0.04f);
                rig.tips[i] = Phalanges(pivot, len, r, skin);
                rig.fingers[i] = pivot;
                Part(PrimitiveType.Sphere, "Knuckle", pose, new Vector3(x, 0.007f, 0.038f), Quaternion.identity, new Vector3(r * 1.25f, r * 1.05f, r * 1.25f), skin);
            }
            var tp = new GameObject("Thumb").transform; tp.SetParent(pose, false); tp.localPosition = new Vector3(0.042f * inner, -0.004f, -0.012f);
            tp.localRotation = Quaternion.Euler(0, 38f * inner, 0);
            rig.thumbTip = Phalanges(tp, 0.054f, 0.021f, skin);
            rig.thumb = tp;
            rig.curl = 0.15f; rig.ApplyCurl();
            return rig;
        }

        /// Dos falanges a lo largo de +Z desde el pivote: la de la base y la punta, que cuelga de su propio pivote y se cierra
        /// aparte. Las tapas redondas se solapan un poco en la articulacion (queda un pliegue, sin hueco al doblar).
        static Transform Phalanges(Transform pivot, float len, float r, Material skin)
        {
            float a = len * 0.56f, b = len - a;
            Part(PrimitiveType.Capsule, "Bone", pivot, new Vector3(0, 0, a * 0.5f), Quaternion.Euler(90, 0, 0), new Vector3(r, a * 0.5f + r * 0.25f, r), skin);
            var tip = new GameObject("Tip").transform; tip.SetParent(pivot, false); tip.localPosition = new Vector3(0, 0, a);
            Part(PrimitiveType.Capsule, "Bone", tip, new Vector3(0, 0, b * 0.5f), Quaternion.Euler(90, 0, 0), new Vector3(r * 0.92f, b * 0.5f + r * 0.12f, r * 0.92f), skin);
            return tip;
        }

        // Perfiles en metros a lo largo del brazo. Una malla compartida por las dos manos y todos los jugadores.
        static Mesh palmMesh, sleeveMesh, foldMesh;
        static void Sculpt(Transform parent, string name, Material material, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Renderer Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material m)
        {
            var g = GameObject.CreatePrimitive(type); g.name = name;
            var c = g.GetComponent<Collider>(); if (c) { c.enabled = false; Destroy(c); }
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = rot; g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true;
            return r;
        }

        /// 0 = abierta, 1 = cerrada. Se llama cada cuadro desde PlayerHands.
        public void Set(float targetCurl, Color cuffColor, float strain, int hand, HandGrip grip = HandGrip.Open)
        {
            Grip = grip; var g = Shapes[(int)grip]; float k = Smooth.Factor(0.3f);
            shape = new Shape(Mathf.Lerp(shape.finger, g.finger, k), Mathf.Lerp(shape.step, g.step, k), Mathf.Lerp(shape.thumb, g.thumb, k),
                              Mathf.Lerp(shape.thumbYaw, g.thumbYaw, k), Mathf.Lerp(shape.pitch, g.pitch, k), Mathf.Lerp(shape.roll, g.roll, k));
            float pulse = Mathf.Clamp01(1f - (Time.time - pulseAt) / PulseTime);
            bool refusing = Refusing && targetCurl < 1f; // si en el medio agarro, gana el agarre
            if (refusing) { pulse = 0f; targetCurl = -0.12f; } // palma estirada, mas abierta que en reposo
            curl = Mathf.Lerp(curl, refusing ? targetCurl : Mathf.Max(targetCurl, 0.48f * pulse), Smooth.Factor(pulse > 0f || refusing ? 0.6f : 0.35f));
            wristStrain = Mathf.Lerp(wristStrain, strain, Smooth.Factor(0.2f));
            if (root && root.parent)
            {
                bool reduced = GameSettings.ReduceMotion;
                float push = refusing ? -RefuseBack * Mathf.Sin(Mathf.Clamp01((Time.time - refusedAt) / RefuseTime) * Mathf.PI) : 0.025f * Mathf.Sin(pulse * Mathf.PI);
                root.localPosition = reduced ? Vector3.zero : new Vector3(0f, 0f, push / Mathf.Max(1e-4f, root.parent.localScale.z));
                float bend = wristStrain * (reduced ? 7f : 20f);
                if (pose) pose.localRotation = Quaternion.Euler(-bend + shape.pitch * curl, 0f, (hand == 0 ? -0.5f : 0.5f) * bend + shape.roll * curl * inner);
            }
            if (cuff) cuff.material.color = cuffColor;
            float rv = Mathf.Clamp01(Reveal);
            if (sleeveRoot) sleeveRoot.localPosition = new Vector3(0f, 0f, -RevealBack * rv);
            // el antebrazo de piel se alarga hacia atras lo mismo que se corrio la manga (sin hueco entre muñeca y puño)
            if (forearm) { forearm.localPosition = new Vector3(0f, 0f, -0.06f - 0.5f * RevealBack * rv); forearm.localScale = new Vector3(0.066f, 0.03f + 0.5f * RevealBack * rv, 0.056f); }
            ApplyCurl();
        }

        void ApplyCurl()
        {
            // el cierre de cada dedo se reparte entre la base y la punta: la punta termina casi con el mismo angulo que tenia el
            // dedo rigido de antes, pero la mano se ve curvada alrededor de lo que agarra
            if (fingers != null)
                for (int i = 0; i < fingers.Length; i++)
                {
                    // El cierre se escalona desde el meñique y converge en la pose de contacto.
                    float transit = Mathf.Clamp01(curl) * (1f - Mathf.Clamp01(curl));
                    float flex = curl + (1.5f - i) * 0.22f * transit;
                    float angle = Mathf.LerpUnclamped(8f, shape.finger + i * shape.step, flex);
                    if (fingers[i]) fingers[i].localRotation = Quaternion.Euler(angle * 0.55f, 0, 0);
                    if (tips != null && tips[i]) tips[i].localRotation = Quaternion.Euler(angle * 0.5f - 14f * transit, 0, 0);
                }
            float thumbClose = Mathf.Lerp(0f, shape.thumb, curl);
            if (thumb) thumb.localRotation = Quaternion.Euler(thumbClose * 0.7f, Mathf.Lerp(38f, shape.thumbYaw, curl) * inner, 0);
            if (thumbTip) thumbTip.localRotation = Quaternion.Euler(thumbClose * 0.4f, 0, 0);
        }
    }
}
