// 강혜원 작성

using System;
using System.Collections.Generic;
using UnityEngine;

public enum UserAction
{
    Grab,
    Rotate,
    Minigame,
    Menu
    // 숫자로 저장되므로 새 기능은 맨 아래에 추가
}

public static class KeyBinding
{
    [Serializable]
    private class BindPair
    {
        public UserAction action;
        public KeyCode key;
    }

    [Serializable]
    private class SaveData
    {
        public List<BindPair> pairs = new();
    }

    private const string SaveKey = "KeyBinding";

    private static readonly Dictionary<UserAction, KeyCode> defaults = new()
    {
        { UserAction.Grab, KeyCode.E },
        { UserAction.Rotate, KeyCode.R },
        { UserAction.Minigame, KeyCode.Space },
        { UserAction.Menu, KeyCode.Escape },
    };

    private static readonly Dictionary<UserAction, KeyCode> bindings = new(defaults);

    // 키 변경 중에는 게임 입력 막기
    public static bool IsRebinding { get; set; }

    static KeyBinding() => Load();

    public static KeyCode GetKey(UserAction action) => bindings[action];

    // 누른 순간 한 번
    public static bool GetDown(UserAction action) =>
        !IsRebinding && Input.GetKeyDown(bindings[action]);

    // 누르고 있는 동안 계속
    public static bool GetHeld(UserAction action) =>
        !IsRebinding && Input.GetKey(bindings[action]);

    public static void Bind(UserAction action, KeyCode key)
    {
        // 순회 중 딕셔너리 수정을 피하기 위해 키 목록 복사
        foreach (var other in new List<UserAction>(bindings.Keys))
        {
            // 같은 키를 쓰던 다른 기능은 해제
            if (other != action && bindings[other] == key)
                bindings[other] = KeyCode.None;
        }

        bindings[action] = key;
        Save();
    }

    public static void ResetToDefault()
    {
        foreach (var pair in defaults)
            bindings[pair.Key] = pair.Value;

        Save();
    }

    private static void Save()
    {
        var data = new SaveData();
        foreach (var pair in bindings)
            data.pairs.Add(new BindPair { action = pair.Key, key = pair.Value });

        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    private static void Load()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) return;

        var data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
        if (data?.pairs == null) return;

        foreach (var pair in data.pairs)
        {
            if (bindings.ContainsKey(pair.action))
                bindings[pair.action] = pair.key;
        }
    }
}