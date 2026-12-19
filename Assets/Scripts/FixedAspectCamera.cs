// 강혜원 작성
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class FixedAspectCamera : MonoBehaviour
{
    // 유지할 화면 비율
    private const float TargetAspect = 16f / 9f;

    private Camera cam;

    // 해상도가 바뀌었는지 비교하기 위한 이전 화면 크기
    private int lastWidth;
    private int lastHeight;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        CreateBlackCamera();
        UpdateViewport();
    }

    private void Update()
    {
        // 창 크기나 해상도가 바뀐 경우에만 다시 계산
        if (Screen.width != lastWidth || Screen.height != lastHeight)
            UpdateViewport();
    }

    // 화면 비율에 맞춰 카메라가 그릴 16:9 영역을 계산
    private void UpdateViewport()
    {
        lastWidth = Screen.width;
        lastHeight = Screen.height;
        if (lastWidth <= 0 || lastHeight <= 0) return;

        float scale = (float)lastWidth / lastHeight / TargetAspect;

        if (scale >= 1f)
        {
            // 화면이 16:9보다 넓음 -> 좌우 여백
            float width = 1f / scale;
            cam.rect = new Rect((1f - width) / 2f, 0f, width, 1f);
        }
        else
        {
            // 화면이 16:9보다 좁음 -> 위아래 여백
            cam.rect = new Rect(0f, (1f - scale) / 2f, 1f, scale);
        }
    }

    // 메인 카메라보다 먼저 전체 화면을 검게 칠하는 카메라를 만들기
    private void CreateBlackCamera()
    {
        var blackCamera = new GameObject("Black Bar Camera").AddComponent<Camera>();
        blackCamera.depth = cam.depth - 1;
        blackCamera.clearFlags = CameraClearFlags.SolidColor;
        blackCamera.backgroundColor = Color.black;
        blackCamera.cullingMask = 0; // 오브젝트는 그리지 않음
    }
}