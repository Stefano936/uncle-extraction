using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 22: atado al carrito, el tio atravesaba la plataforma y arrastraba por el piso; entrando a la camioneta se
    /// enganchaba con la rampa y las hojas (tres intentos del bot de mas de 4 min). Comparar con -ueOldStrap.
    [Timeout(900000)]
    public class StrappedUncleTests
    {
        protected virtual string Scene => "Bar_LastRound";
        NpcBrain npc; NpcBody body; PlayerMotor player; PlayerHands hands; TransportCart cart; Rigidbody crb; LevelLayout L;

        [UnitySetUp]
        public IEnumerator Load()
        {
            GrabRegistry.Verbose = false; LabInput.ClearSimulated(); SceneManager.LoadScene(Scene); yield return null; yield return new WaitForFixedUpdate();
            for (float t = 0; t < 5f && PlayerControls.Local == null; t += Time.unscaledDeltaTime) yield return null;
            Assert.IsNotNull(PlayerControls.Local);
            npc = Object.FindAnyObjectByType<NpcBrain>(); body = npc.GetComponent<NpcBody>(); player = Object.FindAnyObjectByType<PlayerMotor>(); hands = player.GetComponent<PlayerHands>();
            cart = TransportCart.Instance; crb = cart.GetComponent<Rigidbody>(); L = LevelLayout.Current; npc.brainEnabled = false;
        }
        [TearDown] public void Clear() { Time.captureDeltaTime = 0f; LabInput.ClearSimulated(); }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        Vector3 Me => Flat(player.transform.position);
        static void Hold(Act a, bool on) => LabInput.Simulated[(int)a] = on;
        static IEnumerator Steps(int n) { for (int k = 0; k < n; k++) yield return new WaitForFixedUpdate(); }
        void LookAt(Vector3 p) { Vector3 to = p - hands.cam.transform.position, f = Flat(to); player.SetYawPitch(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, Mathf.Clamp(-Mathf.Atan2(to.y, Mathf.Max(0.05f, f.magnitude)) * Mathf.Rad2Deg, -80f, 80f)); }
        void MoveWorld(Vector3 d) { d = Quaternion.Euler(0, -player.Yaw, 0) * Flat(d).normalized; LabInput.SimulatedMove = new Vector2(d.x, d.z); }
        void PutPlayer(Vector3 at) { player.Body.position = player.transform.position = at; player.Body.linearVelocity = Vector3.zero; }
        bool Held => hands.HeldSocketId(0) == "cart_handle" && hands.HeldSocketId(1) == "cart_handle";

        IEnumerator LoadedAt(Vector3 at, float yaw)
        {
            LabInput.ClearSimulated(); cart.ResetState(); body.ResetState(); npc.ResetState(); yield return null; var r = Quaternion.Euler(0, yaw, 0);
            crb.linearVelocity = crb.angularVelocity = Vector3.zero; crb.position = at; crb.rotation = r; cart.transform.SetPositionAndRotation(at, r);
            PutPlayer(Flat(at + r * new Vector3(0f, 0f, -3.2f))); body.TeleportTo(at + r * Vector3.right, r); yield return new WaitForFixedUpdate();
            Assert.IsTrue(cart.Strap(), cart.LastFailure); for (float t = 0; t < 1.5f && !cart.IsStrapped; t += Time.deltaTime) yield return null;
            Assert.IsTrue(cart.IsStrapped); yield return Steps(60);
        }
        IEnumerator TakeHandle()
        {
            PutPlayer(Flat(crb.position + crb.rotation * new Vector3(0, 0, -1.7f))); yield return new WaitForFixedUpdate(); var h = GrabSocket.ById("cart_handle");
            foreach (int i in new[] { 0, 1 }) for (float t = 0; t < 2f && hands.HeldSocketId(i) != "cart_handle"; t += Time.deltaTime) { LookAt(h.Position); Hold(i == 0 ? Act.GrabLeft : Act.GrabRight, hands.Candidate == h); yield return null; }
            Assert.IsTrue(Held, "dos manos en el asa"); Hold(Act.GrabLeft, true); Hold(Act.GrabRight, true);
        }
        /// Camina de espaldas hacia la cabina por el eje, sin soltar, hasta que el carrito pase 'z'.
        IEnumerator PullIn(float z, float timeout)
        {
            var h = GrabSocket.ById("cart_handle");
            for (float t = 0; t < timeout && Held && crb.position.z > z; t += Time.deltaTime)
            { LookAt(h.Position); Hold(Act.Effort, true); MoveWorld(new Vector3(0f, 0f, Me.z > L.vanRearZ + 1.2f ? L.vanRearZ + 0.9f : L.vanCabZ + 0.45f) - Me); yield return null; }
            LabInput.SimulatedMove = Vector2.zero;
        }

        [UnityTest]
        public IEnumerator HeRidesOnTheDeck([Values(30, 60, 120)] int fps)
        {
            Time.captureDeltaTime = 1f / fps; yield return LoadedAt(new Vector3(0f, 0f, -5.2f), 0f);
            // un brazo puede colgar al costado y rozar; el peso (torso, cabeza y piernas) va arriba
            Vector3 p = cart.transform.InverseTransformPoint(body.pelvis.position); var floor = new List<string>();
            foreach (var c in body.Colliders) if (c && c.enabled && !c.isTrigger && !c.name.Contains("arm")) { float y = c.bounds.min.y; if (y < 0.03f) floor.Add($"{c.name} {y:0.00}"); }
            Debug.Log($"[Strapped] {Scene} {fps} fps: pelvis en el carrito {p}; contra el piso: {(floor.Count == 0 ? "nada" : string.Join(", ", floor))}; mas bajo {body.Colliders.Where(c => c && c.enabled && !c.isTrigger).OrderBy(c => c.bounds.min.y).Select(c => $"{c.name} {c.bounds.min.y:0.00}").First()}");
            Assert.Greater(p.y, 0.45f, "la pelvis va arriba de la plataforma (0,35)"); Assert.Less(Mathf.Abs(p.x), 0.15f, "centrado"); Assert.IsEmpty(floor, "no arrastra por el piso");
        }

        [UnityTest]
        public IEnumerator PulledIntoTheVan_ItNeverJams([Values(30, 60, 120)] int fps)
        {
            Time.captureDeltaTime = 1f / fps; var bad = new List<string>(); int n = 0;
            foreach (float x in new[] { -0.8f, -0.5f, -0.25f, 0f, 0.25f, 0.5f, 0.8f }) foreach (float yaw in new[] { -35f, -15f, 0f, 15f, 35f })
            {
                yield return LoadedAt(new Vector3(x, 0f, -5.6f), yaw); yield return TakeHandle(); n++;
                yield return PullIn(L.vanRearZ - 1.1f, 10f);
                if (crb.position.z > L.vanRearZ - 1.1f) bad.Add($"x={x} yaw={yaw}: carrito {crb.position} giro {crb.rotation.eulerAngles.y:0}, asa={Held}, pelvis {body.pelvis.position}");
            }
            Debug.Log($"[Strapped] {Scene} {fps} fps: entra {n - bad.Count}/{n}\n" + string.Join("\n", bad)); Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [UnityTest]
        public IEnumerator LetGo_ItStops_AndUnstrapping_DoesNotLaunch([Values(30, 60, 120)] int fps)
        {
            Time.captureDeltaTime = 1f / fps;
            yield return LoadedAt(new Vector3(0f, 0f, -5.2f), 0f); yield return TakeHandle(); yield return PullIn(-7.9f, 10f); LabInput.ClearSimulated(); yield return null; // suelto en plena rampa
            Vector3 c0 = crb.position; yield return Steps(120); float first = Vector3.Distance(c0, crb.position); Vector3 c1 = crb.position; yield return Steps(180); float creep = Vector3.Distance(c1, crb.position);
            var speeds = new List<string>(); float cv = 0f, uv = 0f;
            foreach (bool inVan in new[] { false, true })
            {
                yield return LoadedAt(new Vector3(0f, 0f, -5.2f), 0f); if (inVan) { yield return TakeHandle(); yield return PullIn(-10.6f, 10f); LabInput.ClearSimulated(); yield return Steps(60); }
                cart.Unstrap("prueba"); float c = 0f, u = 0f; for (int k = 0; k < 90; k++) { yield return new WaitForFixedUpdate(); c = Mathf.Max(c, crb.linearVelocity.magnitude); u = Mathf.Max(u, body.Body.linearVelocity.magnitude); }
                speeds.Add($"{(inVan ? "camioneta" : "vereda")} carrito {c:0.0} tio {u:0.0} m/s"); cv = Mathf.Max(cv, c); uv = Mathf.Max(uv, u);
            }
            Debug.Log($"[Strapped] {Scene} {fps} fps: suelto en la rampa se corre {first:0.00} m y despues {creep:0.000} m en 3 s; desatado: {string.Join("; ", speeds)}");
            Assert.Less(first, 0.8f, "frena"); Assert.Less(creep, 0.05f, "no se va solo por la rampa"); Assert.Less(cv, 2f, "el carrito no sale despedido"); Assert.Less(uv, 3f, "el tio no sale despedido");
        }

        /// Sesion 24: al desatar, los pares tio-carrito que se superponen (las barandas) chocan recien al separarse. Antes se
        /// reactivaban de golpe y el carrito salia a 0,8-2,1 m/s segun la superposicion. Con -ueOldUnstrap falla.
        [UnityTest]
        public IEnumerator Unstrap_CartStaysPut_AndEverythingCollidesOnceApart([Values(30, 60, 120)] int fps)
        {
            Time.captureDeltaTime = 1f / fps;
            yield return LoadedAt(new Vector3(0f, 0f, -5.2f), 0f);
            cart.Unstrap("prueba"); float c = 0f;
            for (int k = 0; k < 90; k++) { yield return new WaitForFixedUpdate(); c = Mathf.Max(c, crb.linearVelocity.magnitude); }
            float deck = cart.transform.InverseTransformPoint(body.pelvis.position).y; int pending = cart.PendingSeparations;
            body.TeleportTo(crb.position + crb.rotation * new Vector3(1.6f, 0f, 0f), crb.rotation); yield return Steps(3); // afuera del carrito
            var still = cart.GetComponentsInChildren<Collider>().Where(a => a && !a.isTrigger)
                .SelectMany(a => body.Colliders.Where(b => b && !b.isTrigger && Physics.GetIgnoreCollision(a, b)).Select(b => $"{a.name}-{b.name}")).ToList();
            Debug.Log($"[Strapped] {Scene} {fps} fps: desatado sin moverlo, carrito {c:0.00} m/s, pelvis a {deck:0.00} m de la base, {pending} pares esperando; afuera siguen ignorados {still.Count}");
            Assert.Less(c, 0.5f, "el carrito no sale despedido al desatar");
            Assert.Greater(deck, 0.3f, "sigue apoyado en la plataforma (la base choca)");
            Assert.IsEmpty(still, "afuera del carrito todo vuelve a chocar: " + string.Join(", ", still));
        }
    }

    /// Lo mismo con el tio de cuerpo central.
    public class StrappedUncleTests_Lab : StrappedUncleTests { protected override string Scene => "PhysicsLab"; }
}
