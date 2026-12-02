// 강혜원 작성

using System;
using UnityEngine;

public static class Localization
{
    private static LocalizedSpriteTable table;
    public static event Action OnLanguageChanged;

    // OptionManager가 없는 씬에서도 동작하도록 저장값을 직접 읽음
    public static OptionManager.LanguageType Current =>
        (OptionManager.LanguageType)PlayerPrefs.GetInt("Language", (int)OptionManager.LanguageType.Korean);

    public static Sprite GetSprite(string key)
    {
        if (table == null) table = Resources.Load<LocalizedSpriteTable>("LocalizedSpriteTable");
        return table != null ? table.Get(key, Current) : null;
    }

    public static void NotifyChanged() => OnLanguageChanged?.Invoke();
}