using UnityEngine;

public class IconHover : MonoBehaviour
{
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite hoverSprite;

    // 강혜원 작성, 언어별 아이콘(입력 시 위 스프라이트보다 우선 적용)
    [SerializeField] private string normalKey;
    [SerializeField] private string hoverKey;

    private SpriteRenderer spriteRenderer;
    private bool isHovered;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        Localization.OnLanguageChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        Localization.OnLanguageChanged -= Refresh;
        isHovered = false; // 비활성화되면 OnMouseExit가 안 올 수 있음
    }

    private void OnMouseEnter()
    {
        isHovered = true;
        Refresh();
        AudioManager.Instance.PlaySFX(SFXType.UIHover);
    }
    private void OnMouseExit()
    {
        isHovered = false;
        Refresh();
    }

    // 현재 상태(호버 여부)와 현재 언어에 맞는 스프라이트 적용
    private void Refresh()
    {
        Sprite sprite = isHovered
            ? Resolve(hoverKey, hoverSprite)
            : Resolve(normalKey, normalSprite);

        if (sprite != null) spriteRenderer.sprite = sprite;
    }

    private Sprite Resolve(string key, Sprite fallback)
    {
        if (string.IsNullOrEmpty(key)) return fallback;

        Sprite localized = Localization.GetSprite(key);
        return localized != null ? localized : fallback;
    }
}
