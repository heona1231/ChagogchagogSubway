using UnityEngine;

public class SettingsPanelDebug : MonoBehaviour
{
    private void OnEnable()
    {
        Debug.Log( // 강혜원 수정, 경고 -> 기본 로그
            $"★★★★★ SettingsPanel 켜짐 ★★★★★ " +
            $"frame={Time.frameCount}, time={Time.time}"
        );
    }

    private void OnDisable()
    {
        Debug.Log( // 강혜원 수정, 오류 -> 기본 로그
            $"★★★★★ SettingsPanel 꺼짐 ★★★★★ " +
            $"frame={Time.frameCount}, time={Time.time}\n" +
            System.Environment.StackTrace
        );
    }
}