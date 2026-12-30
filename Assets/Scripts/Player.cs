// 강혜원 작성

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using static Unity.Collections.AllocatorManager;

public class Player : MonoBehaviour
{
    [SerializeField] private Texture2D defaultCursor;
    [SerializeField] private Texture2D dragCursor;

    // 커서의 클릭 판정 지점
    [SerializeField] private Vector2 defaultHotSpotRatio = new Vector2(0.5f, 0.5f);
    [SerializeField] private Vector2 dragHotSpotRatio = new Vector2(0.5f, 0.5f);

    private enum CursorState { None, System, Game, Drag }
    private CursorState currentCursorState = CursorState.None;

    private Block hoveredBlock = null;
    private Block draggingBlock = null;
    private int draggingOrder = 100;

    private bool IsClickToAttach
    {
        get
        {
            if (OptionManager.Instance != null)
                return OptionManager.Instance.GetCurrentPickupType() == OptionManager.PickupType.Click;

            // OptionManager가 없는 씬이면 저장된 값을 직접 읽음 (기본값 Click)
            return PlayerPrefs.GetInt("PickupType", (int)OptionManager.PickupType.Click)
                   == (int)OptionManager.PickupType.Click;
        }
    }
    // 박세은 추가: 키 바인딩
    [Header("Keyboard Interaction")]
    [SerializeField] private StageIcon menuIcon;

    private void SetCursor(Texture2D tex, Vector2 ratio)
    {
        if (tex == null)
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            return;
        }

        Vector2 hotSpot = new Vector2(tex.width * ratio.x, tex.height * ratio.y);
        Cursor.SetCursor(tex, hotSpot, CursorMode.Auto);
    }

    private void Update()
    {
        // 박세은 추가: 키 바인딩
        HandleMenuInput();

        bool isPaused = GameManager.Instance != null && GameManager.Instance.IsPaused;
        if (!isPaused)
        {
            HandleHover();
            HandleInput();
        }
        else if (draggingBlock != null)
        {
            // 블록을 든 채로 일시정지되면 원래 자리로 되돌림
            CancelDrag();
        }

        UpdateCursor(isPaused);
    }
    
    // 마우스 위치에 블록이 있는지 감지
    private void HandleHover()
    {
        // 드래그 중일 때는 다른 블록 호버 무시
        if (draggingBlock != null) return;

        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Collider2D hit = Physics2D.OverlapPoint(mousePos);

        Block hitBlock = hit != null ? hit.GetComponentInParent<Block>() : null;

        if (hitBlock != hoveredBlock)
        {
            hoveredBlock = hitBlock;
        }
    }

    // 클릭 및 드래그 처리
    private void HandleInput()
    {
        // 좌클릭 (드래그 시작)
        if (Input.GetMouseButtonDown(0) || KeyBinding.GetDown(UserAction.Grab))
        {
            if (draggingBlock != null)
            {
                // 이미 들고 있다면 놓기 (클릭 모드에서만 가능)
                if (IsClickToAttach || KeyBinding.GetDown(UserAction.Grab))
                {
                    EndDrag();
                }
            }
            else if (hoveredBlock != null)
            {
                // 들고 있지 않다면 잡기
                StartDrag(hoveredBlock);
                AudioManager.Instance.PlaySFX(SFXType.BlockGrab);
            }
        }

        // 우클릭 (회전)
        if (Input.GetMouseButtonDown(1) || KeyBinding.GetDown(UserAction.Rotate)) // 박세은, R키 바인딩
        {
            Block targetBlock = draggingBlock != null ? draggingBlock : hoveredBlock;

            if (targetBlock != null)
            {
                TryRotateBlock(targetBlock);
            }
        }

        // 블록 이동 처리
        if (draggingBlock != null)
        {
            Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = 0f;

            // 배경 보드의 경계를 벗어나는 경우 블록의 위치를 강제
            if (Board.Background != null)
            {
                mousePos = Board.Background.GetClampedRawPosition(mousePos, draggingBlock.shapeOffset, draggingBlock.shapeCells);
            }

            draggingBlock.transform.position = mousePos;

            // 드래그하면서 의자 근처를 지나갈 때 실시간으로 의자 방향 회전
            /**
            if (Board.Main != null)
            {
                Vector2 rawPos = draggingBlock.transform.position;
                if (Board.Main.IsOverlappingBoard(rawPos, draggingBlock.shapeOffset, draggingBlock.shapeCells))
                {
                    Vector2 snappedPos = Board.Main.GetSnappedPosition(rawPos, draggingBlock.shapeOffset, draggingBlock.shapeCells);
                    // 마우스가 위치한 곳의 의자들에 블록의 현재 방향을 실시간 반영
                    Board.Main.UpdateChairsDirectionForBlock(draggingBlock, snappedPos, draggingBlock.shapeOffset, draggingBlock.shapeCells);
                }
            }
            **/

            // 보드에 놓여질 위치 보기 활성화
            UpdatePreview(draggingBlock, draggingBlock.transform.position);

            // 드래그 모드 전용 - 마우스를 떼면 배치
            if (!IsClickToAttach && Input.GetMouseButtonUp(0))
            {
                EndDrag();
            }
        }
    }

    private void StartDrag(Block targetBlock)
    {
        targetBlock.StopShake();

        //서현아 수정 : 다른 블럭 클릭 시 미니게임 초기화
        var activeMinigame = MinigameManager.Instance.CurrentlyActiveMinigame;
        if (activeMinigame != null)
        {
            if (targetBlock.gameObject != activeMinigame.gameObject)
            {
                activeMinigame.ResetMinigame();
                MinigameManager.Instance.EndMinigame();
            }
        }

        if (targetBlock.blockData.blockType == BlockType.Minigame)
        {
            // 미니게임 함수 호출
            Debug.Log("미니게임 호출");
            targetBlock.GetComponent<MinigameMashClick>().StartMinigame();
            return;
        }

        draggingBlock = targetBlock;

        draggingBlock.startDragPosition = draggingBlock.transform.position;
        draggingBlock.SaveOriginalState();

        if (draggingBlock.currentBoard != null)
        {
            draggingBlock.currentBoard.RemoveBlock(draggingBlock.startDragPosition, draggingBlock.shapeOffset, draggingBlock.shapeCells);
            draggingBlock.currentBoard = null;
        }

        draggingBlock.ChangeBlockSpriteSitdown(0);

        if (draggingBlock.spriteRenderer != null)
        {
            draggingBlock.spriteRenderer.sortingOrder = draggingOrder;
        }
    }

    private void EndDrag()
    {
        // 보드에 놓여질 위치 보기 비활성화
        if (Board.Main != null) Board.Main.HidePreview();
        if (Board.Background != null) Board.Background.HidePreview();

        if (draggingBlock.spriteRenderer != null)
        {
            draggingBlock.spriteRenderer.sortingOrder = draggingBlock.originalOrder;
        }

        Vector2 rawPos = draggingBlock.transform.position;
        bool isOverlappingMain = Board.Main != null && Board.Main.IsOverlappingBoard(rawPos, draggingBlock.shapeOffset, draggingBlock.shapeCells);

        if (isOverlappingMain)
        {
            Vector2 snappedPos = Board.Main.GetSnappedPosition(rawPos, draggingBlock.shapeOffset, draggingBlock.shapeCells);

            bool isChairCellBeforePlace = Board.Main.IsCenterChairCell(snappedPos, draggingBlock.shapeOffset);
            if (isChairCellBeforePlace && draggingBlock.shapeCells.Length == 1)
            {
                float chairAngle = Board.Main.GetCenterChairAngle(snappedPos, draggingBlock.shapeOffset);
                if (chairAngle != -1f)
                {
                    // 목표 각도와 현재 각도를 360도 체계(0~359)로 정규화
                    int targetAngle = Mathf.RoundToInt(chairAngle) % 360;
                    if (targetAngle < 0) targetAngle += 360;

                    int currentAngle = Mathf.RoundToInt(draggingBlock.transform.eulerAngles.z) % 360;
                    if (currentAngle < 0) currentAngle += 360;

                    int rotationsNeeded = 0;
                    // 각도가 일치할 때까지 블록 회전 (무한 루프 방지를 위해 최대 3회로 제한)
                    while (currentAngle != targetAngle && rotationsNeeded < 4)
                    {
                        draggingBlock.RotateBlock(); // -90도 회전 및 shapeCells 업데이트

                        currentAngle = Mathf.RoundToInt(draggingBlock.transform.eulerAngles.z) % 360;
                        if (currentAngle < 0) currentAngle += 360;
                        rotationsNeeded++;
                    }

                    // 회전 후 블록의 형태(shapeCells)가 변했으므로 스냅 위치를 다시 계산하여 격자 밖으로 삐져나가는 현상 방지
                    snappedPos = Board.Main.GetSnappedPosition(rawPos, draggingBlock.shapeOffset, draggingBlock.shapeCells);
                }
            }

            if (Board.Main.IsValidPlacement(snappedPos, draggingBlock.shapeOffset, draggingBlock.shapeCells))
            {
                AudioManager.Instance.PlaySFX(SFXType.BlockPlace);
                draggingBlock.ApplyToBoard(Board.Main, snappedPos);

                // Main 보드에 둘 때 의자 타일인지 확인 후 모양 변경
                UpdateBlockSpriteOnChair(draggingBlock, snappedPos);

                CheckGameClear();
            }
            else
            {
                draggingBlock.ReturnToStart();
                if (draggingBlock.currentBoard == Board.Main)
                    UpdateBlockSpriteOnChair(draggingBlock, draggingBlock.transform.position);
                else
                    draggingBlock.ChangeBlockSpriteSitdown(0);
            }
        }
        else if (Board.Background != null && Board.Background.IsValidPlacement(rawPos, draggingBlock.shapeOffset, draggingBlock.shapeCells))
        {
            Vector2 snappedPos = Board.Background.GetSnappedPosition(rawPos, draggingBlock.shapeOffset, draggingBlock.shapeCells);
            AudioManager.Instance.PlaySFX(SFXType.BlockPlace);
            draggingBlock.ApplyToBoard(Board.Background, snappedPos);

            // Background 보드로 갈 때는 일반 모양(서 있는 모양)으로 설정
            draggingBlock.ChangeBlockSpriteSitdown(0);

            Debug.Log($"<color=yellow>[배치 성공]</color> '{draggingBlock.name}' 블록이 <b>Background 보드</b>로 이동했습니다. 위치: {snappedPos}");
        }
        else
        {
            draggingBlock.ReturnToStart();

            if (draggingBlock.currentBoard == Board.Main)
                UpdateBlockSpriteOnChair(draggingBlock, draggingBlock.transform.position);
            else
                draggingBlock.ChangeBlockSpriteSitdown(0);
        }

        // 드래그 종료 처리
        Block currentDroppingBlock = draggingBlock;
        draggingBlock = null;

        // 드래그를 놓은 후 마우스가 벗어났는지 확인
        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        if (Physics2D.OverlapPoint(mousePos) == null)
        {
            hoveredBlock = null;
        }
    }

    // 드래그를 취소하고 블록을 집기 전 상태로 되돌리는 함수
    private void CancelDrag()
    {
        if (draggingBlock == null) return;

        // 보드에 놓여질 위치 보기 비활성화
        if (Board.Main != null) Board.Main.HidePreview();
        if (Board.Background != null) Board.Background.HidePreview();

        if (draggingBlock.spriteRenderer != null)
        {
            draggingBlock.spriteRenderer.sortingOrder = draggingBlock.originalOrder;
        }

        draggingBlock.ReturnToStart();

        // 돌아간 자리에 맞게 스프라이트 갱신
        if (draggingBlock.currentBoard == Board.Main)
            UpdateBlockSpriteOnChair(draggingBlock, draggingBlock.transform.position);
        else
            draggingBlock.ChangeBlockSpriteSitdown(0);

        draggingBlock = null;
        hoveredBlock = null;
    }

    private void TryRotateBlock(Block targetBlock)
    {
        targetBlock.StopShake();

        // 다음 회전 시의 가상 좌표를 계산
        Vector2Int[] currentCells = targetBlock.shapeCells;
        Vector2Int[] nextCells = new Vector2Int[currentCells.Length];
        for (int i = 0; i < currentCells.Length; i++)
        {
            nextCells[i] = new Vector2Int(currentCells[i].y, -currentCells[i].x);
        }

        Vector2 currentPos = targetBlock.transform.position;
        bool isDragging = (targetBlock == draggingBlock);

        // 바닥에 놓여있는 상태일 때의 예외 처리
        if (!isDragging)
        {
            Board board = targetBlock.currentBoard;
            if (board != null)
            {
                // 현재 자리에서 블록을 임시로 빼고 회전 시 배치 가능한지 검사
                board.RemoveBlock(currentPos, targetBlock.shapeOffset, currentCells);
                bool isValid = board.IsValidPlacement(currentPos, targetBlock.shapeOffset, nextCells);

                // 배경 보드에 있는 블록이 회전하면서 메인 보드 영역을 침범하는지 검사
                if (isValid && board == Board.Background && Board.Main != null)
                {
                    if (Board.Main.IsOverlappingBoard(currentPos, targetBlock.shapeOffset, nextCells))
                    {
                        isValid = false; // 메인 보드와 겹치면 회전 불가
                    }
                }

                if (!isValid)
                {
                    // 불가능하면 원상복구하고 회전 취소
                    board.PlaceBlock(targetBlock, currentPos, targetBlock.shapeOffset, currentCells);
                    // 회전 실패 시 피드백 추가
                    AudioManager.Instance.PlaySFX(SFXType.BlockCancle);
                    targetBlock.PlayShake();
                    return;
                }
            }
        }

        // 모든 예외 처리를 통과했으므로 블록 실제 회전
        targetBlock.RotateBlock();
        AudioManager.Instance.PlaySFX(SFXType.BlockRotate);

        // 바닥에 놓여있던 블록이면 갱신된 형태로 보드에 다시 등록
        if (!isDragging && targetBlock.currentBoard != null)
        {
            // RotateBlock() 내부에서 targetBlock.shapeCells가 갱신되었으므로 이를 사용해 다시 배치
            targetBlock.currentBoard.PlaceBlock(targetBlock, currentPos, targetBlock.shapeOffset, targetBlock.shapeCells);

            // 보드에 놓인 채로 회전했을 때, 메인 보드의 의자 위라면 스프라이트를 다시 계산해서 갱신
            if (targetBlock.currentBoard == Board.Main)
            {
                UpdateBlockSpriteOnChair(targetBlock, currentPos);
            }
        }
    }

    private void CheckGameClear()
    {
        Block[] allBlocks = Object.FindObjectsByType<Block>(FindObjectsSortMode.None);

        foreach (Block block in allBlocks)
        {
            if (block.currentBoard != Board.Main)
            {
                return; // 클리어 아님
            }
        }

        Debug.Log("[클리어!]");
        FindFirstObjectByType<StageManager>().CheckClear(); // 박세은, 클리어 판단 코드
    }

    // 박세은 추가: 키 바인딩(ESC키)
    private void HandleMenuInput()
    {
        if (!KeyBinding.GetDown(UserAction.Menu))
        {
            return;
        }

        // 클리어/실패 패널이 떠 있을 때는 메뉴를 열 수 없음
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            return;
        }

        if (menuIcon == null)
        {
            Debug.LogError("Player의 Menu Icon이 연결되지 않았습니다.");
            return;
        }

        menuIcon.ToggleMenu();
    }

    // Main과 Background 중 어느 보드에 미리보기를 띄울지 결정하는 함수
    private void UpdatePreview(Block block, Vector2 rawPos)
    {
        if (block == null) return;

        // Main 보드에 조금이라도 걸쳐있는지 확인
        bool isOverlappingMain = Board.Main != null && Board.Main.IsOverlappingBoard(rawPos, block.shapeOffset, block.shapeCells);

        if (isOverlappingMain)
        {
            // Main에 걸쳤다면 Main에 보여주고 Background 프리뷰는 끔
            if (Board.Main != null) Board.Main.ShowPreview(block, rawPos, block.shapeOffset, block.shapeCells);
            if (Board.Background != null) Board.Background.HidePreview();
        }
        else
        {
            // Main에 안 걸쳤다면 Background에 띄우기 시도
            if (Board.Main != null) Board.Main.HidePreview();
            if (Board.Background != null) Board.Background.ShowPreview(block, rawPos, block.shapeOffset, block.shapeCells);
        }
    }

    // 의자 위에 놓인 블록의 스프라이트를 계산하여 적용하는 함수
    public void UpdateBlockSpriteOnChair(Block block, Vector2 snappedPos)
    {
        bool isChair = Board.Main.IsChairCell(snappedPos, block.shapeOffset, block.shapeCells);
        if (!isChair)
        {
            block.ChangeBlockSpriteSitdown(0);
            return;
        }

        BlockDirection currentDir = block.GetCurrentDirection();
        float blockAngle = (float)currentDir;
        float tolerance = 5f;

        if (block.shapeCells.Length == 4)
        {
            // 4개 셀 각각의 의자 각도 가져오기
            float angle0 = Board.Main.GetChairAngle(snappedPos, block.shapeOffset, new Vector2Int[] { block.shapeCells[0] });
            float angle1 = Board.Main.GetChairAngle(snappedPos, block.shapeOffset, new Vector2Int[] { block.shapeCells[1] });
            float angle2 = Board.Main.GetChairAngle(snappedPos, block.shapeOffset, new Vector2Int[] { block.shapeCells[2] });
            float angle3 = Board.Main.GetChairAngle(snappedPos, block.shapeOffset, new Vector2Int[] { block.shapeCells[3] });

            bool isCell0OnChair = (angle0 != -1f);
            bool isCell1OnChair = (angle1 != -1f);
            bool isCell2OnChair = (angle2 != -1f);
            bool isCell3OnChair = (angle3 != -1f);

            int cellsOnChairCount = (isCell0OnChair ? 1 : 0) +
                                    (isCell1OnChair ? 1 : 0) +
                                    (isCell2OnChair ? 1 : 0) +
                                    (isCell3OnChair ? 1 : 0);

            // 의자에 올라간 셀 중 첫 번째 셀의 의자 각도 참조
            float chairAngle = isCell0OnChair ? angle0 : (isCell1OnChair ? angle1 : (isCell2OnChair ? angle2 : angle3));
            float chairAngleNorm = chairAngle % 360f;
            if (chairAngleNorm < 0f) chairAngleNorm += 360f;

            // 4개 셀의 착석 여부와 전체 카운트, 각도를 한눈에 출력
            Debug.Log($"[Block Debug] Count: {cellsOnChairCount} | Cells: ({isCell0OnChair}, {isCell1OnChair}, {isCell2OnChair}, {isCell3OnChair}) | ChairAngle: {chairAngleNorm}");

            // 4개의 셀 중 의자에 닿은 개수에 따라 분기 처리
            switch (cellsOnChairCount)
            {
                case 2:
                    // 2칸 전체가 의자에 놓인 경우 처리
                    if (chairAngleNorm == 90f)
                    {
                        if (isCell1OnChair && isCell2OnChair) block.ChangeBlockSpriteSitdown(4);
                        else if (isCell2OnChair && isCell3OnChair) block.ChangeBlockSpriteSitdown(5);
                    }
                    else if (chairAngleNorm == 270f)
                    {
                        if (isCell1OnChair && isCell2OnChair) block.ChangeBlockSpriteSitdown(4);
                        else if (isCell2OnChair && isCell3OnChair) block.ChangeBlockSpriteSitdown(5);
                    }
                    break;

                case 1:
                    // 1개 셀만 의자에 놓인 경우
                    if (chairAngleNorm == 90f)
                    {
                        if (blockAngle == 0f) block.ChangeBlockSpriteSitdown(1);
                        else if (blockAngle == 90f) block.ChangeBlockSpriteSitdown(3);
                        else if (blockAngle == 180f) block.ChangeBlockSpriteSitdown(2);
                        else if (blockAngle == 270f)
                        {
                            if (isCell1OnChair) block.ChangeBlockSpriteSitdown(1);
                            else if (isCell3OnChair) block.ChangeBlockSpriteSitdown(2);
                        }
                    }
                    else if (chairAngleNorm == 270f)
                    {
                        if (blockAngle == 0f) block.ChangeBlockSpriteSitdown(2);
                        else if (blockAngle == 90f)
                        {
                            if (isCell1OnChair) block.ChangeBlockSpriteSitdown(1);
                            else if (isCell3OnChair) block.ChangeBlockSpriteSitdown(2);
                        }
                        else if (blockAngle == 180f) block.ChangeBlockSpriteSitdown(1);
                        else if (blockAngle == 270f) block.ChangeBlockSpriteSitdown(3);
                    }
                    break;

                default:
                    block.ChangeBlockSpriteSitdown(0);
                    break;
            }
        }
        else if (block.shapeCells.Length == 3)
        {
            float angle0 = Board.Main.GetChairAngle(snappedPos, block.shapeOffset, new Vector2Int[] { block.shapeCells[0] });
            float angle1 = Board.Main.GetChairAngle(snappedPos, block.shapeOffset, new Vector2Int[] { block.shapeCells[1] });
            float angle2 = Board.Main.GetChairAngle(snappedPos, block.shapeOffset, new Vector2Int[] { block.shapeCells[2] });

            bool isCell0OnChair = (angle0 != -1f);
            bool isCell1OnChair = (angle1 != -1f);
            bool isCell2OnChair = (angle2 != -1f);

            int cellsOnChairCount = (isCell0OnChair ? 1 : 0) + (isCell1OnChair ? 1 : 0) + (isCell2OnChair ? 1 : 0);

            // 3개의 셀 중 2개가 의자에 놓인 경우
            if (cellsOnChairCount == 2)
            {
                // 기준이 될 의자 각도 가져오기
                float chairAngle = isCell0OnChair ? angle0 : (isCell1OnChair ? angle1 : angle2);
                float chairAngleNorm = chairAngle % 360f;
                if (chairAngleNorm < 0f) chairAngleNorm += 360f;

                if (chairAngleNorm == 90f)
                {
                    if (blockAngle == 180f) block.ChangeBlockSpriteSitdown(1);
                    else if (blockAngle == 270f) block.ChangeBlockSpriteSitdown(2);
                }
                else if (chairAngleNorm == 270f)
                {
                    if (blockAngle == 0f) block.ChangeBlockSpriteSitdown(1);
                    else if (blockAngle == 90f) block.ChangeBlockSpriteSitdown(2);
                }
            }
            // 3개의 셀 중 1개만 의자에 놓인 경우
            else if (cellsOnChairCount == 1)
            {
                float chairAngle = isCell0OnChair ? angle0 : (isCell1OnChair ? angle1 : angle2);
                float chairAngleNorm = chairAngle % 360f;
                if (chairAngleNorm < 0f) chairAngleNorm += 360f;

                if (chairAngleNorm == 90f)
                {
                    if (blockAngle == 0f) block.ChangeBlockSpriteSitdown(7);
                    else if (blockAngle == 90f) block.ChangeBlockSpriteSitdown(8);
                    else if (blockAngle == 180f)
                    {
                        if (isCell0OnChair) block.ChangeBlockSpriteSitdown(3);
                        else if (isCell2OnChair) block.ChangeBlockSpriteSitdown(5);
                    }
                    else if (blockAngle == 270f)
                    {
                        if (isCell1OnChair) block.ChangeBlockSpriteSitdown(4);
                        else if (isCell2OnChair) block.ChangeBlockSpriteSitdown(6);
                    }
                }
                else if (chairAngleNorm == 270f)
                {
                    if (blockAngle == 0f)
                    {
                        if (isCell0OnChair) block.ChangeBlockSpriteSitdown(3);
                        else if (isCell2OnChair) block.ChangeBlockSpriteSitdown(5);
                    }
                    else if (blockAngle == 90f)
                    {
                        if (isCell1OnChair) block.ChangeBlockSpriteSitdown(4);
                        else if (isCell2OnChair) block.ChangeBlockSpriteSitdown(6);
                    }
                    else if (blockAngle == 180f) block.ChangeBlockSpriteSitdown(7);
                    else if (blockAngle == 270f) block.ChangeBlockSpriteSitdown(8);
                }
            }
            else
            {
                block.ChangeBlockSpriteSitdown(0);
            }
        }
        else if (block.shapeCells.Length == 2)
        {
            float angle0 = Board.Main.GetChairAngle(snappedPos, block.shapeOffset, new Vector2Int[] { block.shapeCells[0] });
            float angle1 = Board.Main.GetChairAngle(snappedPos, block.shapeOffset, new Vector2Int[] { block.shapeCells[1] });

            bool isCell0OnChair = (angle0 != -1f);
            bool isCell1OnChair = (angle1 != -1f);

            // 두 사람 모두 의자에 놓일 경우
            if (isCell0OnChair && isCell1OnChair)
            {
                float diff = Mathf.Abs(angle0 - angle1);
                float chairAngleNorm = angle0 % 360f;
                if (chairAngleNorm < 0f) chairAngleNorm += 360f;

                if (diff <= tolerance)
                {
                    if (chairAngleNorm == 90f)
                    {
                        if (blockAngle == 0f) block.ChangeBlockSpriteSitdown(4);
                        else if (blockAngle == 180f) block.ChangeBlockSpriteSitdown(3);
                    }
                    else if (chairAngleNorm == 270f)
                    {
                        if (blockAngle == 0f) block.ChangeBlockSpriteSitdown(3);
                        else if (blockAngle == 180f) block.ChangeBlockSpriteSitdown(4);
                    }
                }
                else if (Mathf.Abs(diff - 180f) <= tolerance)
                {
                    block.ChangeBlockSpriteSitdown(0);
                }
            }
            // 한 사람만 의자에 놓일 경우
            else if (isCell0OnChair != isCell1OnChair)
            {
                float chairAngle = isCell0OnChair ? angle0 : angle1;
                float chairAngleNorm = chairAngle % 360f;
                if (chairAngleNorm < 0f) chairAngleNorm += 360f;

                if (chairAngleNorm == 90f)
                {
                    if (blockAngle == 0f)
                    {
                        if (isCell0OnChair) block.ChangeBlockSpriteSitdown(6);
                        else if (isCell1OnChair) block.ChangeBlockSpriteSitdown(8);
                    }
                    else if (blockAngle == 90f) block.ChangeBlockSpriteSitdown(2);
                    else if (blockAngle == 180f)
                    {
                        if (isCell0OnChair) block.ChangeBlockSpriteSitdown(5);
                        else if (isCell1OnChair) block.ChangeBlockSpriteSitdown(7);
                    }
                    else if (blockAngle == 270f) block.ChangeBlockSpriteSitdown(1);
                }
                else if (chairAngleNorm == 270f)
                {
                    if (blockAngle == 0f)
                    {
                        if (isCell0OnChair) block.ChangeBlockSpriteSitdown(5);
                        else if (isCell1OnChair) block.ChangeBlockSpriteSitdown(7);
                    }
                    else if (blockAngle == 90f) block.ChangeBlockSpriteSitdown(1);
                    else if (blockAngle == 180f)
                    {
                        if (isCell0OnChair) block.ChangeBlockSpriteSitdown(6);
                        else if (isCell1OnChair) block.ChangeBlockSpriteSitdown(8);
                    }
                    else if (blockAngle == 270f) block.ChangeBlockSpriteSitdown(2);
                }
            }
            else
            {
                block.ChangeBlockSpriteSitdown(0);
            }
        }
        else if (block.shapeCells.Length == 1)
        {
            block.ChangeBlockSpriteSitdown(1);
        }
        else
        {
            block.ChangeBlockSpriteSitdown(0);
        }
    }

    private void OnDisable()
    {
        // 씬 전환 등으로 Player가 비활성화/파괴되면 기본 커서로 복구
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        currentCursorState = CursorState.None;
    }

    // 현재 상황에 맞는 커서 결정
    private void UpdateCursor(bool isPaused)
    {
        CursorState target;

        if (draggingBlock != null)
            target = CursorState.Drag;          // 드래그 중엔 UI 위여도 드래그 커서 유지
        else if (isPaused || IsPointerOverUI())
            target = CursorState.System;
        else
            target = CursorState.Game;

        ApplyCursor(target);
    }

    // 상태가 바뀔 때만 SetCursor 호출 (매 프레임 호출 방지)
    private void ApplyCursor(CursorState state)
    {
        if (state == currentCursorState) return;
        currentCursorState = state;

        switch (state)
        {
            case CursorState.System:
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
                break;
            case CursorState.Game:
                SetCursorTexture(defaultCursor, defaultHotSpotRatio);
                break;
            case CursorState.Drag:
                SetCursorTexture(dragCursor, dragHotSpotRatio);
                break;
        }
    }

    private void SetCursorTexture(Texture2D tex, Vector2 ratio)
    {
        if (tex == null)
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            return;
        }
        Vector2 hotSpot = new Vector2(tex.width * ratio.x, tex.height * ratio.y);
        Cursor.SetCursor(tex, hotSpot, CursorMode.Auto);
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}