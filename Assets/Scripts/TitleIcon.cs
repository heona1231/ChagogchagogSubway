// �ڼ��� �ۼ�
using UnityEngine;
using UnityEngine.EventSystems;

public class TitleIcon : MonoBehaviour
{
    [SerializeField] private bool isStartIcon = false;
    [SerializeField] private bool isQuitIcon = false;

    [SerializeField] private bool isOptionIcon = false; // ������ ����, OptionIcon �߰�
    [SerializeField] private bool isGuideIcon = false;

    private void OnMouseUpAsButton()
    {
        AudioManager.Instance.AudioUiClick();

        // ������ �ۼ�, ����â ������ Ŭ���� ��� ����
        if (OptionManager.Instance != null && OptionManager.Instance.IsPanelOpen)
            return;

        if (isStartIcon)
        {
            GameManager.Instance.StartGame();
        }

        if (isQuitIcon)
        {
            GameManager.Instance.QuitGame();
        }

        if (isOptionIcon)
        {
            OptionManager.Instance.OpenSettingsPanel();
        }

        if (isGuideIcon)
        {
            OptionManager.Instance.OpenGuidePanel();
        }
    }
}
