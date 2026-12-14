using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Fleck;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using ZXing;
using ZXing.QrCode;

public class PartyService : MonoBehaviour
{
    public event Action<IPlayerInput> OnPlayerConnected;
    public event Action<IPlayerInput> OnPlayerDisconnected;

    public event Action<string> OnUrlCreated;
    public string FullUrl { get; private set; }

    [Header("Настройки сети")]
    [SerializeField] private int _httpPort = 8080;
    [SerializeField] private int _wsPort = 8081;
    [SerializeField] private float _playerTimeoutSeconds = 10f;

    private const int MaxPlayers = 4;

    private readonly ConcurrentQueue<Action> _mainThreadActions = new ConcurrentQueue<Action>();
    private readonly Dictionary<string, IWebSocketConnection> _playerSockets = new Dictionary<string, IWebSocketConnection>();

    private readonly Dictionary<string, float> _playerInactivity = new Dictionary<string, float>();
    private readonly HashSet<string> _playerInactivityIds = new HashSet<string>();

    private readonly List<string> _inactivePlayerIds = new List<string>();

    private HttpListener _httpListener;
    private Thread _httpThread;
    private WebSocketServer _webSocketServer;
    private string _htmlContent;

    public class PlayerInputData
    {
        public string id;
        public string name;
        public int colorIndex;
        public Vector2 move;
        public Vector2 hands;
        public bool isConnected = true;

        public void Update(PlayerInputData other)
        {
            id = other.id;
            name = other.name;
            colorIndex = other.colorIndex;
            move = other.move;
            hands = other.hands;
        }
    }

    [Serializable]
    private class Vec2Json
    {
        public float x;
        public float y;
    }

    [Serializable]
    private class PacketJson
    {
        public string type;
        public string id;
        public string name;
        public Vec2Json move;
        public Vec2Json hands;
    }

    public static readonly Dictionary<string, PlayerInputData> Players = new Dictionary<string, PlayerInputData>();

    private static readonly IPEndPoint DefaultRouteProbe = new IPEndPoint(IPAddress.Parse("8.8.8.8"), 53);

    private void Start()
    {
        StartCoroutine(StartServerRoutine());
    }

    private IEnumerator StartServerRoutine()
    {
        // На Android controller.html лежит внутри APK, поэтому читаем его через UnityWebRequest.
        yield return LoadControllerHtml();

        StartHttpServer();
        StartWebSocketServer();

        string localIp = PublishUrl(null);

        // Если сеть на устройстве поднялась позже запуска приложения (типично для Android-панелей),
        // ждём появления реального LAN-адреса вместо 127.0.0.1.
        float deadline = Time.unscaledTime + 30f;
        while (localIp.StartsWith("127.") && Time.unscaledTime < deadline)
        {
            yield return new WaitForSecondsRealtime(2f);
            localIp = PublishUrl(localIp);
        }
    }

    private string PublishUrl(string previousIp)
    {
        string localIp = GetLocalIPv4();
        if (previousIp == localIp) return localIp;

        FullUrl = $"http://{localIp}:{_httpPort}/";
        Debug.Log("Ссылка для игроков: " + FullUrl);
        OnUrlCreated?.Invoke(FullUrl);

        return localIp;
    }

    private void Update()
    {
        while (_mainThreadActions.TryDequeue(out Action action))
        {
            action?.Invoke();
        }

        DisconnectInactivePlayers();
    }

    private void OnApplicationQuit()
    {
        _httpListener?.Stop();
        _webSocketServer?.Dispose();
    }

    private IEnumerator LoadControllerHtml()
    {
        string htmlPath = Application.streamingAssetsPath + "/controller.html";

        // Windows / macOS / Linux: StreamingAssets — обычная папка на диске.
        if (!htmlPath.Contains("://"))
        {
            if (File.Exists(htmlPath))
            {
                _htmlContent = File.ReadAllText(htmlPath, Encoding.UTF8);
            }
            else
            {
                Debug.LogError("Не найден файл: " + htmlPath);
            }

            yield break;
        }

        // Android / WebGL: StreamingAssets упакованы в APK (jar:file://...), File.ReadAllText там не работает.
        using (UnityWebRequest request = UnityWebRequest.Get(htmlPath))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                _htmlContent = request.downloadHandler.text;
            }
            else
            {
                Debug.LogError($"Не удалось загрузить {htmlPath}: {request.error}");
            }
        }
    }

    private void StartHttpServer()
    {
        try
        {
            _httpListener = new HttpListener();
            _httpListener.Prefixes.Add($"http://*:{_httpPort}/");
            _httpListener.Start();
        }
        catch (Exception exception)
        {
            Debug.LogError($"[Сервер] Не удалось запустить HTTP-сервер на порту {_httpPort}: {exception.Message}");
            _httpListener = null;
            return;
        }

        _httpThread = new Thread(HandleHttpRequests) { IsBackground = true };
        _httpThread.Start();
    }

    private void HandleHttpRequests()
    {
        while (_httpListener != null && _httpListener.IsListening)
        {
            try
            {
                HttpListenerContext context = _httpListener.GetContext();
                byte[] buffer = Encoding.UTF8.GetBytes(_htmlContent ?? "<h1>controller.html not found</h1>");
                context.Response.ContentType = "text/html; charset=utf-8";
                context.Response.ContentLength64 = buffer.Length;
                context.Response.OutputStream.Write(buffer, 0, buffer.Length);
                context.Response.OutputStream.Close();
            }
            catch (HttpListenerException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }

    private void StartWebSocketServer()
    {
        try
        {
            _webSocketServer = new WebSocketServer($"ws://0.0.0.0:{_wsPort}");
            _webSocketServer.Start(socket =>
            {
                socket.OnMessage = message => _mainThreadActions.Enqueue(() => HandleClientMessage(socket, message));
                socket.OnClose = () => _mainThreadActions.Enqueue(() => HandleSocketClosed(socket));
                socket.OnError = exception => _mainThreadActions.Enqueue(() => HandleSocketClosed(socket));
            });
        }
        catch (Exception exception)
        {
            Debug.LogError($"[Сервер] Не удалось запустить WebSocket-сервер на порту {_wsPort}: {exception.Message}");
            _webSocketServer = null;
        }
    }

    private void HandleClientMessage(IWebSocketConnection socket, string json)
    {
        PacketJson data = JsonUtility.FromJson<PacketJson>(json);
        if (data == null) return;

        if (data.type == "leave")
        {
            if (!string.IsNullOrEmpty(data.id)) HandlePlayerLeave(socket, data.id);
            return;
        }

        if (string.IsNullOrEmpty(data.id)) return;

        if (!Players.TryGetValue(data.id, out PlayerInputData player))
        {
            int assignedIndex = GetFreeIndex();
            player = new PlayerInputData
            {
                id = data.id,
                name = data.name.Length > 16 ? data.name.Substring(0, 16) : data.name,
                colorIndex = assignedIndex
            };
            Players[data.id] = player;

            OnPlayerConnected?.Invoke(PlayerInput.FromData(player));
            Debug.Log($"[Сервер] Подключился {player.name} (Цвет #{assignedIndex})");
        }

        if (!_playerSockets.TryGetValue(data.id, out IWebSocketConnection savedSocket) || savedSocket != socket)
        {
            if (savedSocket != null && savedSocket != socket)
            {
                SendToSocket(savedSocket, "{\"type\":\"kick\"}");
                CloseSocket(savedSocket);
            }

            _playerSockets[data.id] = socket;
            socket.Send($"{{\"type\":\"assign_color\",\"index\":{player.colorIndex}}}");
        }

        player.name = data.name;
        if (data.move != null) player.move = new Vector2(data.move.x, data.move.y);
        if (data.hands != null) player.hands = new Vector2(data.hands.x, data.hands.y);
        _playerInactivity[data.id] = 0f;
        _playerInactivityIds.Add(data.id);
    }

    public void DisconnectPlayer(IPlayerInput playerInput)
    {
        if (playerInput != null) DisconnectPlayer(playerInput.Id);
    }

    public void DisconnectPlayer(string playerId)
    {
        if (string.IsNullOrEmpty(playerId)) return;
        if (!Players.TryGetValue(playerId, out PlayerInputData player)) return;

        _playerSockets.TryGetValue(playerId, out IWebSocketConnection socket);
        if (socket != null) SendToSocket(socket, "{\"type\":\"kick\"}");

        RemovePlayer(player);
        CloseSocket(socket);
    }

    private void HandleSocketClosed(IWebSocketConnection socket)
    {
        string playerId = _playerSockets.FirstOrDefault(pair => pair.Value == socket).Key;
        if (string.IsNullOrEmpty(playerId)) return;
        if (!Players.TryGetValue(playerId, out PlayerInputData player)) return;

        RemovePlayer(player);
    }

    private void HandlePlayerLeave(IWebSocketConnection socket, string playerId)
    {
        if (!_playerSockets.TryGetValue(playerId, out IWebSocketConnection savedSocket) || savedSocket != socket) return;

        DisconnectPlayer(playerId);
    }

    private void DisconnectInactivePlayers()
    {
        if (_playerTimeoutSeconds <= 0f) return;

        _inactivePlayerIds.Clear();
        foreach (string playerId in _playerSockets.Keys)
        {
            float inactivity = _playerInactivity[playerId] + Time.unscaledDeltaTime;
            _playerInactivity[playerId] = inactivity;

            if (inactivity >= _playerTimeoutSeconds) _inactivePlayerIds.Add(playerId);
        }

        foreach (string inactivePlayerId in _inactivePlayerIds)
        {
            DisconnectPlayer(inactivePlayerId);
        }
    }

    private void RemovePlayer(PlayerInputData player)
    {
        player.isConnected = false;
        player.move = Vector2.zero;
        player.hands = Vector2.zero;

        Players.Remove(player.id);
        _playerSockets.Remove(player.id);
        _playerInactivity.Remove(player.id);
        _playerInactivityIds.Remove(player.id);

        OnPlayerDisconnected?.Invoke(PlayerInput.FromData(player));
        Debug.Log($"[Сервер] Отключился {player.name} (Цвет #{player.colorIndex})");
    }

    private int GetFreeIndex()
    {
        for (int index = 0; index < MaxPlayers; index++)
        {
            if (!Players.Values.Any(player => player.colorIndex == index)) return index;
        }

        return Players.Count % MaxPlayers;
    }

    private void SendToSocket(IWebSocketConnection socket, string message)
    {
        try
        {
            socket.Send(message);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[Сервер] Не удалось отправить сообщение: {exception.Message}");
        }
    }

    private void CloseSocket(IWebSocketConnection socket)
    {
        if (socket == null) return;

        try
        {
            socket.Close();
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[Сервер] Не удалось закрыть соединение: {exception.Message}");
        }
    }

    private static readonly string[] IgnoredNamePrefixes =
    {
        "rmnet", "p2p", "dummy", "tun", "tap", "ppp", "usb", "sit", "ip6tnl",
        "v4-", "wg", "docker", "veth", "br-", "vmnet", "vethernet", "radmin",
        "hamachi", "tailscale", "zerotier", "zt", "utun", "awdl", "llw", "anpi",
        "bt-", "bnep"
    };

    private static readonly string[] IgnoredKeywords =
    {
        "virtual", "vpn", "vmware", "hyper-v", "radmin", "hamachi", "wireguard",
        "tailscale", "zerotier", "docker", "wsl", "loopback", "bluetooth",
        "npcap", "wintun", "tap-"
    };

    private string GetLocalIPv4()
    {
        string routeAddress = GetDefaultRouteAddress();
        List<string> candidates = CollectLanAddresses();

        Debug.Log($"[Сервер] IPv4-кандидаты: {(candidates.Count > 0 ? string.Join(", ", candidates) : "нет")}; маршрут по умолчанию: {routeAddress ?? "нет"}");

        // Адрес маршрута по умолчанию, если он же является LAN-адресом (обычный случай).
        if (IsPrivateLanIp(routeAddress) && candidates.Contains(routeAddress)) return routeAddress;

        // Иначе берём LAN-адрес Wi-Fi/Ethernet интерфейса.
        string privateCandidate = candidates.FirstOrDefault(IsPrivateLanIp);
        if (privateCandidate != null) return privateCandidate;

        // Wi-Fi/Ethernet не нашли — подойдёт приватный адрес маршрута по умолчанию.
        if (IsPrivateLanIp(routeAddress)) return routeAddress;

        // Последние варианты: любой рабочий адрес, кроме loopback/link-local.
        if (!string.IsNullOrEmpty(routeAddress) && !routeAddress.StartsWith("169.254.")) return routeAddress;
        if (candidates.Count > 0) return candidates[0];

        Debug.LogWarning("[Сервер] Не удалось определить IP-адрес локальной сети, используется 127.0.0.1");
        return "127.0.0.1";
    }

    private string GetDefaultRouteAddress()
    {
        try
        {
            using (Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
            {
                // Connect на UDP не отправляет пакеты, но заставляет ОС выбрать исходящий интерфейс.
                socket.Connect(DefaultRouteProbe);

                if (socket.LocalEndPoint is IPEndPoint endPoint &&
                    endPoint.Address != null &&
                    !IPAddress.IsLoopback(endPoint.Address))
                {
                    return endPoint.Address.ToString();
                }
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[Сервер] Не удалось определить адрес маршрута по умолчанию: " + exception.Message);
        }

        return null;
    }

    private List<string> CollectLanAddresses()
    {
        List<string> addresses = new List<string>();

        NetworkInterface[] networkInterfaces;
        try
        {
            networkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[Сервер] Не удалось получить список сетевых интерфейсов: " + exception.Message);
            return addresses;
        }

        foreach (NetworkInterface networkInterface in networkInterfaces)
        {
            try
            {
                if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;

                // На Android статус бывает Unknown, хотя адрес рабочий — не отбрасываем такие интерфейсы.
                if (networkInterface.OperationalStatus != OperationalStatus.Up &&
                    networkInterface.OperationalStatus != OperationalStatus.Unknown) continue;

                if (IsVirtualOrMobileInterface(networkInterface)) continue;

                foreach (UnicastIPAddressInformation unicastAddress in networkInterface.GetIPProperties().UnicastAddresses)
                {
                    IPAddress address = unicastAddress.Address;
                    if (address == null || address.AddressFamily != AddressFamily.InterNetwork) continue;
                    if (IPAddress.IsLoopback(address)) continue;

                    string ip = address.ToString();
                    if (ip.StartsWith("169.254.")) continue;
                    if (!addresses.Contains(ip)) addresses.Add(ip);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Сервер] Не удалось прочитать интерфейс {networkInterface.Name}: {exception.Message}");
            }
        }

        return addresses;
    }

    private bool IsVirtualOrMobileInterface(NetworkInterface networkInterface)
    {
        string name = networkInterface.Name ?? string.Empty;
        if (name.Equals("lo", StringComparison.OrdinalIgnoreCase)) return true;

        foreach (string prefix in IgnoredNamePrefixes)
        {
            if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return true;
        }

        string description = networkInterface.Description ?? string.Empty;
        string haystack = (name + " " + description).ToLowerInvariant();

        foreach (string keyword in IgnoredKeywords)
        {
            if (haystack.Contains(keyword)) return true;
        }

        return false;
    }

    private bool IsPrivateLanIp(string ip)
    {
        if (string.IsNullOrEmpty(ip)) return false;

        if (ip.StartsWith("192.168.") || ip.StartsWith("10.")) return true;

        if (ip.StartsWith("172."))
        {
            string[] parts = ip.Split('.');
            if (parts.Length >= 2 && int.TryParse(parts[1], out int secondOctet))
                return secondOctet >= 16 && secondOctet <= 31;
        }

        return false;
    }
}
