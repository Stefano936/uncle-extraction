using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 22: el tio se soltaba del carrito y se levantaba parado encima. El carrito salia a ~32 m/s y lanzaba al jugador
    /// de al lado (hasta 17 m/s, a veces fuera del bar). Con -ueOldCartGetUp fallan.
    public class CartGetUpTests
    {
        NpcBody body; UncleGetUp getUp; TransportCart cart; Rigidbody cartRb; PlayerMotor me; PlayerHands hands; GrabSocket handle;

        class Holder : IGrabOwner { public Vector3 at; public string OwnerName => "prueba"; public bool CanGrab => true; public Vector3 HandOrigin(int h) => at; }

        [UnitySetUp]
        public IEnumerator Load()
        {
            GrabRegistry.Verbose = false; LabInput.ClearSimulated();
            SceneManager.LoadScene("Bar_LastRound");
            yield return null; yield return new WaitForFixedUpdate();
            for (float t = 0; t < 5f && PlayerControls.Local == null; t += Time.unscaledDeltaTime) yield return null;
            Assert.IsNotNull(PlayerControls.Local);
            var npc = Object.FindAnyObjectByType<NpcBrain>(); npc.brainEnabled = false;
            body = npc.GetComponent<NpcBody>(); getUp = npc.GetComponent<UncleGetUp>(); body.standUpDelay = 0.2f;
            cart = TransportCart.Instance; cartRb = cart.GetComponent<Rigidbody>(); handle = GrabSocket.ById("cart_handle");
            me = PlayerControls.Local.GetComponent<PlayerMotor>(); hands = me.GetComponent<PlayerHands>();
        }

        [TearDown] public void Clear() { Time.captureDeltaTime = 0f; }

        static IEnumerator Steps(int n) { for (int k = 0; k < n; k++) yield return new WaitForFixedUpdate(); }
        static void Put(Rigidbody rb, Vector3 p, Quaternion r)
        {
            rb.linearVelocity = rb.angularVelocity = Vector3.zero; rb.position = p; rb.rotation = r; rb.transform.SetPositionAndRotation(p, r);
        }
        bool PlayerFits(Vector3 at) => !Physics.OverlapCapsule(at + Vector3.up * 0.4f, at + Vector3.up * 1.4f, 0.3f, ~0, QueryTriggerInteraction.Ignore).Any(c => c.attachedRigidbody != me.Body);

        /// El carrito en 'at' con el tio atado; el jugador lejos.
        bool strapped;
        IEnumerator Loaded(Vector3 at, float yaw)
        {
            me.ResetState(); cart.ResetState(); body.ResetState(); strapped = false;
            Quaternion cr = Quaternion.Euler(0, yaw, 0);
            Put(cartRb, at, cr); Put(me.Body, new Vector3(-6f, 0f, 1f), Quaternion.identity);
            body.SetFallen("prueba"); body.TeleportTo(at + Vector3.up * 0.9f, Quaternion.LookRotation(Vector3.up, cr * Vector3.forward));
            yield return new WaitForFixedUpdate();
            if (!cart.Strap()) yield break;
            yield return Steps(60); strapped = cart.IsStrapped;
        }
        /// Se suelta; espera a que empiece a levantarse.
        bool began;
        IEnumerator BreakFree()
        {
            cart.Unstrap("prueba"); body.SetFallen("prueba"); yield return Steps(60); began = false;
            for (int k = 0; k < 240 && !began; k++) { began = body.TryStandUp(); yield return new WaitForFixedUpdate(); }
        }
        bool OverCart()
        {
            Vector3 p = cart.transform.InverseTransformPoint(body.pelvis.position) - cart.transform.InverseTransformPoint(cart.bed.bounds.center);
            return Mathf.Abs(p.x) < cart.bed.size.x * 0.5f && Mathf.Abs(p.z) < cart.bed.size.z * 0.5f;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator LeavesTheCart_WithoutThrowingItOrThePlayer([Values(30, 60, 120)] int fps)
        {
            Time.captureDeltaTime = 1f / fps; var bad = new List<string>(); int n = 0; float worstP = 0f, worstC = 0f;
            foreach (var place in new[] { new Vector3(1.5f, 0f, 2f), new Vector3(3f, 0f, -3.6f) }) // salon; vereda, junto a la fachada
            foreach (int yaw in new[] { 0, 90, 200, 290 })
            foreach (int side in new[] { -1, 0, 45, 90, 135, 180, 225, 270, 315 }) // -1: con las dos manos en el asa
            {
                string id = $"{place} yaw={yaw} jugador={side}";
                yield return Loaded(place, yaw); Assert.IsTrue(strapped, id);
                Vector3 outward = handle.Position - cartRb.position; outward.y = 0f;
                Vector3 at = side < 0 ? handle.Position + outward.normalized * 0.7f : cartRb.position + Quaternion.Euler(0, side, 0) * Vector3.forward * 1.15f; at.y = 0f;
                if (!PlayerFits(at)) continue;
                Vector3 look = cartRb.position - at; me.SetYawPitch(Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, 0f); Put(me.Body, at, Quaternion.LookRotation(new Vector3(look.x, 0, look.z)));
                if (side < 0) { hands.DebugHoldLeft = hands.DebugHoldRight = true; hands.ForceGrab(0, handle); hands.ForceGrab(1, handle); }
                yield return Steps(20);
                yield return BreakFree();
                if (!began) bad.Add($"{id}: no se levanta");
                else
                {
                    n++; float p = 0f, c = 0f; Vector3 p0 = me.Body.position;
                    for (int k = 0; k < 150; k++) { yield return new WaitForFixedUpdate(); p = Mathf.Max(p, me.Body.linearVelocity.magnitude); c = Mathf.Max(c, cartRb.linearVelocity.magnitude); }
                    worstP = Mathf.Max(worstP, p); worstC = Mathf.Max(worstC, c); float moved = Vector3.Distance(p0, me.Body.position);
                    if (p > 3.5f || c > 3.5f || moved > 1f) bad.Add($"{id}: jugador {p:0.0} m/s y {moved:0.0} m, carrito {c:0.0} m/s");
                    if (body.GettingUp || OverCart()) bad.Add($"{id}: termina en {body.pelvis.position} con el carrito en {cartRb.position}");
                }
                hands.DebugHoldLeft = hands.DebugHoldRight = null; hands.ReleaseAll(ReleaseReason.Reset);
            }
            Debug.Log($"[CartUp] {fps} fps: {n} veces; peor jugador={worstP:0.0} m/s carrito={worstC:0.0} m/s; problemas={bad.Count}\n" + string.Join("\n", bad));
            Assert.Greater(n, 50); Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// Lo agarran o lo vuelven a atar mientras baja: nada sale despedido y la correa queda puesta.
        [UnityTest, Timeout(300000)]
        public IEnumerator CaughtWhileLeaving_StaysCalm([Values(false, true)] bool strapAgain)
        {
            Time.captureDeltaTime = Time.fixedDeltaTime; var bad = new List<string>(); var belt = GrabSocket.ById("belt");
            foreach (int yaw in new[] { 0, 90, 200 })
            foreach (float cut in new[] { 0.1f, 0.3f, 0.5f, 0.7f, 0.9f })
            {
                string id = $"yaw={yaw} corte={cut}"; yield return Loaded(new Vector3(1.5f, 0f, 2f), yaw); Assert.IsTrue(strapped, id);
                yield return BreakFree(); Assert.IsTrue(began, id);
                while (body.GettingUp && getUp.Progress01 < cut) yield return new WaitForFixedUpdate();
                GrabLink link = null; bool ok = strapAgain ? cart.Strap() : GrabRegistry.TryCreate(new Holder { at = belt.Position }, 0, belt, out link) == GrabResult.Ok;
                if (!ok) { bad.Add($"{id}: no se pudo ({cart.LastFailure})"); continue; }
                float c = 0f, u = 0f;
                for (int k = 0; k < 90; k++) { yield return new WaitForFixedUpdate(); c = Mathf.Max(c, cartRb.linearVelocity.magnitude); if (k > 35) u = Mathf.Max(u, body.Body.linearVelocity.magnitude); }
                if (link != null) GrabRegistry.Release(link.id, ReleaseReason.Reset);
                Debug.Log($"[CartUp] {id} correa={strapAgain}: carrito {c:0.0} m/s, tio {u:0.0} m/s, atado={cart.IsStrapped}, carrito en {cartRb.position}");
                if (c > 4f || u > 6f || cart.IsStrapped != strapAgain || body.GettingUp) bad.Add($"{id}: carrito {c:0.0} m/s, tio {u:0.0} m/s, atado={cart.IsStrapped}");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// Un jugador se mete donde el tio se esta parando, con una pared detras: se separan sin cruzar la pared.
        [UnityTest, Timeout(300000)]
        public IEnumerator PlayerInsideHim_WhenHeFinishes_IsNotPushedThroughTheWall([Values(30, 60)] int fps)
        {
            Time.captureDeltaTime = 1f / fps; var L = LevelLayout.Current; var bad = new List<string>();
            foreach (float x in new[] { 2.2f, 3f, 4f })
            foreach (float gap in new[] { 0.45f, 0.6f })
            foreach (float off in new[] { 0f, 0.15f, -0.15f })
            {
                string id = $"x={x} gap={gap} off={off}"; me.ResetState(); cart.ResetState(); body.ResetState(); Put(me.Body, new Vector3(-6f, 0f, 1f), Quaternion.identity);
                body.SetFallen("prueba"); body.TeleportTo(new Vector3(x, 0.35f, L.doorZ - 1.1f), Quaternion.LookRotation(Vector3.up, Vector3.right)); yield return Steps(60);
                bool up = false; for (int k = 0; k < 200 && !up; k++) { up = body.TryStandUp(); yield return new WaitForFixedUpdate(); }
                if (!up) { bad.Add($"{id}: no se levanta"); continue; }
                while (body.GettingUp && getUp.Progress01 < 0.9f) yield return new WaitForFixedUpdate();
                Put(me.Body, new Vector3(body.pelvis.position.x + off, 0f, L.doorZ - gap - 0.2f), Quaternion.identity); float p = 0f;
                for (int k = 0; k < 120; k++) { yield return new WaitForFixedUpdate(); p = Mathf.Max(p, me.Body.linearVelocity.magnitude); }
                Debug.Log($"[CartUp] {fps} fps {id}: jugador {p:0.0} m/s, queda en {me.Body.position}, tio en {body.pelvis.position}");
                if (p > 5f || me.Body.position.z > L.doorZ - 0.3f) bad.Add($"{id}: jugador {p:0.0} m/s, queda en {me.Body.position}");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// Le corren el carrito encima mientras se levanta (no chocan): termina de pie con las piernas adentro. Visto con el bot:
        /// se llevaba el carrito puesto y, tomando la plataforma como piso, subia a 1 m/s sin parar (llego a 310 m).
        [UnityTest, Timeout(600000)]
        public IEnumerator CartRolledIntoHim_WhileHeGetsUp_DoesNotLiftHim([Values(30, 60, 120)] int fps)
        {
            Time.captureDeltaTime = 1f / fps; var bad = new List<string>(); int n = 0;
            foreach (int yaw in new[] { 0, 60, 90 })
            foreach (var off in new[] { Vector3.zero, new Vector3(0f, 0f, 0.45f), new Vector3(0f, 0f, -0.45f), new Vector3(0.3f, 0f, 0f), new Vector3(0.6f, 0f, 0.3f) })
            foreach (bool walk in new[] { false, true })
            {
                string id = $"yaw={yaw} off={off} camina={walk}"; me.ResetState(); cart.ResetState(); body.ResetState();
                Put(me.Body, new Vector3(-6f, 0f, 1f), Quaternion.identity); Put(cartRb, new Vector3(-3f, 0f, -5f), Quaternion.identity);
                body.SetFallen("prueba"); body.TeleportTo(new Vector3(2.5f, 0.35f, -5.2f), Quaternion.LookRotation(Vector3.up, Vector3.right)); yield return Steps(60);
                bool up = false; for (int k = 0; k < 200 && !up; k++) { up = body.TryStandUp(); yield return new WaitForFixedUpdate(); }
                if (!up) { bad.Add($"{id}: no se levanta"); continue; }
                while (body.GettingUp && getUp.Progress01 < 0.8f) yield return new WaitForFixedUpdate();
                Quaternion r = Quaternion.Euler(0, yaw, 0); Vector3 at = body.pelvis.position + r * off; at.y = 0.01f; Put(cartRb, at, r);
                float h = 0f, cy = 0f, c = 0f, u = 0f;
                for (int k = 0; k < 270; k++)
                {
                    if (walk && k == 60) body.GetComponent<NpcBrain>().brainEnabled = true; // se vuelve a su banco, caminando
                    yield return new WaitForFixedUpdate();
                    h = Mathf.Max(h, body.pelvis.position.y); cy = Mathf.Max(cy, cartRb.position.y); c = Mathf.Max(c, cartRb.linearVelocity.magnitude); u = Mathf.Max(u, body.Body.linearVelocity.magnitude);
                }
                body.GetComponent<NpcBrain>().brainEnabled = false; n++;
                float apart = Vector3.Distance(new Vector3(body.pelvis.position.x, 0, body.pelvis.position.z), new Vector3(cartRb.position.x, 0, cartRb.position.z));
                bool off2 = cart.GetComponentsInChildren<Collider>().Any(a => !a.isTrigger && body.Colliders.Any(b => Physics.GetIgnoreCollision(a, b)));
                string res = $"{id}: cadera hasta {h:0.00} m, carrito hasta {cy:0.00} m de alto y {c:0.0} m/s, tio {u:0.0} m/s, separados {apart:0.0} m, postura {body.Posture}, sin choque={off2}";
                Debug.Log($"[CartUp] {fps} fps {res}");
                if (h > 1.2f || cy > 0.15f || c > 3.5f || u > 4f || walk && (apart < 1f || off2)) bad.Add(res);
            }
            Assert.AreEqual(30, n); Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// No pararse encima del carrito no puede dejarlo ahi para siempre en un lugar estrecho.
        [UnityTest, Timeout(300000)]
        public IEnumerator StillLeavesTheCart_InTightPlaces()
        {
            Time.captureDeltaTime = Time.fixedDeltaTime; var L = LevelLayout.Current; var bad = new List<string>(); int n = 0;
            foreach (var pl in new (string name, Vector3 at, float yaw)[]
            {
                ("umbral de la puerta", new Vector3(L.doorX, 0f, L.doorZ), 0f), ("umbral, al reves", new Vector3(L.doorX, 0f, L.doorZ), 180f),
                ("adentro, antes de la puerta", new Vector3(L.doorX, 0f, L.doorZ + 1.2f), 0f), ("pegado a la fachada", new Vector3(3f, 0f, L.doorZ - 0.85f), 90f),
                ("rincon del fondo", new Vector3(8.2f, 0f, 9f), 0f), ("rampa de la camioneta", new Vector3(L.vanAxisX, 0.2f, L.vanRearZ + 1.4f), 180f),
            })
            {
                yield return Loaded(pl.at, pl.yaw);
                if (!strapped) { Debug.Log($"[CartUp] {pl.name}: no entra atado ({cart.LastFailure})"); continue; }
                n++; yield return BreakFree(); yield return Steps(120);
                Debug.Log($"[CartUp] {pl.name}: empezo={began} tio={body.pelvis.position} carrito={cartRb.position}");
                if (!began || OverCart()) bad.Add($"{pl.name}: empezo={began} tio={body.pelvis.position} carrito={cartRb.position}");
            }
            Assert.Greater(n, 3); Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
