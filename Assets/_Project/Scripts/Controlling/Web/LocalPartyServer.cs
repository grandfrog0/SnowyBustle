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
using UnityEngine;
using UnityEngine.UI;
using ZXing;
using ZXing.QrCode;

public class LocalPartyServer : MonoBehaviour
{
    [Header("Настройки сети")]
    public int httpPort = 8080;
    public int wsPort = 8081;

    [Header("UI для QR-кода")]
    public RawImage qrCodeImage;
    public Text urlText; // Опционально: вывести ссылку текстом рядом с QR

    // Данные конкретного игрока, доступные из любого скрипта игры
    public class PlayerInputData
    {
        public string id;
        public string name;
        public int colorIndex; // 0: Красный, 1: Синий, 2: Зеленый, 3: Желтый
        public Vector2 move;
        public Vector2 hands;
    }

    // Словарь всех подключенных игроков (ключ = playerId)
    public static Dictionary<string, PlayerInputData> Players = new Dictionary<string, PlayerInputData>();

    private HttpListener _httpListener;
    private Thread _httpThread;
    private WebSocketServer _wsServer;
    private string _htmlContent;

    // Потокобезопасная очередь для передачи данных из сети в главный поток Unity
    private readonly ConcurrentQueue<Action> _mainThreadActions = new ConcurrentQueue<Action>();
    private readonly Dictionary<string, IWebSocketConnection> _playerSockets = new Dictionary<string, IWebSocketConnection>();

    // Вспомогательные классы для парсинга JSON от телефона
    [Serializable] private class Vec2Json { public float x; public float y; }
    [Serializable]
    private class PacketJson
    {
        public string id;
        public string name;
        public Vec2Json move;
        public Vec2Json hands;
    }

    private void Start()
    {
        DontDestroyOnLoad(gameObject);

        // 1. Читаем controller.html из StreamingAssets
        string htmlPath = Path.Combine(Application.streamingAssetsPath, "controller.html");
        if (File.Exists(htmlPath))
            _htmlContent = File.ReadAllText(htmlPath, Encoding.UTF8);
        else
            Debug.LogError("Не найден файл: " + htmlPath);

        // 2. Узнаем локальный IP и рисуем QR-код
        string localIp = GetLocalIPv4();
        string fullUrl = $"http://{localIp}:{httpPort}/";
        Debug.Log("Ссылка для игроков: " + fullUrl);

        if (urlText != null) urlText.text = fullUrl;
        if (qrCodeImage != null) qrCodeImage.texture = GenerateQR(fullUrl);

        // 3. Запускаем HTTP и WebSocket серверы
        StartHttpServer();
        StartWebSocketServer();
    }

    private void Update()
    {
        // Выполняем сетевые события в главном потоке Unity
        while (_mainThreadActions.TryDequeue(out var action))
        {
            action?.Invoke();
        }
    }

    // --- HTTP СЕРВЕР (раздает controller.html) ---
    private void StartHttpServer()
    {
        _httpListener = new HttpListener();
        _httpListener.Prefixes.Add($"http://*:{httpPort}/");
        _httpListener.Start();

        _httpThread = new Thread(() =>
        {
            while (_httpListener != null && _httpListener.IsListening)
            {
                try
                {
                    var context = _httpListener.GetContext();
                    byte[] buffer = Encoding.UTF8.GetBytes(_htmlContent ?? "<h1>controller.html not found</h1>");
                    context.Response.ContentType = "text/html; charset=utf-8";
                    context.Response.ContentLength64 = buffer.Length;
                    context.Response.OutputStream.Write(buffer, 0, buffer.Length);
                    context.Response.OutputStream.Close();
                }
                catch { }
            }
        });
        _httpThread.IsBackground = true;
        _httpThread.Start();
    }

    // --- WEBSOCKET СЕРВЕР (принимает стики и выдает цвета) ---
    private void StartWebSocketServer()
    {
        _wsServer = new WebSocketServer($"ws://0.0.0.0:{wsPort}");
        _wsServer.Start(socket =>
        {
            socket.OnMessage = message =>
            {
                _mainThreadActions.Enqueue(() => HandleClientMessage(socket, message));
            };
        });
    }

    //private void HandleClientMessage(IWebSocketConnection socket, string json)
    //{
    //    PacketJson data = JsonUtility.FromJson<PacketJson>(json);
    //    if (data == null || string.IsNullOrEmpty(data.id)) return;

    //    // Если это новый игрок — регистрируем и назначаем ему цвет (0..3)
    //    if (!Players.TryGetValue(data.id, out var player))
    //    {
    //        int assignedIndex = Players.Count % 4;
    //        player = new PlayerInputData
    //        {
    //            id = data.id,
    //            name = data.name,
    //            colorIndex = assignedIndex
    //        };
    //        Players[data.id] = player;
    //        Debug.Log($"Подключился {player.name} (Цвет #{assignedIndex})");
    //    }

    //    // Обновляем сокет (на случай если игрок обновил страницу) и отправляем цвет
    //    if (!_playerSockets.TryGetValue(data.id, out var savedSocket) || savedSocket != socket)
    //    {
    //        _playerSockets[data.id] = socket;
    //        socket.Send($"{{\"type\":\"assign_color\",\"index\":{player.colorIndex}}}");
    //    }

    //    // Обновляем положение джойстиков
    //    player.name = data.name;
    //    if (data.move != null) player.move = new Vector2(data.move.x, data.move.y);
    //    if (data.hands != null) player.hands = new Vector2(data.hands.x, data.hands.y);
    //}
    private void HandleClientMessage(IWebSocketConnection socket, string json)
    {
        PacketJson data = JsonUtility.FromJson<PacketJson>(json);
        if (data == null || string.IsNullOrEmpty(data.id)) return;

        if (!Players.TryGetValue(data.id, out var player))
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

        if (!_playerSockets.TryGetValue(data.id, out var savedSocket) || savedSocket != socket)
        {
            _playerSockets[data.id] = socket;
            socket.Send($"{{\"type\":\"assign_color\",\"index\":{player.colorIndex}}}");
        }

        player.name = data.name;
        if (data.move != null) player.move = new Vector2(data.move.x, data.move.y);
        if (data.hands != null) player.hands = new Vector2(data.hands.x, data.hands.y);

        // Временный лог для проверки движения стиков:
        if (player.move.sqrMagnitude > 0.01f || player.hands.sqrMagnitude > 0.01f)
        {
            Debug.Log($"[{player.name}] Move: {player.move} | Hands: {player.hands}");
        }
    }


    // --- ПОИСК ПРАВИЛЬНОГО IP В ЛОКАЛЬНОЙ СЕТИ ---
    //private string GetLocalIPv4()
    //{
    //    foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
    //    {
    //        if (ni.OperationalStatus != OperationalStatus.Up) continue;
    //        if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

    //        // Игнорируем виртуальные адаптеры (VirtualBox, VMware, VPN)
    //        string desc = ni.Description.ToLower();
    //        if (desc.Contains("virtual") || desc.Contains("vmware") || desc.Contains("vpn") || desc.Contains("radmin"))
    //            continue;

    //        foreach (UnicastIPAddressInformation ip in ni.GetIPProperties().UnicastAddresses)
    //        {
    //            if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
    //                return ip.Address.ToString();
    //        }
    //    }
    //    return "127.0.0.1";
    //}
    //private string GetLocalIPv4()
    //{
    //    string fallbackIp = "127.0.0.1";

    //    foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
    //    {
    //        if (ni.OperationalStatus != OperationalStatus.Up) continue;
    //        if (ni.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 &&
    //            ni.NetworkInterfaceType != NetworkInterfaceType.Ethernet)
    //            continue;

    //        var ipProps = ni.GetIPProperties();
    //        // У реального Wi-Fi или Ethernet всегда есть шлюз (Gateway)
    //        bool hasGateway = ipProps.GatewayAddresses.Count > 0;

    //        foreach (UnicastIPAddressInformation ip in ipProps.UnicastAddresses)
    //        {
    //            if (ip.Address.AddressFamily != AddressFamily.InterNetwork) continue;
    //            string addr = ip.Address.ToString();

    //            // Отсекаем TUN-адаптеры прокси (198.18.x.x) и локалхост
    //            if (addr.StartsWith("198.18.") || addr.StartsWith("127.")) continue;

    //            if (hasGateway) return addr; // Идеальное совпадение (реальный Wi-Fi / LAN)
    //            fallbackIp = addr;
    //        }
    //    }
    //    return fallbackIp;
    //}
    private string GetLocalIPv4()
    {
        string fallbackIp = "127.0.0.1";

        foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up) continue;
            if (ni.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 &&
                ni.NetworkInterfaceType != NetworkInterfaceType.Ethernet)
                continue;

            string desc = ni.Description.ToLower();
            string name = ni.Name.ToLower();
            if (desc.Contains("radmin") || desc.Contains("virtual") || desc.Contains("vmware") ||
                desc.Contains("vpn") || desc.Contains("tap") || desc.Contains("tun") ||
                name.Contains("radmin") || name.Contains("vpn"))
                continue;

            var ipProps = ni.GetIPProperties();
            bool hasGateway = ipProps.GatewayAddresses.Count > 0;

            foreach (UnicastIPAddressInformation ip in ipProps.UnicastAddresses)
            {
                if (ip.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                string addr = ip.Address.ToString();

                // Принимаем ТОЛЬКО стандартные локальные подсети (Wi-Fi / LAN / Точка доступа)
                if (IsPrivateLanIP(addr))
                {
                    if (hasGateway) return addr;
                    fallbackIp = addr;
                }
            }
        }
        return fallbackIp;
    }

    private bool IsPrivateLanIP(string ip)
    {
        if (ip.StartsWith("192.168.") || ip.StartsWith("10.")) return true;

        // Проверка диапазона 172.16.0.0 - 172.31.255.255 (включая iPhone Hotspot 172.20.10.x)
        if (ip.StartsWith("172."))
        {
            string[] parts = ip.Split('.');
            if (parts.Length >= 2 && int.TryParse(parts[1], out int secondOctet))
            {
                return secondOctet >= 16 && secondOctet <= 31;
            }
        }
        return false;
    }



    // --- ГЕНЕРАЦИЯ QR-КОДА ---
    private Texture2D GenerateQR(string text)
    {
        var writer = new BarcodeWriter
        {
            Format = BarcodeFormat.QR_CODE,
            Options = new QrCodeEncodingOptions { Height = 256, Width = 256, Margin = 1 }
        };
        Color32[] pixels = writer.Write(text);
        Texture2D tex = new Texture2D(256, 256);
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }

    private void OnApplicationQuit()
    {
        _httpListener?.Stop();
        _wsServer?.Dispose();
    }
}
