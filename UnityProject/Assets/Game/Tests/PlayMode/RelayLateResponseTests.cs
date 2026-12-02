using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// UE-19: una respuesta de Relay que llega tarde (el jugador ya cancelo o empezo otro intento) no toca el transporte ni
    /// inicia una sala. Sin red: un proveedor falso responde cuando la prueba quiere. La respuesta "buena" deja el transporte
    /// en conexion directa por loopback, asi la sala se inicia de verdad sin servicios.
    public class RelayLateResponseTests
    {
        const string Scene = "PhysicsLab";
        const ushort Port = 7811; // fuera del rango del modo solo (7790-7799) y de UiAudit (7807)

        class Fake
        {
            public string code; public int applied;
            public readonly TaskCompletionSource<RelayConnector.Result> tcs = new TaskCompletionSource<RelayConnector.Result>();
            public void Answer(bool startsLocally) => tcs.SetResult(new RelayConnector.Result
            {
                ok = true, code = code, region = "prueba",
                apply = u => { applied++; if (startsLocally) u.SetConnectionData("127.0.0.1", Port, "127.0.0.1"); }
            });
        }
        readonly List<Fake> asked = new List<Fake>();

        [SetUp]
        public void Install()
        {
            asked.Clear();
            RelayConnector.HostOverride = guests => { var f = new Fake { code = "FAKE" + (char)('A' + asked.Count) + "1" }; asked.Add(f); return f.tcs.Task; };
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            RelayConnector.HostOverride = null;
            foreach (var f in asked) f.tcs.TrySetResult(new RelayConnector.Result { error = "error.service" });
            NetSession.Mode = NetMode.Solo; NetSession.Online = false; NetSession.JoinCode = "";
            var nm = NetworkManager.Singleton;
            if (nm != null && (nm.IsListening || nm.ShutdownInProgress)) { nm.Shutdown(); while (nm.ShutdownInProgress) yield return null; }
            yield return null;
        }

        static IEnumerator LoadOnlineHost()
        {
            NetSession.Mode = NetMode.Host; NetSession.Online = true;
            SceneManager.LoadScene(Scene);
            for (int i = 0; i < 5; i++) yield return null;
        }
        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
        static bool Listening => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;

        /// Cancelar (volver al menu) y crear sala de nuevo antes de que llegue la primera respuesta. Llegue antes o despues de
        /// la segunda, la primera no se aplica: la sala que se inicia es la del segundo intento, con su codigo.
        [UnityTest]
        public IEnumerator CancelAndHostAgain_TheLateFirstAnswerIsIgnored([Values(false, true)] bool firstArrivesAfterSecond)
        {
            yield return LoadOnlineHost();
            Assert.AreEqual(1, asked.Count, "primer intento pedido al proveedor");
            NetSession.LeaveToMenu();
            for (float t = 0; t < 5f && SceneManager.GetActiveScene().name != "Frontend"; t += Time.unscaledDeltaTime) yield return null;
            yield return LoadOnlineHost();
            Assert.AreEqual(2, asked.Count, "segundo intento pedido");
            Fake first = asked[0], second = asked[1];

            if (!firstArrivesAfterSecond) { first.Answer(false); yield return Frames(5); Assert.IsFalse(Listening, "la respuesta vieja no inicia nada"); }
            second.Answer(true);
            for (float t = 0; t < 5f && !(Listening && NetworkManager.Singleton.IsHost); t += Time.unscaledDeltaTime) yield return null;
            if (firstArrivesAfterSecond) { first.Answer(false); yield return Frames(5); }

            Debug.Log($"[RelayLate] primero aplicado {first.applied} veces, segundo {second.applied}; codigo {NetSession.JoinCode}; anfitrion {Listening}");
            Assert.AreEqual(0, first.applied, "la respuesta del intento cancelado no toca el transporte");
            Assert.AreEqual(1, second.applied, "el intento vigente se aplica una vez");
            Assert.IsTrue(Listening && NetworkManager.Singleton.IsHost, "la sala del segundo intento queda iniciada");
            Assert.AreEqual(second.code, NetSession.JoinCode, "se muestra el codigo del intento vigente");
        }

        /// Cancelar y que la respuesta llegue con el jugador en el menu: no se inicia ninguna sala y el transporte no queda en
        /// modo Relay (antes lo cambiaba y el siguiente intento heredaba ese estado).
        [UnityTest]
        public IEnumerator CancelThenAnswerInTheMenu_StartsNothing()
        {
            yield return LoadOnlineHost();
            var utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
            var before = utp.Protocol;
            NetSession.LeaveToMenu();
            for (float t = 0; t < 5f && SceneManager.GetActiveScene().name != "Frontend"; t += Time.unscaledDeltaTime) yield return null;
            asked[0].Answer(false);
            yield return Frames(10);
            Assert.AreEqual("Frontend", SceneManager.GetActiveScene().name, "sigue en el menu");
            Assert.IsFalse(Listening, "no se inicio una sala");
            Assert.AreEqual(0, asked[0].applied, "la respuesta no toco el transporte");
            Assert.AreEqual(before, utp.Protocol, "el transporte quedo como estaba");
        }

        /// Dos intentos en la MISMA escena (la corrutina del primero sigue viva): el viejo se descarta por numero de intento,
        /// aunque sea del mismo modo. Antes solo se miraba el modo, y el primero habria iniciado la sala con sus datos.
        [UnityTest]
        public IEnumerator SecondAttemptInTheSameScene_DiscardsTheFirst()
        {
            yield return LoadOnlineHost();
            var session = NetSession.Instance; Assert.IsNotNull(session);
            int discarded0 = NetSession.RelayDiscarded;
            session.StartCoroutine(session.Begin(NetMode.Host));
            yield return Frames(3);
            Assert.AreEqual(2, asked.Count);
            asked[0].Answer(false);
            yield return Frames(5);
            Assert.AreEqual(discarded0 + 1, NetSession.RelayDiscarded, "la respuesta del primer intento se descarta");
            Assert.IsFalse(Listening);
            asked[1].Answer(true);
            for (float t = 0; t < 5f && !Listening; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual(0, asked[0].applied); Assert.AreEqual(1, asked[1].applied);
            Assert.IsTrue(Listening && NetworkManager.Singleton.IsHost);
            Assert.AreEqual(asked[1].code, NetSession.JoinCode);
        }
    }
}
