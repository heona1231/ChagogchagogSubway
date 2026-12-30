//서현아 작성

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Block : MonoBehaviour
{
    [SerializeField] private GameObject blockCell;
    [SerializeField] private float gridSize = 1f;
    [SerializeField] public BlockData blockData;

    [SerializeField] public GameObject blockSprite; // 강혜원 수정, 타 클래스에서 사용을 위해 publid으로 변경
    [SerializeField] private GameObject blockOutlineSprite;

    // 강혜원 작성
    //[SerializeField] private PassengerType currentType = PassengerType.Normal;
    //public PassengerType CurrentType => currentType;
    //서현아 수정, blockData에서 설정하도록 옮김
    [SerializeField] public Vector2 shapeOffset;
    [HideInInspector] public Vector2Int[] shapeCells;
    [HideInInspector] public Board currentBoard = null;
    [HideInInspector] public Vector2 startDragPosition;
    [HideInInspector] public SpriteRenderer spriteRenderer;
    [HideInInspector] public int originalOrder;

    // 강혜원 작성, 블록의 현재 상태 저장용 변수들
    [HideInInspector] public Board originalBoard;
    private Quaternion originalRotation;
    private Vector2Int[] originalShapeCells;

    // 강혜원 작성, 블록의 흔들림 구현 위함
    [Header("Shake")]
    [SerializeField] private float shakeDuration = 0.2f;
    [SerializeField] private float shakeStrength = 0.08f;
    [SerializeField] private int shakeCount = 3; // 왕복 횟수
    private Coroutine shakeCoroutine;
    private Vector3 shakeOriginLocalPos;

    private void Awake()
    {
        // 강혜원 작성, sprite order 초기값 저장
        if (blockSprite != null)
        {
            spriteRenderer = blockSprite.GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                originalOrder = spriteRenderer.sortingOrder;
            }
        }
    }

    /*private void Start()
    {
        if (blockData != null)
        {
            Initialize(blockData);
        }

        // 강혜원 작성, 생성 시 어느 보드에 있는지 확인 후 해당 자리를 true로 변경
        if (Board.Main != null && Board.Main.IsValidPlacement(transform.position, shapeOffset, shapeCells))
        {
            ApplyToBoard(Board.Main, Board.Main.GetSnappedPosition(transform.position, shapeOffset, shapeCells));
        }
        else if (Board.Background != null && Board.Background.IsValidPlacement(transform.position, shapeOffset, shapeCells))
        {
            ApplyToBoard(Board.Background, Board.Background.GetSnappedPosition(transform.position, shapeOffset, shapeCells));
        }
    }*/

    public void Initialize(BlockData inputBlockData)
    {
        this.blockData = inputBlockData;
        BuildBlock();
        GetGimmickComponenet();
    }

    //blockData를 토대로 모양 구성
    public void BuildBlock()
    {
        foreach (Transform child in transform)
        {
            if (child == blockSprite.transform || child == blockOutlineSprite.transform)
                continue;
            Destroy(child.gameObject);
        }

        blockSprite.GetComponent<SpriteRenderer>().sprite = blockData.blockSprite;
        blockOutlineSprite.GetComponent<SpriteRenderer>().sprite = blockData.blockOutlineSprite;
        blockOutlineSprite.gameObject.SetActive(false);

        blockSprite.gameObject.transform.position = blockData.spriteOffset;

        shapeOffset = blockData.shapeOffset;
        Vector3 offsetPosition = new Vector3(blockData.spriteOffset.x, blockData.spriteOffset.y, 0);
        blockSprite.transform.localPosition = offsetPosition;
        blockOutlineSprite.transform.localPosition = offsetPosition;

        List<Vector2Int> cellsList = new List<Vector2Int>(); // 강혜원 작성, Board 전달용 shapeCells 생성
        int rotationCount = Mathf.RoundToInt(transform.eulerAngles.z / 90f) % 4; // 강혜원 작성, 초기 회전 값 적용 위함

        // 강혜원 수정, 초기 회전 값 적용 위함
        for (int y = 0; y < 3; y++)
        {
            for (int x = 0; x < 3; x++)
            {
                if (blockData.GetShapeAt(y,x))  
                {
                    // 기본 상대 좌표 (데이터 기반)
                    int rx = x - 1;
                    int ry = 1 - y;

                    // 현재 회전 상태(rotationCount)만큼 좌표를 미리 회전시킴
                    for (int i = 0; i < rotationCount; i++)
                    {
                        int temp = rx;
                        rx = -ry;
                        ry = temp;
                    }

                    GameObject cell = Instantiate(blockCell, transform);

                    // 회전된 좌표를 기반으로 배치
                    cell.transform.localPosition = new Vector3(rx * gridSize, ry * gridSize, 0);

                    if (cell.TryGetComponent<SpriteRenderer>(out var sr))
                    {
                        sr.color = Color.white;
                    }

                    // 회전이 반영된 최종 좌표를 Board 전달용 리스트에 추가
                    cellsList.Add(new Vector2Int(rx, ry));
                }
            }
        }

        shapeCells = cellsList.ToArray(); // 강혜원 작성
        //서현아 수정 초기 회전값 오류로 밑의 TryApplyToBoard() 코드로 대체
        /*if (Board.Main != null && Board.Main.IsValidPlacement(transform.position, shapeOffset, shapeCells))
        {
            ApplyToBoard(Board.Main, Board.Main.GetSnappedPosition(transform.position, shapeOffset, shapeCells));
        }
        else if (Board.Background != null && Board.Background.IsValidPlacement(transform.position, shapeOffset, shapeCells))
        {
            ApplyToBoard(Board.Background, Board.Background.GetSnappedPosition(transform.position, shapeOffset, shapeCells));
        }*/
    }

    public void TryApplyToBoard()
    {
        if (Board.Main != null &&
            Board.Main.IsValidPlacement(transform.position, shapeOffset, shapeCells))
        {
            ApplyToBoard(
                Board.Main,
                Board.Main.GetSnappedPosition(transform.position, shapeOffset, shapeCells)
            );
        }
        else if (Board.Background != null &&
                 Board.Background.IsValidPlacement(transform.position, shapeOffset, shapeCells))
        {
            ApplyToBoard(
                Board.Background,
                Board.Background.GetSnappedPosition(transform.position, shapeOffset, shapeCells)
            );
        }
    }

    //blockType에 따라 컴포넌트 추가 부여
    private void GetGimmickComponenet()
    {
        if (blockData.blockType == BlockType.Minigame && blockData is BlockDataMinigame minigameData)
        {
            gameObject.AddComponent<MinigameMashClick>();
            this.GetComponent<MinigameMashClick>().SetMinigameBlock(minigameData);
        }
    }

    //이동 함수
    public void MoveTO(Vector2 newPosition)
    {
        transform.position = newPosition;
    }

    //회전 함수 (호출시 90도 돌아감)
    public void RotateBlock()
    {
        transform.Rotate(0, 0, -90f);

        // 강혜원 작성, 회전 시 보드가 검사해야 하는 좌표도 함께 처리
        for (int i = 0; i < shapeCells.Length; i++)
        {
            int nx = shapeCells[i].y;
            int ny = -shapeCells[i].x;
            shapeCells[i] = new Vector2Int(nx, ny);
        }
    }

    //테두리 보이기/끄기
    public void ShowOutline(bool isShown, bool isRed)
    {
        if(isRed)
        {
            blockOutlineSprite.GetComponent<SpriteRenderer>().color = Color.red;
        }
        else
        {
            blockOutlineSprite.GetComponent<SpriteRenderer>().color = Color.white;
        }
        blockOutlineSprite.gameObject.SetActive(isShown);
    }

    //블럭 sprite 변경
    public void ChangeBlockSprite(Sprite sprite)
    {
        blockSprite.GetComponent<SpriteRenderer>().sprite = sprite;
    }

    //앉았을때 블럭 sprite 변경
    public void ChangeBlockSpriteSitdown(int sitState)
    {
        if (sitState == 0)
        {
            ChangeBlockSprite(blockData.blockSprite);
        }
        else if (sitState > 0 && sitState <= blockData.blockSpriteSit.Length)
        {
            ChangeBlockSprite(blockData.blockSpriteSit[sitState - 1]);
        }
    }

    // 강혜원 작성, 보드에 등록하고 위치 설정
    public void ApplyToBoard(Board targetBoard, Vector2 targetPosition)
    {
        transform.position = targetPosition;
        targetBoard.PlaceBlock(this, transform.position, shapeOffset, shapeCells);
        currentBoard = targetBoard;
    }

    // 강혜원 작성, 실패 시 원래 자리로 되돌아가는 함수
    public void ReturnToStart()
    {
        // 위치, 회전, 모양 배열을 드래그 시작 전 상태로 완벽 복구
        transform.position = startDragPosition;
        transform.rotation = originalRotation;
        shapeCells = originalShapeCells;

        // 소속 보드 복구 및 재등록
        currentBoard = originalBoard;
        if (currentBoard != null)
        {
            currentBoard.PlaceBlock(this, transform.position, shapeOffset, shapeCells);
            AudioManager.Instance.PlaySFX(SFXType.BlockCancle);
        }
    }

    // 강혜원 작성, 드래그 시작 시점의 원본 상태를 저장
    public void SaveOriginalState()
    {
        originalBoard = currentBoard;
        originalRotation = transform.rotation;
        originalShapeCells = (Vector2Int[])shapeCells.Clone(); // 참조가 꼬이지 않게 복제해서 백업
    }

    // 강혜원 작성, 아웃라인 활성화 상태를 반환(빌런 블럭 미니게임 후 사용)
    public bool isOutlineActive()
    {
        return blockOutlineSprite.activeSelf;
    }

    // 강혜원 작성, 현재 블럭의 회전 각도를 기반으로 방향을 반환하는 함수
    public BlockDirection GetCurrentDirection()
    {
        int angle = Mathf.RoundToInt(transform.eulerAngles.z) % 360;
        if (angle < 0) angle += 360;

        switch (angle)
        {
            case 270: return BlockDirection.Left;
            case 180: return BlockDirection.Up;
            case 90: return BlockDirection.Right;
            default: return BlockDirection.Down;    // 기본 아래
        }
    }

    public PassengerType GetPassengerType()
    {
        return blockData.passengerType;
    }

    // 강혜원 작성, 외부에서 흔들림 호출할 수 있는 함수
    public void PlayShake()
    {
        if (spriteRenderer == null) return;

        StopShake();
        shakeOriginLocalPos = spriteRenderer.transform.localPosition;
        shakeCoroutine = StartCoroutine(ShakeRoutine());
    }

    // 강혜원 작성, 흔들림을 즉시 멈추고 원래 위치로 복구
    public void StopShake()
    {
        if (shakeCoroutine == null) return;

        StopCoroutine(shakeCoroutine);
        shakeCoroutine = null;
        spriteRenderer.transform.localPosition = shakeOriginLocalPos;
    }

    // 강혜원 작성, 흔들림 구현
    private IEnumerator ShakeRoutine()
    {
        Transform target = spriteRenderer.transform;
        Vector3 originPos = target.position;
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            float t = elapsed / shakeDuration;
            // 점점 약해지는 좌우 흔들림
            float offset = Mathf.Sin(t * shakeCount * 2f * Mathf.PI) * shakeStrength * (1f - t);
            target.position = originPos + Vector3.right * offset;

            elapsed += Time.deltaTime;
            yield return null;
        }

        target.localPosition = shakeOriginLocalPos;
        shakeCoroutine = null;
    }

    // 강혜원 작성, 블록이 비활성화되거나 파괴될 때 흔들림을 멈추고 위치 복구
    private void OnDisable()
    {
        StopShake();
    }
}
