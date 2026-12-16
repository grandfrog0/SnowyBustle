using TMPro;
using UnityEngine;

public class SledMarker : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    [SerializeField] private PlayerViewConfig _config;
    [SerializeField] private Renderer _circle;
    [SerializeField] private TMP_Text _nameLabel;

    private MaterialPropertyBlock _block;

    public void SetIndex(int index)
    {
        if (_config == null || index < 0 || index >= _config.MainColors.Count)
            return;

        Color color = _config.MainColors[index];

        if (_circle != null)
        {
            if (_block == null)
                _block = new MaterialPropertyBlock();

            _circle.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            _block.SetColor(ColorId, color);
            _circle.SetPropertyBlock(_block);
        }

        if (_nameLabel != null)
            _nameLabel.color = color;
    }

    public void SetName(string playerName)
    {
        if (_nameLabel != null)
            _nameLabel.text = playerName;
    }

    // Имя всегда повёрнуто к камере
    private void LateUpdate()
    {
        if (_nameLabel == null || Camera.main == null)
            return;

        _nameLabel.transform.rotation = Camera.main.transform.rotation;
    }
}