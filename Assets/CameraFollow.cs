using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;      // 따라갈 캐릭터 (마시멜로)
    public float smoothSpeed = 5f; // 카메라 추적 속도
    public Vector3 offset = new Vector3(0, 1f, -10f); // 카메라 깊이 및 높이 차이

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
