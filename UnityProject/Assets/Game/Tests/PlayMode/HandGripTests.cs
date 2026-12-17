using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 21 (UE-15): la mano toma la forma de la superficie que agarra. Comprueba que cada punto de agarre del bar tiene
    /// un perfil (no queda con la mano generica), que al agarrar el cinturon y el asa los dedos quedan distintos, y que la
    /// forma es solo presentacion: el agarre se crea igual. No juzga si se ve bien: eso queda para las capturas.
    [Timeout(120000)]
    public class HandGripTests
    {
        PlayerMotor player; PlayerHands hands; NpcBrain npc;

        [UnitySetUp]
        public IEnumerator Load()
        {
            LabInput.ClearSimulated(); LabInput.TestFocus = true; // la mano local solo dibuja el agarre con la ventana enfocada
            SceneManager.LoadScene("Bar_LastRound");
            yield return null; yield return new WaitForFixedUpdate();
            for (float t = 0; t < 5f && PlayerControls.Local == null; t += Time.unscaledDeltaTime) yield return null;
            Assert.IsNotNull(PlayerControls.Local);
            player = Object.FindAnyObjectByType<PlayerMotor>(); hands = player.GetComponent<PlayerHands>();
            npc = Object.FindAnyObjectByType<NpcBrain>(); npc.brainEnabled = false;
            yield return new WaitForFixedUpdate();
        }

        [UnityTearDown]
        public IEnumerator Done() { LabInput.TestFocus = false; if (hands) { hands.DebugHoldRight = null; hands.ReleaseAll(ReleaseReason.Debug); } yield return null; }

        [Test]
        public void EverySocketInTheBar_HasAHandShape()
        {
            Assert.IsTrue(HandRig.PerSurface);
            var ids = GrabSocket.All.Select(s => s.socketId).Distinct().ToList();
            Assert.Greater(ids.Count, 5);
            var missing = ids.Where(id => HandRig.GripFor(id) == HandGrip.Open).ToList();
            Debug.Log("[Grip] " + string.Join(", ", ids.Select(id => id + "=" + HandRig.GripFor(id))));
            Assert.IsEmpty(missing, "puntos sin forma de mano: " + string.Join(", ", missing));
            Assert.AreEqual(HandGrip.Hook, HandRig.GripFor("belt"));
            Assert.AreEqual(HandGrip.Bar, HandRig.GripFor("cart_handle"));
            Assert.AreEqual(HandGrip.Fabric, HandRig.GripFor("shoulder_l"));
            Assert.AreEqual(HandGrip.Limb, HandRig.GripFor("ankle_r"));
            Assert.AreEqual(HandGrip.Cup, HandRig.GripFor("glass"));
        }

        IEnumerator GrabWithRight(string id)
        {
            hands.DebugHoldRight = false; hands.ReleaseAll(ReleaseReason.Debug);
            var s = GrabSocket.ById(id); Assert.IsNotNull(s, id);
            Vector3 owner = s.body ? s.body.worldCenterOfMass : s.Position - Vector3.forward;
            Vector3 away = s.Position - owner; away.y = 0f; if (away.sqrMagnitude < 1e-4f) away = Vector3.back;
            Vector3 stand = s.Position + away.normalized * 0.55f; stand.y = 0f;
            player.Body.position = stand; player.transform.position = stand; player.Body.linearVelocity = Vector3.zero;
            player.SetYawPitch(Quaternion.LookRotation(-away).eulerAngles.y, 45f);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(GrabResult.Ok, hands.ForceGrab(1, s), $"agarra {id}"); hands.DebugHoldRight = true; // despues: si no, la mano agarra sola lo que tiene enfrente
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(id, hands.HeldSocketId(1));
        }

        /// Sesion 25 (capturas en movimiento): la luz de relleno del tio iba a 1,1 m de el hacia la camara. Con el jugador cerca o
        /// la mano estirada, caia al lado de los brazos propios, y la manga, el puño y el antebrazo salian blancos quemados.
        /// Renderiza la vista del jugador tres veces, sin posprocesado (el resplandor del tio iluminado se derrama sobre lo que
        /// tiene cerca y no es luz directa): con esa luz, sin ella y con los brazos de un magenta plano sin luz, que marca sus
        /// pixeles (sacarlos no sirve: el sombreado de contacto del tio tambien cambia alrededor de la mano). En los brazos la
        /// luz de relleno no cambia nada; en la imagen si (al tio lo sigue alumbrando).
        [UnityTest]
        public IEnumerator FillLight_LightsTheUncle_ButNotTheOwnArms()
        {
            var fill = Object.FindAnyObjectByType<CharacterFill>(); Assert.IsNotNull(fill, "el bar tiene la luz de relleno del tio");
            var lamp = fill.GetComponent<Light>(); var cam = Camera.main;
            var bounce = cam.transform.Find("Hands_Bounce");
            Assert.IsNotNull(bounce);
            var palm = hands.Rig(1).transform.Find("GripPose/Palm").GetComponent<Renderer>();
            int layer = RenderingLayerMask.NameToRenderingLayer("Manos");
            Assert.Greater(layer, 0);
            Assert.AreNotEqual(0u, palm.renderingLayerMask & (1u << layer));
            Assert.AreEqual(0u, palm.renderingLayerMask & CharacterFill.UncleLayer);
            var rt = new RenderTexture(640, 360, 24); var tex = new Texture2D(640, 360, TextureFormat.RGBA32, false);
            var camData = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam);
            var idMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); idMat.SetColor("_BaseColor", Color.magenta);
            bool post = camData.renderPostProcessing;
            try
            {
                foreach (var id in new[] { "belt", "forearm_r", "shoulder_l" })
                {
                    yield return GrabWithRight(id);
                    Assert.IsTrue(lamp.enabled && lamp.intensity > 0f && !fill.Blocked, $"{id}: la luz de relleno esta prendida (tapada={fill.Blocked})");
                    cam.targetTexture = rt; camData.renderPostProcessing = false;
                    Color[] on = Shot(cam, rt, tex);
                    float keep = lamp.intensity; lamp.intensity = 0f;
                    Color[] off = Shot(cam, rt, tex);
                    lamp.intensity = keep;
                    var arms = new System.Collections.Generic.List<(Renderer r, Material[] m)>();
                    for (int h = 0; h < 2; h++)
                        foreach (var r in hands.Rig(h).GetComponentsInChildren<Renderer>())
                            if (r.enabled) { arms.Add((r, r.sharedMaterials)); r.sharedMaterials = Enumerable.Repeat(idMat, r.sharedMaterials.Length).ToArray(); }
                    Color[] ids = Shot(cam, rt, tex);
                    foreach (var (r, m) in arms) r.sharedMaterials = m;
                    cam.targetTexture = null; camData.renderPostProcessing = post;
                    // brazo: magenta en la toma marcada; se recorta 1 px del borde (suavizado)
                    var raw = new bool[on.Length];
                    for (int k = 0; k < on.Length; k++) raw[k] = ids[k].r > 0.9f && ids[k].g < 0.1f && ids[k].b > 0.9f;
                    var arm = Erode(Erode(raw, 640, 360, 1, true), 640, 360, 1, false);
                    double sum = 0, armSum = 0; float top = 0f; int armPx = 0; var armD = new System.Collections.Generic.List<float>();
                    for (int k = 0; k < on.Length; k++)
                    {
                        float d = Lum(on[k]) - Lum(off[k]); sum += d; top = Mathf.Max(top, d);
                        if (!arm[k]) continue;
                        armPx++; armSum += Mathf.Abs(d); armD.Add(Mathf.Abs(d));
                    }
                    armD.Sort();
                    float armMean = armPx > 0 ? (float)(armSum / armPx) : 0f, p95 = armPx > 0 ? armD[(int)(armPx * 0.95f)] : 0f;
                    Debug.Log($"[Fill] {id}: imagen +{sum / on.Length:0.0000} de media, hasta +{top:0.00}; brazos {armPx} px, cambio medio {armMean:0.0000}, p95 {p95:0.000}");
                    Assert.Greater(armPx, 2000, $"{id}: los brazos a la vista");
                    Assert.LessOrEqual(armMean, 2f / 255f, $"{id}: la luz de relleno cambia los brazos en {armMean:0.000} de media (p95 {p95:0.000})");
                    Assert.Greater(top, 0.05f, $"{id}: la luz de relleno sigue alumbrando algo (al tio)");
                }
            }
            finally { cam.targetTexture = null; camData.renderPostProcessing = post; Object.Destroy(rt); Object.Destroy(tex); Object.Destroy(idMat); }
        }

        /// Sesion 25 (capturas en movimiento): arrastrado de los tobillos, con las piernas hacia la camara, la luz de relleno
        /// quedaba encima de las rodillas y los muslos del tio salian blancos. Mide con los vertices de sus mallas, gorro y
        /// pompon incluidos (no con los colliders que usa la luz): la parte mas cerca no recibe mas del 130 % de lo que recibiria
        /// a CharacterFill.MinDist con la intensidad de la escena (de pie, la cara queda a unos 0,8 m: es lo diseñado), y el
        /// pecho recibe al menos el 80 % de la luz prevista. De pie, agarrado del cinturon, y en el piso.
        [UnityTest]
        public IEnumerator FillLight_DoesNotBurnTheUncle_LyingWithLegsTowardTheCamera()
        {
            var fill = Object.FindAnyObjectByType<CharacterFill>(); Assert.IsNotNull(fill, "el bar tiene la luz de relleno del tio");
            var lamp = fill.GetComponent<Light>(); var body = npc.GetComponent<NpcBody>();
            float d0 = CharacterFill.Out * CharacterFill.Out + CharacterFill.Up * CharacterFill.Up;
            var baked = new Mesh(); var verts = new System.Collections.Generic.List<Vector3>();
            try
            {
                foreach (var pose in new[] { "de pie", "en el piso" }) // de pie primero: con el cerebro apagado no se levanta
                {
                    if (pose == "en el piso")
                    {   // boca arriba en el medio del salon, la cabeza hacia la barra y los pies hacia el jugador
                        hands.DebugHoldRight = false; hands.ReleaseAll(ReleaseReason.Debug);
                        Quaternion lying = Quaternion.LookRotation(Vector3.up, Vector3.forward);
                        Vector3 pelvisLocal = body.transform.InverseTransformPoint(body.pelvis.position);
                        body.TeleportTo(new Vector3(1.5f, 0.25f, 5f) - lying * pelvisLocal, lying); body.SetFallen("prueba");
                        Vector3 stand = new Vector3(1.5f, 0f, 3.4f);
                        player.Body.position = stand; player.transform.position = stand; player.Body.linearVelocity = Vector3.zero;
                        player.SetYawPitch(0f, 35f);
                        yield return new WaitForSeconds(1.2f);
                    }
                    else yield return GrabWithRight("belt");
                    yield return new WaitForSeconds(0.6f); // la luz sube a 3 m/s
                    Assert.IsFalse(fill.Blocked, $"{pose}: la luz llega al tio");
                    Vector3 L = fill.transform.position, chest = body.ChestPosition;
                    float near = float.MaxValue; string nearName = "";
                    foreach (var r in body.GetComponentsInChildren<Renderer>())
                    {
                        if (!r.enabled) continue;
                        Matrix4x4 w;
                        if (r is SkinnedMeshRenderer smr) { if (!smr.sharedMesh || !smr.sharedMesh.isReadable) continue; smr.BakeMesh(baked, true); baked.GetVertices(verts); w = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one); }
                        else if (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh && mf.sharedMesh.isReadable) { mf.sharedMesh.GetVertices(verts); w = r.transform.localToWorldMatrix; }
                        else continue;
                        foreach (var v in verts) { float d = Vector3.Distance(w.MultiplyPoint3x4(v), L); if (d < near) { near = d; nearName = r.name; } }
                    }
                    float dc = (L - chest).magnitude, cap = fill.FullIntensity / (CharacterFill.MinDist * CharacterFill.MinDist);
                    float nearShare = lamp.intensity / (near * near) / cap, chestShare = lamp.intensity / (dc * dc) / (fill.FullIntensity / d0);
                    Debug.Log($"[FillNear] {pose}: luz subida {fill.Lift:0.00} m, atenuada {fill.NearDim:0.00}; lo mas cerca {nearName} a {near:0.00} m ({nearShare:0.00} del tope), pecho a {dc:0.00} m ({chestShare:0.00} de lo previsto)");
                    Assert.LessOrEqual(nearShare, 1.3f, $"{pose}: {nearName} a {near:0.00} m de la luz recibe {nearShare:0.00} del tope (luz en {L}, pecho en {chest})");
                    Assert.GreaterOrEqual(chestShare, 0.8f, $"{pose}: el pecho del tio recibe {chestShare:0.00} de la luz de relleno prevista");
                }
            }
            finally { Object.Destroy(baked); }
        }

        /// Pixel que sigue marcado solo si lo estan todos los de alrededor (r a cada lado, en una direccion).
        static bool[] Erode(bool[] m, int w, int h, int r, bool horizontal)
        {
            var o = new bool[m.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool all = true;
                    for (int k = -r; k <= r && all; k++)
                    {
                        int xx = horizontal ? x + k : x, yy = horizontal ? y : y + k;
                        all = xx >= 0 && xx < w && yy >= 0 && yy < h && m[yy * w + xx];
                    }
                    o[y * w + x] = all;
                }
            return o;
        }

        static Color[] Shot(Camera cam, RenderTexture rt, Texture2D tex)
        {
            cam.Render();
            var was = RenderTexture.active; RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = was;
            return tex.GetPixels();
        }

        static float Lum(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        [UnityTest]
        public IEnumerator BeltAndHandle_CloseTheHandDifferently()
        {
            var rig = hands.Rig(1); Assert.IsNotNull(rig);
            yield return GrabWithRight("belt");
            Assert.AreEqual(HandGrip.Hook, rig.Grip);
            var thumbBelt = rig.transform.Find("GripPose/Thumb").localEulerAngles.x;
            var beltPose = rig.transform.Find("GripPose").localEulerAngles.x;
            yield return GrabWithRight("cart_handle");
            Assert.AreEqual(HandGrip.Bar, rig.Grip);
            var thumbBar = rig.transform.Find("GripPose/Thumb").localEulerAngles.x;
            var barPose = rig.transform.Find("GripPose").localEulerAngles.x;
            Debug.Log($"[Grip] pulgar cinturon {thumbBelt:0} asa {thumbBar:0}; muñeca cinturon {beltPose:0} asa {barPose:0}");
            Assert.Greater(thumbBar - thumbBelt, 40f, "en el asa el pulgar se cierra; en el cinturon queda estirado afuera");
            Assert.Greater(Mathf.DeltaAngle(barPose, beltPose), 15f, "en el cinturon la muñeca baja (gancho)");
            hands.ReleaseAll(ReleaseReason.Debug); hands.DebugHoldRight = null;
        }

        /// Sesion 25: el punto de la silla, el vaso y el antebrazo del tio esta dentro de su collider, y la mano visible quedaba
        /// adentro (la silla la tapaba entera; los dedos salian por el otro lado del vaso). Agarrando, la mano queda afuera del
        /// collider que contiene el punto y cerca de su superficie. En la manija de la puerta (el punto esta dentro de la hoja,
        /// de 6 cm) la mano sigue en el punto, como antes: si se apoyara en la hoja quedaria detras del canto.
        [UnityTest]
        public IEnumerator Grabbing_RestsTheHandOnTheSurface_NotInsideTheObject()
        {
            foreach (var id in new[] { "chair", "glass", "forearm_r" })
            {
                yield return GrabWithRight(id);
                var s = GrabSocket.ById(id); Vector3 hand = hands.HandVisual(1).position;
                var cols = (s.body ? s.body.GetComponentsInChildren<Collider>() : s.GetComponentsInParent<Collider>())
                    .Where(c => c.enabled && !c.isTrigger && PlayerHands.HalfThickness(c) >= PlayerHands.GripThinHalf && (c.ClosestPoint(s.Position) - s.Position).sqrMagnitude < 1e-6f).ToList();
                Assert.IsNotEmpty(cols, $"{id}: el punto esta dentro de un collider grueso del objeto");
                foreach (var c in cols)
                {
                    float gap = Vector3.Distance(c.ClosestPoint(hand), hand);
                    Debug.Log($"[Grip] {id}: mano a {gap:0.000} m de la superficie de {c.name} (punto a {Vector3.Distance(hand, s.Position):0.000} m)");
                    Assert.Greater(gap, 0.001f, $"{id}: la mano visible no queda dentro de {c.name} (adentro la distancia es 0)");
                    Assert.Less(gap, 0.15f, $"{id}: la mano queda contra la superficie de {c.name}");
                }
            }
            yield return GrabWithRight("door_handle");
            float off = Vector3.Distance(hands.HandVisual(1).position, GrabSocket.ById("door_handle").Position);
            Assert.Less(off, 0.06f, $"manija: la mano sigue en el punto ({off:0.000} m)");
            hands.DebugHoldRight = false; hands.ReleaseAll(ReleaseReason.Debug); hands.DebugHoldRight = null;
        }

        /// Sesion 25: el cinturon no esta dentro de ningun collider (la malla visible del tio es mas ancha que sus colliders) y la
        /// mano que lo agarraba quedaba hundida en la panza, tapada por la camisa. Comprobacion independiente de PlayerHands: un
        /// collider temporal con la malla horneada en ese momento; el rayo de la mano al cinturon tiene que cruzar la superficie
        /// (desde adentro no la cruza: las consultas no ven caras traseras) y poco despues de salir de la mano.
        [UnityTest]
        public IEnumerator GrabbingTheBelt_RestsTheHandOnTheShirt_NotInsideTheBelly()
        {
            var smr = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).Single(r => r.name == "Uncle_S21_Body");
            Assert.IsTrue(smr.sharedMesh.isReadable, "la malla del tio es legible (si no, en la build no hay nada que medir)");
            yield return GrabWithRight("belt");
            Assert.AreEqual("belt", hands.HeldSocketId(1), "agarrado del cinturon");
            var s = GrabSocket.ById("belt"); Vector3 hand = hands.HandVisual(1).position;
            var mesh = new Mesh(); smr.BakeMesh(mesh, true);
            var probe = new GameObject("BellyProbe"); probe.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
            var mc = probe.AddComponent<MeshCollider>(); mc.sharedMesh = mesh;
            Physics.SyncTransforms();
            Vector3 d = s.Position - hand;
            bool crosses = mc.Raycast(new Ray(hand, d.normalized), out var hit, d.magnitude);
            Object.DestroyImmediate(probe); Object.DestroyImmediate(mesh);
            Debug.Log($"[Grip] cinturon: mano a {(crosses ? hit.distance : -1f):0.000} m de la camisa, a {d.magnitude:0.000} m del punto");
            Assert.IsTrue(crosses, $"la mano visible queda fuera de la panza (a {d.magnitude:0.000} m del punto, sin cruzar la camisa)");
            Assert.Less(hit.distance, 0.12f, "la mano queda contra la camisa");
            hands.DebugHoldRight = false; hands.ReleaseAll(ReleaseReason.Debug); hands.DebugHoldRight = null;
        }

        /// Sesion 25: el vaso se llevaba con la orientacion que tenia. Caido, quedaba a lo largo del brazo y la mano entraba por
        /// el fondo. Agarrado de costado y levantado, se endereza en poco mas de un segundo; la mano lo toma por el costado.
        [UnityTest]
        public IEnumerator HeldGlass_StandsUpright()
        {
            var glass = Object.FindAnyObjectByType<DecoyGlass>(); Assert.IsNotNull(glass);
            var rb = glass.GetComponent<Rigidbody>();
            rb.rotation = Quaternion.Euler(0f, 0f, 90f) * rb.rotation; glass.transform.rotation = rb.rotation; rb.angularVelocity = Vector3.zero;
            yield return new WaitForFixedUpdate();
            float tilt0 = Vector3.Angle(glass.transform.up, Vector3.up);
            Assert.Greater(tilt0, 60f, "arranca de costado");
            yield return GrabWithRight("glass"); // espera 0,8 s agarrado
            // levantarlo de la mesa, como al llevarlo: apoyado, la mesa no lo deja girar
            float yaw = player.transform.eulerAngles.y;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime) { player.SetYawPitch(yaw, 5f); yield return null; }
            float tilt = Vector3.Angle(glass.transform.up, Vector3.up);
            Debug.Log($"[Grip] vaso: de {tilt0:0} a {tilt:0} grados con la vertical, agarrado");
            Assert.AreEqual("glass", hands.HeldSocketId(1), "sigue agarrado");
            Assert.Less(tilt, 15f, "agarrado, el vaso se endereza");
            hands.DebugHoldRight = false; hands.ReleaseAll(ReleaseReason.Debug); hands.DebugHoldRight = null;
        }

        /// Desde los ojos del propio jugador el puño de la manga tapaba la mano al agarrar: agarrando, la mano apunta desde el
        /// hombro y la manga se corre hacia atras (la muñeca queda a la vista); al soltar vuelve a la pose de reposo.
        [UnityTest]
        public IEnumerator Grabbing_TurnsTheHandFromTheShoulder_AndPullsTheSleeveBack()
        {
            var rig = hands.Rig(1); var t = hands.HandVisual(1); var cam = hands.cam;
            Assert.IsNotNull(rig); Assert.IsNotNull(cam); Assert.IsTrue(HandRig.ShoulderAim);
            var sleeve = rig.transform.Find("GripPose/SleeveRoot"); Assert.IsNotNull(sleeve);
            yield return GrabWithRight("cart_handle");
            float aimed = Vector3.Angle(t.forward, cam.transform.forward);
            Vector3 palm = cam.WorldToViewportPoint(rig.transform.Find("GripPose/Palm").position), cuff = cam.WorldToViewportPoint(rig.Cuff.transform.position);
            Debug.Log($"[Grip] agarrando: angulo con la mirada {aimed:0.0}, manga {sleeve.localPosition.z:0.000}, palma-puño en pantalla {Vector2.Distance(palm, cuff):0.000}");
            Assert.Greater(aimed, 10f, "la mano apunta desde el hombro, no hacia donde mira la camara");
            Assert.Less(sleeve.localPosition.z, -0.06f, "la manga se corre hacia atras");
            Assert.Greater(Vector2.Distance(palm, cuff), 0.03f, "el puño no queda encima de la palma en pantalla");
            hands.DebugHoldRight = false; hands.ReleaseAll(ReleaseReason.Debug);
            yield return new WaitForSeconds(1.2f);
            Assert.Less(Vector3.Angle(t.forward, cam.transform.forward), 3f, "suelta: vuelve a la pose de reposo");
            Assert.Greater(sleeve.localPosition.z, -0.01f, "suelta: la manga vuelve");
            hands.DebugHoldRight = null;
        }
    }
}
