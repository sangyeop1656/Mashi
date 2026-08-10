using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;      // 따라갈 캐릭터 (마시멜로)
    public float smoothSpeed = 5f; // 카메라 추적 속도
    public Vector3 offset = new Vector3(0, 1f, -10f); // 카메라 깊이 및 높이 차이

    void Update()
    {
        // ESC 키를 누르면 게임 종료!
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Debug.Log("게임 종료!");
#if UNITY_EDITOR
            // 유니티 에디터 테스트 시에는 Play 모드 종료
            UnityEditor.EditorApplication.isPlaying = false;
#else
            // 빌드된 게임(.exe)에서는 프로그램 종료
            Application.Quit();
#endif
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        // 캐릭터 위치 + 기본 카메라 거리
        Vector3 desiredPosition = target.position + offset;

        // 부드럽게 이동 (Lerp)
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);

        transform.position = smoothedPosition;
    }
}