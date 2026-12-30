// �ڼ��� �ۼ�
using UnityEngine;
using UnityEngine.UI;

public class StageManager : MonoBehaviour
{
    public static StageManager Instance;

    //[SerializeField] private bool isSpecialSeatSuccess = false;
    [SerializeField] public StageDataArray[] chapterDatas;
    [SerializeField] private float limitTime = 60f;
    [SerializeField] private float targetTime = 30f;

    // 강혜원 작성, 배경 및 보드 이미지
    [Header("Stage Images")]
    [SerializeField] private GameObject bgImage;       // 배경 이미지를 보여줄 컴포넌트
    [SerializeField] private GameObject boardImage;    // 보드 이미지를 보여줄 컴포넌트

    [Header("Timer")]
    [SerializeField] private Transform timerFill;
    [SerializeField] private Transform targetTimeMarker;

    [Header("Panels")]
    [SerializeField] private GameObject clearPanel;

    [Header("Clear Star")]
    [SerializeField] private Image clearStarImage;
    [SerializeField] private Sprite star0Sprite;
    [SerializeField] private Sprite star1Sprite;
    [SerializeField] private Sprite star2Sprite;
    [SerializeField] private Sprite star3Sprite;

    [Header("Clear(Next) Button")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Image nextButtonImage;
    [SerializeField] private Sprite nextButtonActiveSprite;
    [SerializeField] private Sprite nextButtonDisabledSprite;

    [Header("Board")] // ������ �ۼ�, board ������Ʈ ���� ����
    [SerializeField] private Board bgBoard;
    [SerializeField] private Board gameBoard;

    [Header("Block")]
    [SerializeField] private Block blockPrefab;

    private StageData currentStageData;
    private bool isCleared = false;
    private Vector3 timerFillStartScale;
    //private Vector3 timerFillStartPosition;
    private float timerFillStartLeftX;
    private float timerFillStartWidth;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        int currentChapterNumber = GameManager.Instance.CurrentChapterNumber - 1;
        int currentStageNumber = GameManager.Instance.CurrentStageNumber - 1;
        currentStageData = FindStageData(currentChapterNumber, currentStageNumber);

        if (currentStageData == null) return;

        // 강혜원 작성, 배경 및 보드 이미지 적용
        if (bgImage != null && currentStageData.bgImage != null)
        {
            bgImage.GetComponent<SpriteRenderer>().sprite = currentStageData.bgImage;
        }
        if (boardImage != null && currentStageData.boardImage != null)
        {
            boardImage.GetComponent<SpriteRenderer>().sprite = currentStageData.boardImage;
        }

        if (clearPanel != null)
        {
            clearPanel.SetActive(false);
        }

        if (timerFill != null)
        {
            timerFillStartScale = timerFill.localScale;

            SpriteRenderer timerRenderer = timerFill.GetComponent<SpriteRenderer>();
            timerFillStartLeftX = timerRenderer.bounds.min.x;
            timerFillStartWidth = timerRenderer.bounds.size.x;
            //timerFillStartPosition = timerFill.position;
        }

        // ������ �ۼ�, ���&���� ���� ������ stageData�� ������ ����

        bgBoard.boardData = currentStageData.bgBoardData;
        gameBoard.boardData = currentStageData.gameBoardData;
        bgBoard.Initialize(currentStageData.bgBoardData);
        gameBoard.Initialize(currentStageData.gameBoardData);

        //GameManager.Instance.StartStage(
        //    currentStageData.limitTime,
        //    currentStageData.targetTime
        //);

        //Debug.Log($"é��{currentStageData.chapterNumber} ��������{currentStageData.stageNumber} ����");

        //서현아 수정, block data 가져오기
        /** 강혜원 수정, 초기 회전값 적용 위함 아래와 같이 수정
        foreach (var blockSpawnData in currentStageData.blockSpawnDatas)
        {
            Block newBlock = Instantiate(blockPrefab, blockSpawnData.spawnPosition, Quaternion.identity);
            newBlock.Initialize(blockSpawnData.blockDataPrefab);
            for(int i = 0; i < blockSpawnData.spawnRotation / 90; i++)
            {
                newBlock.RotateBlock();
            }
        }
        **/
        foreach (var blockSpawnData in currentStageData.blockSpawnDatas)
        {
            // RotateBlock()이 -90도씩 돌리므로 부호를 맞춤
            Quaternion spawnRotation = Quaternion.Euler(0f, 0f, -blockSpawnData.spawnRotation);
            Block newBlock = Instantiate(blockPrefab, blockSpawnData.spawnPosition, spawnRotation);
            newBlock.Initialize(blockSpawnData.blockDataPrefab);
        }

        //서현아 수정, audio 출력
        AudioManager.Instance.PlayBGM(AudioManager.Instance.bgmSoundsIngame[currentChapterNumber]);

        limitTime = currentStageData.limitTime;
        targetTime = currentStageData.targetTime;
        SetTargetTimeMarker();

        GameManager.Instance.StartStage(limitTime, targetTime);
        Debug.Log($"챕터 {currentChapterNumber},  {currentStageNumber}스테이지 블럭 생성 완료");

    }

    private void Update()
    {
        UpdateTimerBar();
    }

    // StageData 가져오기
    // 서현아 수정
    private StageData FindStageData(int chapterNumber, int stageNumber)
    {
        /*int chapterNumber = GameManager.Instance.CurrentChapterNumber;

        foreach (StageData data in stageDatas)
        {
            if (data.chapterNumber == chapterNumber && data.stageNumber == stageNumber)
            {
                return data;
            }
        }*/

        try
        {
            Debug.Log($"챕터{chapterNumber} {stageNumber}스테이지를 찾았습니다.");
            return chapterDatas[chapterNumber].stages[stageNumber];
        }
        catch
        {
            Debug.LogError($"챕터{chapterNumber} {stageNumber}스테이지를 찾을 수 없습니다.");
            return null;
        }
    }

    private void SetTargetTimeMarker()
    {
        if (targetTimeMarker == null || timerFill == null) //|| currentStageData == null)
        {
            return;
        }

        SpriteRenderer timerRenderer = timerFill.GetComponent<SpriteRenderer>();

        //float ratio = currentStageData.targetTime / currentStageData.limitTime;
        float ratio = (limitTime - targetTime) / limitTime;

        float leftX = timerRenderer.bounds.min.x;
        float rightX = timerRenderer.bounds.max.x;

        Vector3 markerPosition = targetTimeMarker.position;
        markerPosition.x = Mathf.Lerp(leftX, rightX, ratio);

        targetTimeMarker.position = markerPosition;
    }

    private void UpdateTimerBar()
    {
        if (timerFill == null) return;

        float ratio = GameManager.Instance.GetRemainingTimeRatio();

        Vector3 scale = timerFillStartScale;
        scale.x = timerFillStartScale.x * ratio;
        timerFill.localScale = scale;

        Vector3 position = timerFill.position;
        position.x = timerFillStartLeftX + (timerFillStartWidth * ratio / 2f);
        //timerFill.localScale = scale;
        timerFill.position = position;
    }

    public void CheckClear()
    {
        if (isCleared) return;
        /**if (!IsPuzzleCleared())
        {
            Debug.Log("���� �̿ϼ�");
            return;
        }**/

        // isCleared = true; // Ȯ�ο�

        bool isSpecialSeatSuccess = Board.Main.CheckAllSpecialSeatsSatisfied();

        GameManager.Instance.ClearStage(isSpecialSeatSuccess);
    }

    private bool IsPuzzleCleared()
    {
        // ��� ������ ���� ��ġ�� �������� Ȯ��
        return false;
    }

    private bool IsSpecialSeatSuccess()
    {
        // Ư�� �°��� Ư�� �¼��� �°� ��ġ�ƴ��� Ȯ��
        return false;
    }

    private void SetNextButtonState(int starCount)
    {
        bool canGoNext = starCount > 0;

        nextButton.interactable = canGoNext;

        if (canGoNext)
        {
            nextButtonImage.sprite = nextButtonActiveSprite;
        }
        else
        {
            nextButtonImage.sprite = nextButtonDisabledSprite;
        }
    }

    public void OpenClearPanel(int starCount)
    {
        if (clearPanel == null)
        {
            Debug.LogError("ClearPanel�� StageManager�� ������� �ʾҽ��ϴ�.");
            return;
        }

        if (clearStarImage == null)
        {
            Debug.LogError("ClearStarRenderer�� StageManager�� ������� �ʾҽ��ϴ�.");
            return;
        }

        Debug.Log($"OpenClearPanel ����� / �� {starCount}��");

        clearPanel.SetActive(true);
        //clearPanel.transform.SetAsLastSibling();
        GameManager.Instance.PauseStage();

        if (starCount == 0)
        {
            clearStarImage.sprite = star0Sprite;
        }
        else if (starCount == 1)
        {
            clearStarImage.sprite = star1Sprite;
        }
        else if (starCount == 2)
        {
            clearStarImage.sprite = star2Sprite;
        }
        else if (starCount == 3)
        {
            clearStarImage.sprite = star3Sprite;
        }

        SetNextButtonState(starCount);
    }

    //public void SaveStageStar(int stageNumber, int starCount)
    //{
    //    string key = "Chapter1Stage" + stageNumber + "Star";

    //    int savedStar = PlayerPrefs.GetInt(key, 0);

    //    if (starCount > savedStar)
    //    {
    //        PlayerPrefs.SetInt(key, starCount);
    //        PlayerPrefs.Save();
    //    }
    //}
    // �� ������ StageManager�� �ƴ϶� GameManager���� �� �ű� ������!
}
