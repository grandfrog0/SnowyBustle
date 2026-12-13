using UnityEngine;
using UnityEngine.UI;
using Zenject;
using ZXing;
using ZXing.QrCode;

public class QRGenerator : MonoBehaviour
{
    [SerializeField] private RawImage _qrCodeImage;
    [Inject] private PartyService _partyService;

    private void Start()
    {
        _partyService.OnUrlCreated += OnUrlCreated;

        if (!string.IsNullOrEmpty(_partyService.FullUrl))
        {
            GenerateQrCode(_partyService.FullUrl);
        }
    }

    private void OnDestroy()
    {
        _partyService.OnUrlCreated -= OnUrlCreated;
    }

    private void OnUrlCreated(string fullUrl)
    {
        if (_qrCodeImage != null)
        {
            _qrCodeImage.texture = GenerateQrCode(fullUrl);
        }
    }

    private Texture2D GenerateQrCode(string text)
    {
        Debug.Log(text);
        BarcodeWriter writer = new BarcodeWriter
        {
            Format = BarcodeFormat.QR_CODE,
            Options = new QrCodeEncodingOptions { Height = 256, Width = 256, Margin = 1 }
        };
        Color32[] pixels = writer.Write(text);
        Texture2D texture = new Texture2D(256, 256);
        texture.SetPixels32(pixels);
        texture.Apply();

        _qrCodeImage.texture = texture;
        return texture;
    }
}
