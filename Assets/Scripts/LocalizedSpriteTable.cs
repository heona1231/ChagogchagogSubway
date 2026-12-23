// 강혜원 작성

using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "LocalizedSpriteTable", menuName = "Localization/Sprite Table")]
public class LocalizedSpriteTable : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public string key;
        public Sprite korean;
        public Sprite english;
    }

    [SerializeField] private List<Entry> entries = new List<Entry>();
    private Dictionary<string, Entry> map;

    public Sprite Get(string key, OptionManager.LanguageType lang)
    {
        if (map == null)
        {
            map = new Dictionary<string, Entry>();
            foreach (var e in entries)
                if (!string.IsNullOrEmpty(e.key)) map[e.key] = e;
        }

        if (!map.TryGetValue(key, out var entry))
        {
            Debug.LogWarning($"[Localization] 키 없음: {key}");
            return null;
        }
        return lang == OptionManager.LanguageType.English ? entry.english : entry.korean;
    }
}