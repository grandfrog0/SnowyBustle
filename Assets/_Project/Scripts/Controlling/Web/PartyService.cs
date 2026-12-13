using System;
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

    private void Start()
    {
        _htmlContent = LoadControllerHtml();

        string localIp = GetLocalIPv4();
        FullUrl = $"http://{localIp}:{_httpPort}/";
        Debug.Log("Ссылка для игроков: " + FullUrl);
        OnUrlCreated?.Invoke(FullUrl);

        StartHttpServer();
        StartWebSocketServer();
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

    private string LoadControllerHtml()
    {
        string htmlPath = Path.Combine(Application.streamingAssetsPath, "controller.html");
        if (File.Exists(htmlPath)) return File.ReadAllText(htmlPath, Encoding.UTF8);

        Debug.LogError("Не найден файл: " + htmlPath);
        return null;
    }

    private void StartHttpServer()
    {
        _httpListener = new HttpListener();
        _httpListener.Prefixes.Add($"http://*:{_httpPort}/");
        _httpListener.Start();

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
        _webSocketServer = new WebSocketServer($"ws://0.0.0.0:{_wsPort}");
        _webSocketServer.Start(socket =>
        {
            socket.OnMessage = message => _mainThreadActions.Enqueue(() => HandleClientMessage(socket, message));
            socket.OnClose = () => _mainThreadActions.Enqueue(() => HandleSocketClosed(socket));
            socket.OnError = exception => _mainThreadActions.Enqueue(() => HandleSocketClosed(socket));
        });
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

    private string GetLocalIPv4()
    {
        string fallbackIp = "127.0.0.1";

        foreach (NetworkInterface networkInterface in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (networkInterface.OperationalStatus != OperationalStatus.Up) continue;
            if (networkInterface.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 &&
                networkInterface.NetworkInterfaceType != NetworkInterfaceType.Ethernet)
                continue;

            string description = networkInterface.Description.ToLower();
            string interfaceName = networkInterface.Name.ToLower();
            if (description.Contains("radmin") || description.Contains("virtual") || description.Contains("vmware") ||
                description.Contains("vpn") || description.Contains("tap") || description.Contains("tun") ||
                interfaceName.Contains("radmin") || interfaceName.Contains("vpn"))
                continue;

            IPInterfaceProperties ipProperties = networkInterface.GetIPProperties();
            bool hasGateway = ipProperties.GatewayAddresses.Count > 0;

            foreach (UnicastIPAddressInformation ip in ipProperties.UnicastAddresses)
            {
                if (ip.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                string address = ip.Address.ToString();

                if (!IsPrivateLanIp(address)) continue;

                if (hasGateway) return address;
                fallbackIp = address;
            }
        }

        return fallbackIp;
    }

    private bool IsPrivateLanIp(string ip)
    {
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
