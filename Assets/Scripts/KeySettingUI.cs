// 박세은 작성

using System;
using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class KeySettingUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Dropdown actionDropdown;
    [SerializeField] private TMP_Text keyText;
    [SerializeField] private Button keyBlock; // 강혜원 작성, 키가 표시되는 기존 블록

    private readonly List<string> actionNames = new()
    {
        //"뒤로가기",
        "집기",
        "회전",
        "미니게임",
        "메뉴"
    };

    /** 강혜원 수정, 키 바인딩 위함
    private readonly List<string> defaultKeyNames = new()
    {
        //"ESC",
        "E",
        "R",
        "SPACE",
        "ESC"
    };
    **/

    // 강혜원 작성, 실제 키를 가져오기 위해 액션 목록으로 교체
    private readonly List<UserAction> actions = new()
    {
        UserAction.Grab,
        UserAction.Rotate,
        UserAction.Minigame,
        UserAction.Menu
    };

    // 강혜원 작성, 어떤 키가 눌렸는지 검사할 때 사용하는 전체 키 목록
    private static readonly KeyCode[] allKeys =
        (KeyCode[])Enum.GetValues(typeof(KeyCode));

    // 강혜원 작성, 실행 중인 키 입력 대기 코루틴
    private Coroutine rebindRoutine;

    private void Start()
    {
        if (actionDropdown == null || keyText == null || keyBlock == null)  // 강혜원 수정, 새로 추가한 keyBlock도 확인
        {
            Debug.LogError(
                "[KeySettingUI] Dropdown 또는 KeyText 또는 KeyBlock이 연결되지 않았습니다.");
            return;
        }

        SetupDropdown();

        actionDropdown.onValueChanged.AddListener(OnActionChanged);
        keyBlock.onClick.AddListener(OnKeyBlockClicked); // 강혜원 작성, 키 블록을 클릭하면 OnKeyBlockClicked가 실행되도록 등록

        OnActionChanged(actionDropdown.value);
    }

    // 강혜원 작성, 입력 대기 중에 설정창이 닫히면 대기 취소
    private void OnDisable()
    {
        if (rebindRoutine != null)
        {
            OnActionChanged(actionDropdown.value);
        }
    }

    private void OnDestroy()
    {
        if (actionDropdown != null)
        {
            actionDropdown.onValueChanged.RemoveListener(OnActionChanged);
        }

        // 강혜원 작성, 키 블록 클릭 이벤트 해제
        if (keyBlock != null)
        {
            keyBlock.onClick.RemoveListener(OnKeyBlockClicked);
        }
    }

    private void SetupDropdown()
    {
        actionDropdown.ClearOptions();
        actionDropdown.AddOptions(actionNames);

        actionDropdown.value = 0;
        actionDropdown.RefreshShownValue();
    }

    private void OnActionChanged(int selectedIndex)
    {
        StopRebind(); // 강혜원 작성, 입력 대기 중 다른 기능을 선택하면 기존 대기 취소

        if (selectedIndex < 0 || selectedIndex >= actions.Count) // 강혜원 수정, defaultKeyNames -> actions
        {
            keyText.text = "-";
            return;
        }

        keyText.text = ToDisplayName(KeyBinding.GetKey(actions[selectedIndex])); // 강혜원 수정, 현재 설정된 실제 키를 표시
    }

    // 강혜원 작성, 키 블록을 클릭했을 때 입력 대기를 시작하는 함수
    private void OnKeyBlockClicked()
    {
        if (rebindRoutine != null)
        {
            OnActionChanged(actionDropdown.value);
            return;
        }

        rebindRoutine = StartCoroutine(RebindRoutine(actions[actionDropdown.value]));
    }

    // 강혜원 작성, 새 키가 눌릴 때까지 기다렸다가 해당 기능의 키로 저장하는 코루틴
    private IEnumerator RebindRoutine(UserAction action)
    {
        KeyBinding.IsRebinding = true;
        keyText.text = "...";

        // 블록이 선택된 상태면 Space/Enter가 클릭으로 처리되므로 선택 해제
        EventSystem.current.SetSelectedGameObject(null);

        KeyCode pressed = KeyCode.None;
        while (pressed == KeyCode.None)
        {
            yield return null;

            // 입력 대기 중 설정창이 닫히면 취소
            if (!keyBlock.gameObject.activeInHierarchy)
            {
                keyText.text = ToDisplayName(KeyBinding.GetKey(action));
                KeyBinding.IsRebinding = false;
                rebindRoutine = null;
                yield break;
            }

            pressed = GetPressedKey();
        }

        KeyBinding.Bind(action, pressed);
        keyText.text = ToDisplayName(pressed);

        // 방금 누른 키가 게임 입력으로 처리되지 않도록 한 프레임 대기
        yield return null;
        KeyBinding.IsRebinding = false;
        rebindRoutine = null;
    }

    // 강혜원 작성, 입력 대기를 중단하고 게임 입력을 다시 허용하는 함수
    private void StopRebind()
    {
        if (rebindRoutine == null) return;

        StopCoroutine(rebindRoutine);
        rebindRoutine = null;
        KeyBinding.IsRebinding = false;
    }

    // 강혜원 작성, 이번 프레임에 눌린 키보드 키를 반환하는 함수 - 눌린 키가 없으면 None을 반환
    private static KeyCode GetPressedKey()
    {
        if (!Input.anyKeyDown) return KeyCode.None;

        foreach (KeyCode key in allKeys)
        {
            if (key > KeyCode.None && key < KeyCode.Mouse0 && Input.GetKeyDown(key))
                return key;
        }

        return KeyCode.None;
    }

    // 강혜원 작성, KeyCode를 화면에 표시할 이름으로 바꾸는 함수
    private static string ToDisplayName(KeyCode key)
    {
        if (key == KeyCode.None) return "-";
        if (key == KeyCode.Escape) return "ESC";
        if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9)
            return ((int)(key - KeyCode.Alpha0)).ToString();

        return key.ToString().ToUpper();
    }
}
