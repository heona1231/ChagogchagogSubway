//서현아 작성

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class MinigameMashClick : MonoBehaviour
{
    [Header("guage")]
    [SerializeField] private float maxGauge = 100f;
    [SerializeField] private float autoChargeSpeed = 6f; //초당 게이지 차오르는 속도
    [SerializeField] private float clickDecreaseAmount = 5f; //클릭 한 번당 깎이는 양

    [Header("sprite")]
    [SerializeField]
    //key 값인 int 까지는 sprite를 보여줌
    private List<GaugeSpritePair> myGaugeSprites = new List<GaugeSpritePair>();

    [Header("clearBlockData")]
    [SerializeField]
    private BlockData clearedBlockData;

    private float currentGauge;
    private bool isGameActive = false;
    private Block block;
    private float fullGaugeTimer;

    private void Awake()
    {
        block = GetComponent<Block>();
    }

    //미니게임 세팅
    public void SetMinigameBlock(BlockDataMinigame inputBlockData)
    {
        clearedBlockData = inputBlockData.clearedBlockData;
        myGaugeSprites = inputBlockData.gaugeSprites;
    }

    //미니게임 시작 함수
    public void StartMinigame()
    {
        if (isGameActive) return;

        isGameActive = true;
        currentGauge = 80;
        
        MinigameManager.Instance.StartMashClickMinigame(this, this.transform.position, maxGauge);
        UpdateSprite();
        StartCoroutine(MinigameLoop());
    }

    private void UpdateSprite()
    {
        foreach (var pair in myGaugeSprites)
        {
            if (currentGauge > pair.gaugeValue)
            {
                block.ChangeBlockSprite(pair.sprite);
                break;
            }
        }
    }

    private IEnumerator MinigameLoop()
    {
        while (isGameActive)
        {
            // 강혜원 추가, 일시정지 적용 위함
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                // 게임 클리어 or 시간 초과: 미니게임 리셋
                if (!GameManager.Instance.IsPlaying)
                {
                    ResetMinigame(false);
                    MinigameManager.Instance.EndMinigame();
                    yield break;
                }

                // 메뉴 활성화: 잠시 정지
                if (GameManager.Instance.IsPaused)
                {
                    yield return null;
                    continue;
                }
            }

            currentGauge += autoChargeSpeed * Time.deltaTime;
            if (currentGauge > maxGauge)
            {
                currentGauge = maxGauge;
            }

            if (Input.GetMouseButtonDown(0) || KeyBinding.GetDown(UserAction.Minigame)) // 강혜원 수정, 키가 아닌 UserAction을 사용하도록 수정
            {
                currentGauge -= clickDecreaseAmount;
                if(currentGauge < 0)
                {
                    currentGauge = 0;
                }
                AudioManager.Instance.PlaySFX(SFXType.MiniClick);
            }

            MinigameManager.Instance.ReceiveCurrentGauge(currentGauge);
            UpdateSprite();

            if (currentGauge >= maxGauge)
            {
                fullGaugeTimer += Time.deltaTime;

                if (fullGaugeTimer >= 1f)
                {
                    ResetMinigame();
                    MinigameManager.Instance.EndMinigame();
                    yield break;
                }
            }
            else
            {
                fullGaugeTimer = 0f;
            }

            if (currentGauge <= 0)
            {
                Clear();
                yield break;
            }

            yield return null;
        }
    }

    //클리어시 블럭 변경
    private void Clear()
    {
        isGameActive = false;

        if (block.currentBoard != null)
        {
            block.currentBoard.RemoveBlock(
                block.transform.position,
                block.shapeOffset,
                block.shapeCells
            );
        }

        block.Initialize(clearedBlockData);

        if (block.currentBoard != null)
        {
            block.currentBoard.PlaceBlock(
                block,
                block.transform.position,
                block.shapeOffset,
                block.shapeCells
            );
        }

        MinigameManager.Instance.EndMinigame(true); // 강혜원 수정, 클리어 됐는지 확인 위함

        AudioManager.Instance.PlaySFX(SFXType.MiniClear);

        this.enabled = false;
    }

    //미니게임 리셋
    public void ResetMinigame(bool playSfx = true) // 강혜원 수정, 일시정지 시 효과음 중복 막기 위함
    {
        StopAllCoroutines();
        isGameActive = false;

        currentGauge = maxGauge;

        UpdateSprite();

        if (playSfx) // 강혜원 수정, 효과음 활성화 시 조건 추가
            AudioManager.Instance.PlaySFX(SFXType.MiniFail);
    }
}
