using UnityEngine;

public class IconHover : MonoBehaviour
{
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite hoverSprite;

    // 강혜원 작성, 언어별 아이콘(입력 시 위 스프라이트보다 우선 적용)
    [SerializeField] private string normalKey;
    [SerializeField] private string hoverKey;

    private SpriteRenderer spriteRenderer;
    private bool isHovered; // 강혜원 작성

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // 강혜원 작성
    private void OnEnable()
    {
        Localization.OnLanguageChanged += Refresh;
        Refresh();
    }

    // 강혜원 작성
    private void OnDisable()
    {
        Localization.OnLanguageChanged -= Refresh;
        isHovered = false; // 비활성화되면 OnMouseExit가 안 올 수 있음
    }

    private void OnMouseEnter()
    {
        // 강혜원 작성
        isHovered = true;
        Refresh();

        AudioManager.Instance.PlaySFX(SFXType.UIHover);
    }
    private void OnMouseExit()
    {
        // 강혜원 작성
        isHovered = false;
        Refresh();
    }

    // 강혜원 작성, 현재 상태(호버 여부)와 현재 언어에 맞는 스프라이트 적용
    private void Refresh()
    {
        Sprite sprite = isHovered
            ? Resolve(hoverKey, hoverSprite)
            : Resolve(normalKey, normalSprite);

        if (sprite != null) spriteRenderer.sprite = sprite;
    }

    // 강혜원 작성
    private Sprite Resolve(string key, Sprite fallback)
    {
        if (string.IsNullOrEmpty(key)) return fallback;

        Sprite localized = Localization.GetSprite(key);
        return localized != null ? localized : fallback;
    }
}
