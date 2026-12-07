using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 22: el tio caido quedo mas de dos minutos trabado junto a la puerta del bar con dos jugadores tirando. Se estaba
    /// levantando (sin colisiones) pegado al muro, un brazo quedo del otro lado y, al agarrarlo, la fisica volvio asi. Las
    /// situaciones se arman con fisica: lo empujan contra el muro y se comprueba que arranca sin nada atravesado.
    /// Con -ueOldGetUpSpace la primera prueba falla.
    public class DoorJamTests
    {
        NpcBody body; UncleGetUp getUp; float delay0; Vector3 pelvisLocal;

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
            body = npc.GetComponent<NpcBody>(); getUp = npc.GetComponent<UncleGetUp>();
            body.standUpDelay = 0.2f; pelvisLocal = body.transform.InverseTransformPoint(body.pelvis.position);
            foreach (var pm in PlayerMotor.All.ToArray()) pm.Body.position = pm.transform.position = new Vector3(-6f, 0f, 1f);
        }

        [TearDown] public void Clear() { Time.captureDeltaTime = 0f; }

        static IEnumerator Steps(int n) { for (int k = 0; k < n; k++) yield return new WaitForFixedUpdate(); }

        /// Piezas metidas mas de 5 cm en el escenario fijo o en la hoja de la puerta.
        string Inside()
        {
            var r = new List<string>();
            foreach (var own in body.Colliders)
                foreach (var c in Physics.OverlapBox(own.bounds.center, own.bounds.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    if ((!c.attachedRigidbody || c.attachedRigidbody.GetComponent<ExitDoor>())
                        && Physics.ComputePenetration(own, own.transform.position, own.transform.rotation, c, c.transform.position, c.transform.rotation, out _, out float d) && d > 0.05f)
                        r.Add($"{own.name}~{c.name} {d * 100f:0} cm");
            return string.Join(", ", r);
        }

        void Lay(Vector3 pelvis, int yaw, bool faceUp)
        {
            Quaternion lying = Quaternion.Euler(0, yaw, 0) * Quaternion.LookRotation(faceUp ? Vector3.up : Vector3.down, Vector3.forward);
            body.ResetState(); body.SetFallen("prueba"); body.TeleportTo(pelvis - lying * pelvisLocal, lying);
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator GetUpAgainstTheDoorWall_NeverLeavesALimbInTheWall([Values(30, 60, 120)] int fps)
        {
            Time.captureDeltaTime = 1f / fps;
            var belt = GrabSocket.ById("belt"); var shoulder = GrabSocket.ById("shoulder_l");
            int n = 0; var bad = new List<string>();
            foreach (float cut in new[] { 0.3f, 0.45f, 0.6f, 0.8f, 2f }) // momento en que lo agarran; 2 = nadie lo agarra
            foreach (int yaw in new[] { 60, 90, 120, 240, 270, 300 })
            foreach (bool faceUp in new[] { true, false })
            {
                string id = $"corte={cut} yaw={yaw} boca_arriba={faceUp}";
                Lay(new Vector3(0.93f, 0.35f, -3.9f), yaw, faceUp);
                for (int k = 0; k < 170; k++)
                {   // lo empujan contra el muro, al costado del marco
                    if (k > 20 && k < 140) foreach (var b in body.AllBodies) b.AddForce(new Vector3((0.93f - body.pelvis.position.x) * 4f, 0f, 9f), ForceMode.Acceleration);
                    yield return new WaitForFixedUpdate();
                }
                Assert.IsEmpty(Inside(), $"{id}: la situacion tiene que arrancar limpia");
                bool began = false;
                for (int k = 0; k < 180 && !began; k++) { began = body.TryStandUp(); yield return new WaitForFixedUpdate(); }
                if (!began) { bad.Add($"{id}: no se levanta"); continue; }
                n++; GrabLink link = null;
                for (int k = 0; k < 120 && body.GettingUp; k++)
                {
                    if (getUp.Progress01 >= cut && link == null) GrabRegistry.TryCreate(new Holder { at = belt.Position }, 0, belt, out link);
                    yield return new WaitForFixedUpdate();
                }
                if (cut < 1f) Assert.IsNotNull(link, $"{id}: lo agarran mientras se levanta");
                if (link != null) { GrabRegistry.Release(link.id, ReleaseReason.Reset); yield return Steps(60); }
                string inside = Inside(); Vector3 from = body.pelvis.position;
                if (inside != "") bad.Add($"{id}: {inside}");
                // dos jugadores tirando hacia la camioneta
                body.SetFallen("prueba"); Vector3 goal = new Vector3(0f, 1f, -5.5f);
                for (int k = 0; k < 180; k++)
                {
                    foreach (var s in new[] { shoulder, belt }) s.body.AddForceAtPosition(Vector3.ClampMagnitude(goal - s.Position, 1f) * LabBalance.PlayerForceCap, s.Position);
                    yield return new WaitForFixedUpdate();
                }
                float moved = Vector3.Distance(from, body.pelvis.position);
                if (moved < 0.8f) bad.Add($"{id}: tirando 3 s se movio {moved:0.00} m desde {from}");
            }
            Debug.Log($"[Jam] {fps} fps: {n} veces; vuelve a la pose limpia={getUp.Restored}; problemas={bad.Count}\n" + string.Join("\n", bad));
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// Pedir lugar para el cuerpo entero no puede dejarlo en el piso para siempre donde antes se levantaba.
        /// Adentro de la camioneta no esta en la lista: ahi no se levanta tampoco con -ueOldGetUpSpace (medido, 0 de 4).
        [UnityTest, Timeout(200000)]
        public IEnumerator StillGetsUp_InTightPlaces()
        {
            Time.captureDeltaTime = Time.fixedDeltaTime; var L = LevelLayout.Current; var bad = new List<string>(); int n = 0;
            var places = new (string name, Vector3 at)[]
            {
                ("frente a la barra", new Vector3(4.5f, 0.35f, 7.6f)), ("entre la banqueta y la barra", new Vector3(3.4f, 0.35f, 7.7f)),
                ("rincon del fondo", new Vector3(8.3f, 0.35f, 9.2f)), ("junto a una mesa", new Vector3(-4.4f, 0.35f, 4.4f)),
                ("umbral de la puerta", new Vector3(L.doorX, 0.35f, L.doorZ)), ("adentro, contra el muro de la puerta", new Vector3(1.6f, 0.35f, L.doorZ + 0.5f)),
                ("tarima de karaoke", new Vector3(-7.4f, 0.6f, 8.4f)), ("rampa de la camioneta", new Vector3(L.vanAxisX, 0.6f, L.vanRearZ + 0.8f)),
            };
            foreach (var pl in places)
            foreach (int yaw in new[] { 0, 90, 180, 270 })
            {
                Lay(pl.at, yaw, true); yield return Steps(90);
                string start = Inside(); if (start != "") continue; // no entra acostado asi: no es una situacion real
                n++; bool began = false; int k = 0;
                for (; k < 240 && !began; k++) { began = body.TryStandUp(); yield return new WaitForFixedUpdate(); }
                for (int j = 0; j < 120 && body.GettingUp; j++) yield return new WaitForFixedUpdate();
                string end = Inside();
                Debug.Log($"[Jam] {pl.name} yaw={yaw}: {(began ? "se levanta" : "NO SE LEVANTA")} en {body.pelvis.position} [{end}]");
                if (!began) bad.Add($"{pl.name} yaw={yaw}: no se levanta"); else if (end != "") bad.Add($"{pl.name} yaw={yaw}: {end}");
            }
            Debug.Log($"[Jam] lugares estrechos: {n - bad.Count}/{n}");
            Assert.Greater(n, 18, "situaciones validas"); Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
