using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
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
    [Header("Настройки сети")]
    [SerializeField] private int _httpPort = 8080;
    [SerializeField] private int _wsPort = 8081;

    [Header("UI для QR-кода")]
    [SerializeField] private RawImage _qrCodeImage;

    private readonly ConcurrentQueue<Action> _mainThreadActions = new ConcurrentQueue<Action>();
    private readonly Dictionary<string, IWebSocketConnection> _playerSockets = new Dictionary<string, IWebSocketConnection>();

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
        public string id;
        public string name;
        public Vec2Json move;
        public Vec2Json hands;
    }

    public static readonly Dictionary<string, PlayerInputData> Players = new Dictionary<string, PlayerInputData>();

    private void Start()
    {
        DontDestroyOnLoad(gameObject);

        _htmlContent = LoadControllerHtml();

        string localIp = GetLocalIPv4();
        string fullUrl = $"http://{localIp}:{_httpPort}/";
        Debug.Log("Ссылка для игроков: " + fullUrl);

        if (_qrCodeImage != null) _qrCodeImage.texture = GenerateQrCode(fullUrl);

        StartHttpServer();
        StartWebSocketServer();
    }

    private void Update()
    {
        while (_mainThreadActions.TryDequeue(out Action action))
        {
            action?.Invoke();
        }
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
        });
    }

    private void HandleClientMessage(IWebSocketConnection socket, string json)
    {
        PacketJson data = JsonUtility.FromJson<PacketJson>(json);
        if (data == null || string.IsNullOrEmpty(data.id)) return;

        if (!Players.TryGetValue(data.id, out PlayerInputData player))
        {
            int assignedIndex = Players.Count % 4;
            player = new PlayerInputData
            {
                id = data.id,
                name = data.name,
                colorIndex = assignedIndex
            };
            Players[data.id] = player;
            Debug.Log($"[Сервер] Подключился {player.name} (Цвет #{assignedIndex})");
        }

        if (!_playerSockets.TryGetValue(data.id, out IWebSocketConnection savedSocket) || savedSocket != socket)
        {
            _playerSockets[data.id] = socket;
            socket.Send($"{{\"type\":\"assign_color\",\"index\":{player.colorIndex}}}");
        }

        player.name = data.name;
        if (data.move != null) player.move = new Vector2(data.move.x, data.move.y);
        if (data.hands != null) player.hands = new Vector2(data.hands.x, data.hands.y);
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

    private Texture2D GenerateQrCode(string text)
    {
        BarcodeWriter writer = new BarcodeWriter
        {
            Format = BarcodeFormat.QR_CODE,
            Options = new QrCodeEncodingOptions { Height = 256, Width = 256, Margin = 1 }
        };
        Color32[] pixels = writer.Write(text);
        Texture2D texture = new Texture2D(256, 256);
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }
}
