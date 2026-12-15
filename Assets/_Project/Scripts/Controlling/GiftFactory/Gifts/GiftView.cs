using System.Linq;
using UnityEngine;

public class GiftView : MonoBehaviour
{
    private static readonly int ColorPropertyId = Shader.PropertyToID("_BaseColor");
    private static readonly int TexturePropertyId = Shader.PropertyToID("_BaseMap");

    [field: SerializeField] public GiftShape Shape { get; private set; }

    private PresentConfig _config;

    [SerializeField] private Material _mainMaterial;
    [SerializeField] private Material _secondMaterial;


    private MeshRenderer[] _renderers;

    private MaterialPropertyBlock _mainPropertyBlock;
    private MaterialPropertyBlock _secondPropertyBlock;

    private void Awake()
    {
        _renderers = GetComponentsInChildren<MeshRenderer>(true);

        _mainPropertyBlock = new MaterialPropertyBlock();
        _secondPropertyBlock = new MaterialPropertyBlock();
    }

    public void Initialize(PresentConfig config)
    {
        _config = config;
        Refresh();
    }

    public void Refresh()
    {
        ApplyColor(_mainPropertyBlock, _mainMaterial, _config.MainColor);
        ApplyColor(_secondPropertyBlock, _secondMaterial, _config.SecondColor);
    }

    private void ApplyColor(MaterialPropertyBlock propertyBlock, Material material, Color color)
    {
        if (material == null) return;

        foreach (var renderer in _renderers)
        {
            // Используем sharedMaterials, чтобы НЕ создавать копии материалов в памяти!
            Material[] sharedMats = renderer.sharedMaterials;

            for (int i = 0; i < sharedMats.Length; i++)
            {
                // Если в этом слоте стоит нужный нам материал — меняем его свойства
                if (sharedMats[i] == material)
                {
                    renderer.GetPropertyBlock(propertyBlock, i);
                    propertyBlock.SetColor(ColorPropertyId, color);
                    renderer.SetPropertyBlock(propertyBlock, i);
                }
            }
        }
    }
}
