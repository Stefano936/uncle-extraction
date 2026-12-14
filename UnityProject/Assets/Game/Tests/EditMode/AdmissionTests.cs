using NUnit.Framework;

namespace UncleExtraction.Tests
{
    /// Regla de admision del anfitrion (especificacion 07; UI_SPEC 7): errores diferenciados, sin incorporacion en curso.
    public class AdmissionTests
    {
        const string V = "0.1/1";
        [Test] public void InLobby_WithRoom_SameVersion_IsAdmitted() => Assert.AreEqual("", NetSession.Decide(2, 4, V, V, true));
        [Test] public void Full_IsRejected_WithFullReason() => Assert.AreEqual("error.full", NetSession.Decide(4, 4, V, V, true));
        [Test] public void OtherVersion_IsRejected_WithVersionReason() => Assert.AreEqual("error.version", NetSession.Decide(1, 4, "0.0/1", V, true));
        [Test] public void RoundStarted_IsRejected_WithAlreadyStartedReason() => Assert.AreEqual("error.already_started", NetSession.Decide(1, 4, V, V, false));
        [Test] public void PlayerNames_AreSanitized()
        {
            Assert.AreEqual("Ana", PlayerMotor.Sanitize("  Ana "));
            Assert.AreEqual("bAna/b", PlayerMotor.Sanitize("<b>Ana</b>"), "sin etiquetas de texto enriquecido");
            Assert.AreEqual(20, PlayerMotor.Sanitize(new string('x', 40)).Length, "largo limitado");
            Assert.AreEqual("", PlayerMotor.Sanitize("   "), "vacio = nombre por defecto");
        }
        /// Sesion 25: al cerrar el anfitrion, NGO llena el motivo con su diagnostico en ingles; el menu tiene que recibir una clave.
        [Test] public void DisconnectReason_FromTheTransport_BecomesHostLeft()
        {
            const string ngo = "[Disconnect Event][Client-1][TransportClientId-4294967296][ClosedByRemote] Connection was closed by remote endpoint.";
            Assert.AreEqual("error.host_left", NetSession.DisconnectKey(ngo));
            Assert.AreEqual("error.host_left", NetSession.DisconnectKey(""));
            Assert.AreEqual("error.host_left", NetSession.DisconnectKey(null));
            Assert.AreEqual("error.host_left", NetSession.DisconnectKey("error. algo con espacios"), "solo claves, no frases");
        }
        [Test] public void DisconnectReason_FromTheHost_IsKept()
        {
            foreach (var k in new[] { "error.full", "error.version", "error.already_started" })
            {
                Assert.AreEqual(k, NetSession.DisconnectKey(k));
                Assert.AreEqual(k, NetSession.DisconnectKey(k, false), "el rechazo llega antes de entrar: se mantiene");
            }
        }
        /// Sesion 25: unirse a una IP donde no hay partida terminaba en «El anfitrion salio». Si nunca entro, no se pudo conectar.
        [Test] public void DisconnectReason_BeforeEverConnecting_IsCouldNotConnect()
        {
            const string ngo = "[Disconnect Event][Client-0][TransportClientId-0][MaxConnectionAttempts] Connection closed due to maximum connection attempts reached.";
            Assert.AreEqual("error.connect_failed", NetSession.DisconnectKey(ngo, false), "red local");
            Assert.AreEqual("error.timeout", NetSession.DisconnectKey(ngo, false, true), "por internet: no hay direccion que revisar");
            Assert.AreEqual("error.host_left", NetSession.DisconnectKey(ngo, true), "ya estaba adentro: el anfitrion salio");
        }
        [Test] public void Reasons_AreLocalized()
        {
            foreach (var k in new[] { "error.full", "error.version", "error.already_started", "error.host_left", "error.timeout",
                                      "error.connect_failed", "error.connect_failed_detail", "error.host_port", "error.host_port_detail" })
                Assert.IsTrue(Loc.Has(k), $"falta la clave {k} en el catalogo");
        }
    }
}
