using System;
using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UncleExtraction
{
    public enum NetMode { Solo, Host, Client }

    /// Arranque de red de la escena (especificacion 02: IConnectionBootstrap; 07: listen server).
    /// - Solo: anfitrion en loopback (127.0.0.1), misma autoridad que en cooperativo, sin servicios externos.
    /// - Host: anfitrion escuchando en LAN/localhost (conexion directa: solo pruebas; internet llega con Relay en M4).
    /// - Client: conexion directa a una IP.
    /// Linea de comandos: -ueHost [-uePort 7777] | -ueClient 127.0.0.1 [-uePort 7777]. Sin argumentos: Solo.
    public class NetSession : MonoBehaviour
    {
        public const ushort ProtocolVersion = GameVersion.Protocol; // unica fuente: GameVersion
        public const int MaxPlayers = 4;

        public GameObject playerPrefab;
        public bool autoStart = true;

        public static NetMode Mode = NetMode.Solo;
        public static string Address = "127.0.0.1";
        public static ushort Port = 7777;
        /// Direccion de escucha del anfitrion: 0.0.0.0 para LAN; 127.0.0.1 para pruebas en la misma PC (sin aviso del firewall).
        public static string ListenAddress = "0.0.0.0";
        /// Internet por Relay (M4): mismo anfitrion autoritativo; cambia solo el transporte. false = conexion directa por IP.
        public static bool Online;
        /// Codigo de sala Relay: lo obtiene el anfitrion y lo escribe el invitado.
        public static string JoinCode = "";
        public static string RelayRegion = "";
        public static string StatusMessage = "";
        public static float StatusUntil;
        public static NetSession Instance { get; private set; }

        static bool argsParsed;
        /// Red degradada para pruebas (-ueNetSim latencia_ms jitter_ms perdida_%). Solo tiene efecto en editor y builds de desarrollo.
        public static int SimDelayMs, SimJitterMs, SimLossPct;
        const ushort SoloPortBase = 7790;
        public const int DisconnectTimeoutMs = 10000;
        /// Sesion 25: intentos de conexion del invitado, uno por segundo. Con el valor de UTP (60) unirse a una IP donde no hay
        /// partida dejaba «Conectando...» un minuto. En red local la conexion tarda milisegundos y por Relay menos de un segundo.
        public const int ConnectAttempts = 15;

        void Awake() { Instance = this; ParseArgsOnce(); }

        /// Sesion 24: el editor entra a Play sin recargar el dominio; sin esto el modo, el codigo y el aviso de la sesion anterior
        /// (por ejemplo anfitrion por Relay) seguian vigentes al volver a darle Play a una escena. En builds no cambia nada.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSessionStatics()
        {
            Mode = NetMode.Solo; Address = "127.0.0.1"; ListenAddress = "0.0.0.0"; Online = false; JoinCode = ""; RelayRegion = "";
            StatusMessage = ""; StatusUntil = 0f; argsParsed = false; NetAuth.Frozen = false; ReturningToMenu = false; ConnectedOnce = false;
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        IEnumerator Start() { if (autoStart) yield return Begin(Mode); }

        float nextDiag;
        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || Time.unscaledTime < nextDiag) return;
            nextDiag = Time.unscaledTime + 5f;
            var utp = nm.GetComponent<UnityTransport>();
            if (!nm.IsServer && nm.IsConnectedClient)
                Debug.Log($"[NetDiag] cliente {nm.LocalClientId}: rtt={utp.GetCurrentRtt(NetworkManager.ServerClientId)}ms {WorldState()}");
            else if (nm.IsServer && Mode != NetMode.Solo)
            {
                string rtts = "";
                foreach (var id in nm.ConnectedClientsIds) if (id != NetworkManager.ServerClientId) rtts += $" c{id}={utp.GetCurrentRtt(id)}ms";
                Debug.Log($"[NetDiag] anfitrion: jugadores={nm.ConnectedClientsIds.Count}{rtts} agarres={GrabRegistry.Count} {WorldState()}");
            }
        }

        static void ParseArgsOnce()
        {
            if (argsParsed) return; argsParsed = true;
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == "-ueHost") Mode = NetMode.Host;
                else if (a[i] == "-ueClient") { Mode = NetMode.Client; if (i + 1 < a.Length && !a[i + 1].StartsWith("-")) Address = a[i + 1]; }
                else if (a[i] == "-ueRelay") Online = true;
                else if (a[i] == "-ueDifficulty" && i + 1 < a.Length && Enum.TryParse<Difficulty>(a[i + 1], true, out var dif)) RoundDirector.RequestedDifficulty = dif;
                else if (a[i] == "-ueJoinCode" && i + 1 < a.Length) { Online = true; Mode = NetMode.Client; JoinCode = a[i + 1]; }
                else if (a[i] == "-uePort" && i + 1 < a.Length && ushort.TryParse(a[i + 1], out var p)) Port = p;
                else if (a[i] == "-ueListen" && i + 1 < a.Length) ListenAddress = a[i + 1];
#if !UE_PLAYER_BUILD
                else if (a[i] == "-ueLogCode") LogFullCode = true;
                else if (a[i] == "-ueProfile" && i + 1 < a.Length) RelayConnector.Profile = a[i + 1];
                else if (a[i] == "-ueNetSim" && i + 3 < a.Length)
                { int.TryParse(a[i + 1], out SimDelayMs); int.TryParse(a[i + 2], out SimJitterMs); int.TryParse(a[i + 3], out SimLossPct); }
#endif
            }
        }

        public static void Say(string msg, float seconds = 5f) { StatusMessage = msg; StatusUntil = Time.unscaledTime + seconds; Debug.Log("[Net] " + HideCode(msg, JoinCode)); }

        /// UE-55: el registro se adjunta al reportar un problema, y con el codigo cualquiera entra a una sala abierta. En el
        /// registro quedan solo sus dos primeras letras (alcanzan para emparejar los registros de una misma sala); en pantalla
        /// se ve entero. net_smoke lo necesita completo para unir al invitado: -ueLogCode.
        public static bool LogFullCode;
        public static string HideCode(string text, string code) =>
            LogFullCode || string.IsNullOrEmpty(text) || string.IsNullOrEmpty(code) || code.Length < 3 ? text : text.Replace(code, code.Substring(0, 2) + "****");

        NetworkManager EnsureManager()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null)
            {
                var go = new GameObject("NetworkManager");
                var utp = go.AddComponent<UnityTransport>();
                // Caida brusca del anfitrion: con el valor por defecto (30 s) el invitado quedaba congelado 30 s antes de ver
                // el motivo (medido: 30,1 s). 10 s sigue tolerando cortes breves con Relay o Wi-Fi.
                utp.DisconnectTimeoutMS = DisconnectTimeoutMs;
                utp.MaxConnectAttempts = ConnectAttempts;
                nm = go.AddComponent<NetworkManager>();
                nm.NetworkConfig = new NetworkConfig
                {
                    NetworkTransport = utp,
                    PlayerPrefab = playerPrefab,
                    EnableSceneManagement = true,    // sin esto NGO borra en el cliente los objetos de escena (tio, carrito, sistemas)
                    ConnectionApproval = true,
                    ProtocolVersion = 1, // handshake de NGO FIJO: si difiere, NGO corta antes de la admision y sin motivo. La compatibilidad real la decide la admision (VersionTag) con un mensaje claro (sesion 17)
                    TickRate = 30,
                };
                nm.AddNetworkPrefab(playerPrefab);
                nm.ConnectionApprovalCallback = Approve;
                nm.OnClientDisconnectCallback += OnClientDisconnect;
                nm.OnClientStopped += OnClientStopped;
                nm.OnClientConnectedCallback += id =>
                {
                    if (nm.IsServer) { if (id != NetworkManager.ServerClientId) Say($"Se unio el jugador {id + 1}"); }
                    else if (id == nm.LocalClientId) ConnectedOnce = true;
                };
            }
            return nm;
        }

        /// Version que el cliente envia al conectarse; si no coincide con la del anfitrion se rechaza con un motivo claro.
        public static string VersionTag => GameVersion.Tag;

        static void Approve(NetworkManager.ConnectionApprovalRequest req, NetworkManager.ConnectionApprovalResponse res)
        {
            var nm = NetworkManager.Singleton;
            res.CreatePlayerObject = true;
            if (req.ClientNetworkId == NetworkManager.ServerClientId) { res.Approved = true; return; } // el propio anfitrion
            string theirs = req.Payload != null && req.Payload.Length > 0 ? System.Text.Encoding.UTF8.GetString(req.Payload) : "";
            var r = RoundDirector.Instance;
            string reason = Decide(nm.ConnectedClientsIds.Count, MaxPlayers, theirs, VersionTag, !r || r.InLobby);
            res.Approved = reason == "";
            res.Reason = reason;
            if (reason != "") Debug.Log($"[Net] rechazo de conexion {req.ClientNetworkId}: {reason} (version {theirs})");
        }

        /// Regla de admision (pura, probada en EditMode): sala llena, version distinta o ronda ya iniciada.
        /// Devuelve la clave del motivo ("" = se admite).
        public static string Decide(int connected, int max, string theirVersion, string ourVersion, bool inLobby)
        {
            if (connected >= max) return "error.full";
            if (theirVersion != ourVersion) return "error.version";
            if (!inLobby) return "error.already_started"; // sin incorporacion con la ronda en curso (alcance original)
            return "";
        }

        static void OnClientDisconnect(ulong id)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null) return;
            if (nm.IsServer) { if (id != NetworkManager.ServerClientId) Say($"Se fue el jugador {id + 1}: sus agarres se liberaron"); return; }
            if (id == nm.LocalClientId)
            {
                NetAuth.Frozen = true;
                string raw = nm.DisconnectReason;
                if (!string.IsNullOrEmpty(raw)) Debug.Log("[Net] motivo del transporte: " + raw);
                Say(DisconnectKey(raw, ConnectedOnce, Online), 10f); // clave localizada: el menu la traduce
            }
        }

        /// El invitado llego a entrar a la partida de este intento (el anfitrion lo admitio). Si se corta antes, no «salio el
        /// anfitrion»: no se pudo conectar.
        public static bool ConnectedOnce { get; private set; }

        /// Clave del motivo para el menu (sesion 25): la que mando el anfitrion al rechazar («error.full», «error.version»...)
        /// o, si no hay ninguna, «error.host_left». Cuando el anfitrion cierra, NGO llena DisconnectReason con su propio
        /// diagnostico en ingles («[Disconnect Event][Client-1][TransportClientId-...][ClosedByRemote] Connection was closed by
        /// remote endpoint.»). Como no es una clave, iba tal cual a la linea de estado del menu, en rojo y sin traducir, en
        /// lugar del dialogo «El anfitrion salio». El diagnostico queda en el registro.
        /// Si el invitado nunca llego a entrar (nadie respondio en esa direccion, o Relay no completo la conexion), decia igual
        /// «El anfitrion salio» despues de un minuto: ahora «error.connect_failed» en red local y «error.timeout» por internet.
        public static string DisconnectKey(string reason, bool connected = true, bool online = false) =>
            !string.IsNullOrEmpty(reason) && reason.StartsWith("error.") && reason.IndexOf(' ') < 0 ? reason
            : connected ? "error.host_left" : online ? "error.timeout" : "error.connect_failed";

        static void OnClientStopped(bool wasHost)
        {
            if (wasHost || !Application.isPlaying || Instance == null || Mode != NetMode.Client) return;
            NetAuth.Frozen = true;
            // Sin migracion de anfitrion (especificacion 07): la partida termina y se vuelve a un estado seguro.
            BeginReturnToMenu();
        }

        /// El invitado perdio al anfitrion: modo individual, aviso en pantalla y menu en 2 s (o antes, con el boton del aviso).
        public static void BeginReturnToMenu()
        {
            if (Instance == null) return;
            Mode = NetMode.Solo; ReturningToMenu = true;
            Instance.StartCoroutine(Instance.BackToMenu());
        }

        /// Sesion 25: el invitado perdio al anfitrion y vuelve al menu en 2 s. NGO ya saco al jugador propio y la ronda dejo de
        /// informar el final: sin esto, esos 2 s se veia la camara general de la escena (la camioneta desde afuera) sin ningun
        /// texto. GameFlowUI muestra mientras tanto «El anfitrion salio · Volviendo al menu...» con un boton para no esperar.
        public static bool ReturningToMenu { get; private set; }
        /// Motivo de la vuelta, con la misma clave que despues muestra el menu: el que dio el anfitrion al rechazarlo
        /// (OnClientDisconnect lo deja en la linea de estado antes de que NGO cierre el cliente), «error.host_left» o, si nunca
        /// llego a entrar, que no se pudo conectar.
        public static string ReturnReason
        {
            get
            {
                string m = Time.unscaledTime < StatusUntil ? StatusMessage ?? "" : "";
                return m.Split('|')[0].StartsWith("error.") ? m : DisconnectKey("", ConnectedOnce, Online);
            }
        }

        IEnumerator BackToMenu()
        {
            yield return new WaitForSecondsRealtime(2f);
            LeaveToMenu();
        }

        public const string MenuScenePath = "Assets/Game/Scenes/Frontend.unity";
        /// Cierra la sesion y vuelve al menu (sin menu en la build, por ejemplo en pruebas, vuelve a jugar solo).
        public static void LeaveToMenu()
        {
            var nm = NetworkManager.Singleton;
            if (nm != null && (nm.IsListening || nm.IsClient)) nm.Shutdown();
            Time.timeScale = 1f;
            int menu = SceneUtility.GetBuildIndexByScenePath(MenuScenePath);
            Mode = NetMode.Solo; Online = false; JoinCode = ""; RelayRegion = ""; Attempt++; ReturningToMenu = false;
            if (menu >= 0) SceneManager.LoadScene(menu);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// Resumen del estado replicado para comparar anfitrion y cliente en los registros.
        public static string WorldState()
        {
            var r = RoundDirector.Instance; var n = NpcBrain.Instance; var v = VanDoors.Instance; var z = ExtractionZone.Instance;
            return $"ronda={(r ? r.State.ToString() : "-")} t={(r ? r.Elapsed : 0f):0.0} reinicios={(r ? r.Restarts : 0)} dificultad={(r ? r.CurrentDifficulty.ToString() : "-")} tio={(n ? n.State.ToString() : "-")} " +
                   $"puertas={(v ? v.CurrentPhase.ToString() : "-")}/{(v ? v.Closed01 : 0f):0.00} pose={(z ? z.Progress01 : 0f):0.00} asegurado={(z && z.Secured)} " +
                   $"carrito={(TransportCart.Instance ? (TransportCart.Instance.IsLoading ? "Cargando" : TransportCart.Instance.IsStrapped ? "Asegurado" : "Vacio") : "-")} escena={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}";
        }

        /// Fuerza un diagnostico ya (por ejemplo al terminar una ronda).
        public static void LogWorldNow(string tag) => Debug.Log($"[NetDiag] {tag}: {WorldState()}");
        public static void LogWorldNow(string tag, string extra) => Debug.Log($"[NetDiag] {tag}: {WorldState()} {extra}");

        static void ApplyNetSim(NetworkManager nm)
        {
            var sim = nm.GetComponent<Unity.Multiplayer.Tools.NetworkSimulator.Runtime.NetworkSimulator>();
            if (!sim) sim = nm.gameObject.AddComponent<Unity.Multiplayer.Tools.NetworkSimulator.Runtime.NetworkSimulator>();
            var preset = Unity.Multiplayer.Tools.NetworkSimulator.Runtime.NetworkSimulatorPreset.Create("UE prueba", "latencia y perdida simuladas", SimDelayMs, SimJitterMs, 0, SimLossPct);
            sim.ChangeConnectionPreset(preset);
            bool active = Debug.isDebugBuild || Application.isEditor;
            Debug.Log($"[Net] simulador de red: {SimDelayMs} ms +-{SimJitterMs} ms, perdida {SimLossPct}% (activo={active}; en builds de release no tiene efecto)");
        }

        /// Fallo de internet: no se cae a jugar solo en silencio; vuelve al menu con el motivo (UI_SPEC: error.*).
        static void OnlineFailed(string reason) => StartFailed(reason, "internet no disponible");

        /// Sesion 25: tampoco en red local. Si el puerto ya estaba en uso (otra partida abierta en la misma PC), el anfitrion
        /// pasaba a jugar solo sin decirlo: el aviso «No se pudo iniciar Host» salia solo en el HUD de depuracion, y sus amigos
        /// no podian entrar sin que supiera por que.
        static void StartFailed(string reason, string what)
        {
            Debug.Log($"[Net] {what}: {reason}");
            NetAuth.Frozen = true;
            LeaveToMenu();
            Say(reason, 10f);
        }

        /// Relay responde de forma asincronica: si mientras tanto el jugador cancelo (Mode volvio a Solo o se pidio otra sesion),
        /// la respuesta tardia se descarta y no inicia ninguna conexion. (Ademas el coroutine muere con la escena al cancelar.)
        /// UE-19: cada intento tiene su numero; volver al menu o empezar otro intento invalida los anteriores, aunque sean del
        /// mismo modo (cancelar y volver a crear sala). La respuesta vieja no toca el transporte ni inicia nada.
        public static int Attempt { get; private set; }
        public static int RelayDiscarded { get; private set; }
        bool CancelledWhileWaiting(NetMode mode, int attempt)
        {
            if (this && Attempt == attempt && Mode == mode && Online) return false;
            RelayDiscarded++;
            Debug.Log($"[Net] respuesta de Relay descartada: el intento {attempt} ({mode}) se cancelo mientras se esperaba (vigente: {Attempt})");
            return true;
        }

        public IEnumerator Begin(NetMode mode)
        {
            var nm = EnsureManager();
            if (nm.IsListening && nm.IsClient && !nm.IsServer && mode == NetMode.Client)
            {   // la escena la recargo la sincronizacion de NGO al conectarse: la sesion sigue viva
                Debug.Log("[Net] escena sincronizada por el anfitrion; se mantiene la conexion");
                yield break;
            }
            if (nm.IsListening || nm.ShutdownInProgress)
            {   // escena recargada (reinicio de prueba o volver a solo): cerrar la sesion anterior antes de abrir otra
                nm.Shutdown();
                while (nm.ShutdownInProgress) yield return null;
                yield return null;
            }
            var utp = nm.GetComponent<UnityTransport>();
            Mode = mode; NetAuth.Frozen = false; ConnectedOnce = false;
            int attempt = ++Attempt;
            bool ok = false;
            switch (mode)
            {
                case NetMode.Solo:
                    for (ushort k = 0; k < 10 && !ok; k++)
                    {   // puerto local libre: permite varias instancias en la misma PC
                        utp.SetConnectionData("127.0.0.1", (ushort)(SoloPortBase + k), "127.0.0.1");
                        ok = nm.StartHost();
                        if (!ok) { nm.Shutdown(); while (nm.ShutdownInProgress) yield return null; }
                    }
                    break;
                case NetMode.Host:
                    if (Online)
                    {   // internet: el codigo de sala sale de la asignacion Relay
                        Say("lobby.creating", 20f);
                        var t = RelayConnector.Host(MaxPlayers - 1);
                        while (!t.IsCompleted) yield return null;
                        if (CancelledWhileWaiting(mode, attempt)) yield break;
                        if (!t.Result.ok) { OnlineFailed(t.Result.error); yield break; }
                        JoinCode = t.Result.code; RelayRegion = t.Result.region ?? "";
                        t.Result.Apply(utp);
                        ok = nm.StartHost();
                        if (ok) Say("relay.hosting|code=" + JoinCode);
                        break;
                    }
                    utp.SetConnectionData(ListenAddress, Port, ListenAddress);
                    ok = nm.StartHost();
                    if (ok) Say($"Anfitrion en el puerto {Port} (conexion directa LAN/localhost)");
                    break;
                case NetMode.Client:
                    nm.NetworkConfig.ConnectionData = System.Text.Encoding.UTF8.GetBytes(VersionTag);
                    if (Online)
                    {
                        var t = RelayConnector.Join(JoinCode);
                        while (!t.IsCompleted) yield return null;
                        if (CancelledWhileWaiting(mode, attempt)) yield break;
                        if (!t.Result.ok) { OnlineFailed(t.Result.error); yield break; }
                        JoinCode = t.Result.code; RelayRegion = t.Result.region ?? "";
                        t.Result.Apply(utp);
                        ok = nm.StartClient();
                        break;
                    }
                    utp.SetConnectionData(Address, Port);
                    ok = nm.StartClient();
                    if (ok) Say($"Conectando a {Address}:{Port}...");
                    break;
            }
            Debug.Log($"[Net] begin {mode} ok={ok} protocol={ProtocolVersion} transporte={(Online ? "relay codigo=" + HideCode(JoinCode, JoinCode) + " region=" + RelayRegion : "directo")}");
            if (ok && (SimDelayMs > 0 || SimLossPct > 0) && mode != NetMode.Solo) ApplyNetSim(nm);
            if (!ok && Online) { OnlineFailed("error.service"); yield break; }
            if (!ok && mode == NetMode.Host) { StartFailed("error.host_port", $"no se pudo abrir el puerto {Port}"); yield break; }
            if (!ok && mode == NetMode.Client) { StartFailed("error.connect_failed", $"no se pudo iniciar la conexion a {Address}:{Port}"); yield break; }
            if (!ok) Say("No se pudo iniciar la partida local."); // los diez puertos del modo solo ocupados
        }
    }
}
