//서현아 작성

using UnityEngine;

public class MinigameManager : MonoBehaviour
{
    public static MinigameManager Instance { get; private set; }

    [Header("Minigame UI Prefab")]
    [SerializeField] private GameObject mashClickUiPrefab;

    private GameObject currentUiInstance;
    private MinigameUi currentUiScript;

    public MinigameMashClick CurrentlyActiveMinigame { get; private set; }

    [SerializeField] private Player player; // 강혜원 추가, Player.cs 함수 호출 위함

    private void Awake()
    {
        Instance = this;
    }

    // 강혜원 추가, 일시정지 중에는 미니게임 UI를 숨김/ 재개되면 다시 표시
    private void Update()
    {
        if (currentUiInstance == null) return;

        bool isPaused = GameManager.Instance != null && GameManager.Instance.IsPaused;

        if (currentUiInstance.activeSelf == isPaused)
        {
            currentUiInstance.SetActive(!isPaused);
        }
    }

    //미니게임 시작 시, 미니게임스크립트에서 호출할 함수
    public void StartMashClickMinigame(MinigameMashClick sourceBlock, Vector3 position, float maxGauge)
    {
        // 이미 미니게임 UI가 켜져 있다면 중복 실행 방지
        if (currentUiInstance != null) return;
        CurrentlyActiveMinigame = sourceBlock;

        currentUiInstance = Instantiate(mashClickUiPrefab, position, Quaternion.identity);
        if (currentUiInstance.TryGetComponent<MinigameUi>(out currentUiScript))
        {
            currentUiScript.SetupSlider(maxGauge);
        }
    }

    //미니게임 진행 시, 미니게임스크립트에서 호출할 함수
    public void ReceiveCurrentGauge(float currentValue)
    {
        if (currentUiScript != null)
        {
            currentUiScript.UpdateSlider(currentValue);
        }
    }

    //미니게임 끝날 시, 미니게임스크립트에서 호출할 함수
    public void EndMinigame(bool isCleared = false) // 강혜원 수정, 클리어 됐는지 확인
    {
        // 강혜원 추가, CurrentlyActiveMinigame을 null로 비우기 전에 실행해야 함
        if (isCleared && player != null && CurrentlyActiveMinigame != null)
        {
            Block block = CurrentlyActiveMinigame.GetComponent<Block>();

            // 메인 보드 위에 있을 때만 의자 스프라이트 갱신
            if (block != null && Board.Main != null && block.currentBoard == Board.Main)
            {
                player.UpdateBlockSpriteOnChair(block, block.transform.position);
            }
        }

        if (currentUiInstance != null)
        {
            Destroy(currentUiInstance);

            currentUiInstance = null;
            currentUiScript = null;
        }

        CurrentlyActiveMinigame = null;
    }
}