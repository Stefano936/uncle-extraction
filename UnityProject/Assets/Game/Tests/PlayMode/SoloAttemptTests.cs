using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Criterio de salida M1: intentos individuales completos con el cerebro del tio ENCENDIDO y sin teletransportes.
    /// LabAutopilot juega usando solo entradas de jugador (mirar, moverse, clics, E, Q, Espacio, agacharse).
    [Timeout(330000)] // por defecto Unity corta a los 180 s; un intento dificil puede durar mas
    public class SoloAttemptTests
    {
        const float TimeScale = 1f;   // tiempo real: con 4x el autopiloto controla mas grueso y el carrito pasaba en falso
        const float SimBudget = 300f; // segundos de juego (la ronda Normal individual dura 645 s; Dificil, 525 s)

        protected virtual string Scene => "PhysicsLab";
        NpcBrain npc; NpcBody body; RoundDirector round; ExtractionZone zone; TransportCart cart; LabAutopilot auto;

        [UnitySetUp]
        public IEnumerator Load()
        {
            GrabRegistry.Verbose = false;
            LabInput.ClearSimulated();
            SceneManager.LoadScene(Scene);
            yield return null; yield return new WaitForFixedUpdate();
            for (float t = 0; t < 5f && PlayerControls.Local == null; t += Time.unscaledDeltaTime) yield return null;
            Assert.IsNotNull(PlayerControls.Local, "el anfitrion local deberia generar al jugador");
            yield return new WaitForFixedUpdate();
            npc = Object.FindAnyObjectByType<NpcBrain>(); body = npc.GetComponent<NpcBody>();
            round = Object.FindAnyObjectByType<RoundDirector>(); zone = Object.FindAnyObjectByType<ExtractionZone>();
            cart = Object.FindAnyObjectByType<TransportCart>(); auto = Object.FindAnyObjectByType<LabAutopilot>();
            Assert.IsNotNull(auto, "PhysicsLab debe incluir LabAutopilot (reconstruir la escena)");
            Assert.IsTrue(npc.brainEnabled, "el intento completo exige el cerebro encendido");
            Assert.AreEqual(1, round.partySize);
            Time.timeScale = TimeScale;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (auto) auto.StopRun();
            LabInput.ClearSimulated();
            yield return null;
        }

        IEnumerator Attempt(AutopilotMode mode, Difficulty diff)
        {
            round.difficulty = diff;
            round.Restart(); // aplica la dificultad desde cero (presupuesto del tio, intervalo de ataques)
            yield return new WaitForFixedUpdate();
            float start = Time.time;
            auto.StartRun(mode);
            float wriggleEligible = 0f; // tiempo atado al carrito con fuerzas para intentar soltarse (regla del cerebro)
            while (round.State == RoundState.Running && Time.time - start < SimBudget)
            {
                if (cart.IsStrapped && npc.Budget > npc.BudgetMax * NpcBrain.WriggleMinBudget01) wriggleEligible += Time.deltaTime;
                yield return null;
            }
            if (auto.Running) { auto.StopRun(); Debug.Log("[Autopilot] TIMELINE (sin terminar)\n" + string.Join("\n", auto.Timeline)); }
            Debug.Log($"[Solo] {Scene} {mode}/{diff}: {round.State} en {round.Elapsed:0.0}s, ataques={npc.AttacksStarted}, correas={cart.StrapCount}");
            Assert.AreEqual(RoundState.Success, round.State, $"{mode}/{diff}: el intento no termino (tio en {body.pelvis.position})");
            Assert.IsTrue(zone.Secured);
            Assert.AreEqual(NpcState.Secured, npc.State);
            // Resistencia activa, separada por modo: arrastrandolo, el tio TIENE que atacar; en el carrito, TIENE que intentar
            // soltarse (GDD 05). Aceptar una u otra en general ocultaria que alguna dejo de funcionar.
            if (mode == AutopilotMode.Drag) Assert.Greater(npc.AttacksStarted, 0, "arrastrandolo, el tio deberia haber atacado");
            else
            {   // Agotado (presupuesto < 40 %) el tio no intenta soltarse: es la regla de fatiga, no un fallo. Si estuvo atado
                // con fuerzas mas que el intervalo maximo entre intentos, TIENE que haberlo intentado. La conducta en si la
                // exige siempre Cart_StrappedUncle_SignalsAndTriesToWriggleFree.
                Debug.Log($"[Solo] {Scene} carrito: atado con fuerzas {wriggleEligible:0.0}s, intentos de soltarse={npc.WrigglesStarted}");
                if (wriggleEligible > NpcBrain.WriggleMaxInterval + 0.5f)
                    Assert.Greater(npc.WrigglesStarted, 0, $"atado {wriggleEligible:0.0}s con fuerzas, el tio deberia haber intentado soltarse");
            }
            Assert.AreEqual(0, GrabRegistry.Count, "asegurar suelta todos los agarres");
        }

        /// Sesion 22: con la manija de la puerta en la mano en lugar del tio, el bot se quedaba "arrastrando" hasta el final.
        [UnityTest]
        public IEnumerator Bot_HoldingSomethingElse_LetsGo_AndTakesTheUncleAgain()
        {
            npc.brainEnabled = false;
            var hands = PlayerControls.Local.GetComponent<PlayerHands>();
            bool HasUncle() => hands.HeldSocket(0) is GrabSocket a && a && body.Owns(a.body) || hands.HeldSocket(1) is GrabSocket b && b && body.Owns(b.body);
            var go = new GameObject("OtraCosa"); go.SetActive(false);
            var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true;
            var other = go.AddComponent<GrabSocket>(); other.socketId = "otra_cosa"; other.body = rb;
            try
            {
                auto.StartRun(AutopilotMode.Drag);
                for (float t = 0; t < 20f && auto.Status != "arrastrando"; t += Time.deltaTime) yield return null;
                Assert.AreEqual("arrastrando", auto.Status, "el bot deberia haber agarrado al tio");
                yield return new WaitForFixedUpdate();
                foreach (int h in new[] { 0, 1 }) { var l = GrabRegistry.Find(hands, h); if (l != null) GrabRegistry.Release(l.id, ReleaseReason.Released); }
                go.transform.position = hands.HandOrigin(1); go.SetActive(true);
                Assert.AreEqual(GrabResult.Ok, hands.ForceGrab(1, other));
                yield return new WaitForFixedUpdate(); yield return null;
                float since = Time.time, ok = 0f; // medio segundo seguido arrastrando al tio, sin lo otro en la mano
                while (Time.time - since < 15f && ok < 0.5f)
                {
                    ok = hands.HeldSocketId(0) != "otra_cosa" && hands.HeldSocketId(1) != "otra_cosa" && HasUncle() && auto.Status == "arrastrando" ? ok + Time.deltaTime : 0f;
                    yield return null;
                }
                Assert.GreaterOrEqual(ok, 0.5f, $"tiene que soltar lo ajeno y volver a arrastrar al tio (manos {hands.HeldSocketId(0)}/{hands.HeldSocketId(1)}, '{auto.Status}')");
                Debug.Log($"[Solo] {Scene}: solto lo ajeno y volvio al tio en {Time.time - since:0.0}s");
            }
            finally { Object.Destroy(go); }
        }

        /// Sesion 22: con el tio en la puerta y el carrito esperando adentro, el bot de carrito lo llevaba a mano a la camioneta.
        [UnityTest]
        public IEnumerator Bot_CartPlan_UncleAtTheDoor_StillUsesTheStrap([Values(1.0f, -1.2f)] float fromDoor)
        {
            var L = LevelLayout.Current; var crb = cart.GetComponent<Rigidbody>();
            crb.position = L.cartOpenSpot; cart.transform.position = L.cartOpenSpot;
            body.TeleportTo(new Vector3(L.doorX, 0f, L.doorZ + fromDoor), Quaternion.Euler(0f, 180f, 0f));
            yield return new WaitForFixedUpdate();
            float start = Time.time; auto.StartRun(AutopilotMode.Cart);
            while (Time.time - start < 90f && cart.StrapCount == 0 && round.State == RoundState.Running) yield return null;
            Debug.Log($"[Solo] {Scene} tio a {fromDoor:0.0} m de la puerta: correas={cart.StrapCount} ronda={round.State} en {Time.time - start:0.0}s");
            Assert.Greater(cart.StrapCount, 0, $"con plan de carrito tiene que atarlo (ronda {round.State}, tio en {body.pelvis.position}, '{auto.Status}')");
        }

        [UnityTest] public IEnumerator SoloAttempt_Drag_Normal_Succeeds() => Attempt(AutopilotMode.Drag, Difficulty.Normal);
        [UnityTest] public IEnumerator SoloAttempt_Drag_Hard_Succeeds() => Attempt(AutopilotMode.Drag, Difficulty.Hard);

        [UnityTest]
        public IEnumerator SoloAttempt_Cart_Normal_Succeeds()
        {
            yield return Attempt(AutopilotMode.Cart, Difficulty.Normal);
            Assert.Greater(cart.StrapCount, 0, "el modo carrito debe asegurar al tio con la correa (E)");
        }
    }

    /// Los mismos intentos completos en el escenario principal (no se valida Bar_LastRound con resultados de PhysicsLab).
    [Timeout(330000)] // los atributos de la clase base no se heredan en NUnit
    public class SoloAttemptTests_Bar : SoloAttemptTests
    {
        protected override string Scene => "Bar_LastRound";
    }

    /// Intentos completos con el tio articulado en el laboratorio.
    [Timeout(330000)]
    public class SoloAttemptTests_Articulated : SoloAttemptTests
    {
        protected override string Scene => "PhysicsLab_Articulated";
    }
}
