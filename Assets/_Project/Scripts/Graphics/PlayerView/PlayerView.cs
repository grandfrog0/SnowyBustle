using System.Linq;
using UnityEngine;

public class PlayerView : MonoBehaviour
{
    private static readonly int ColorPropertyId = Shader.PropertyToID("_BaseColor");
    private static readonly int TexturePropertyId = Shader.PropertyToID("_BaseMap");

    [SerializeField] private PlayerViewConfig _config;

    [SerializeField] private Material _faceMaterial;
    [SerializeField] private Material _mainMaterial;
    [SerializeField] private Material _secondMaterial;


    private SkinnedMeshRenderer[] _renderers;

    private MaterialPropertyBlock _facePropertyBlock;
    private MaterialPropertyBlock _mainPropertyBlock;
    private MaterialPropertyBlock _secondPropertyBlock;

    public Animator Animator { get; private set; }

    private void Awake()
    {
        _renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);

        _facePropertyBlock = new MaterialPropertyBlock();
        _mainPropertyBlock = new MaterialPropertyBlock();
        _secondPropertyBlock = new MaterialPropertyBlock();

        Animator = GetComponent<Animator>();
    }

    public void SetName(string name)
    {
        Texture2D faceTexture = _config.Faces[name.Sum(x => x) % _config.Faces.Count];
        ApplyTexture(_facePropertyBlock, _faceMaterial, faceTexture);
    }

    public void SetIndex(int index)
    {
        Debug.Log(index, this);
        Color mainColor = _config.MainColors[index];
        ApplyColor(_mainPropertyBlock, _mainMaterial, mainColor);

        Color secondColor = _config.SecondColors[index];
        ApplyColor(_secondPropertyBlock, _secondMaterial, secondColor);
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

    private void ApplyTexture(MaterialPropertyBlock propertyBlock, Material material, Texture2D texture)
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
                    propertyBlock.SetTexture(TexturePropertyId, texture);
                    renderer.SetPropertyBlock(propertyBlock, i);
                }
            }
        }
    }
}
