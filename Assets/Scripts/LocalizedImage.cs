// °­Çý¿ø ÀÛ¼º

using UnityEngine;
using UnityEngine.UI;

public class LocalizedImage : MonoBehaviour
{
    [SerializeField] private string key;

    private Image image;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        image = GetComponent<Image>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        Localization.OnLanguageChanged += Apply;
        Apply();
    }

    private void OnDisable()
    {
        Localization.OnLanguageChanged -= Apply;
    }

    private void Apply()
    {
        Sprite sprite = Localization.GetSprite(key);
        if (sprite == null) return;

        if (image != null) image.sprite = sprite;
        else if (spriteRenderer != null) spriteRenderer.sprite = sprite;
    }
}