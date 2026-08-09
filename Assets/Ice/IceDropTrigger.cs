using UnityEngine;

public class IceDropTrigger : MonoBehaviour
{
    [Header("🧊 떨어질 고드름")]
    public Rigidbody2D fallingIce;

    [Header("👤 플레이어")]
    public Transform player;

    [Header("📍 떨어지는 X 위치")]
    public float triggerX = 21f;

    [Header("⬇️ 떨어지는 속도")]
    public float fallGravity = 3f;

    private bool hasDropped = false;

    private Vector3 iceStartPosition;
    private Quaternion iceStartRotation;

    void Start()
    {
        if (fallingIce != null)
        {
            // 고드름의 처음 위치 저장
            iceStartPosition = fallingIce.transform.position;
            iceStartRotation = fallingIce.transform.rotation;

            // 처음에는 떨어지지 않도록 설정
            fallingIce.bodyType = RigidbodyType2D.Kinematic;
            fallingIce.gravityScale = 0f;
            fallingIce.linearVelocity = Vector2.zero;
            fallingIce.angularVelocity = 0f;
        }
    }

    void Update()
    {
        if (player == null || fallingIce == null)
        {
            return;
        }

        // 이미 이번 시도에서 떨어졌다면 실행하지 않음
        if (hasDropped)
        {
            return;
        }

        // ⭐ 플레이어 X 좌표가 21 이상이 되면 고드름 낙하
        if (player.position.x >= triggerX)
        {
            DropIce();
        }
    }

    private void DropIce()
    {
        hasDropped = true;

        fallingIce.bodyType = RigidbodyType2D.Dynamic;
        fallingIce.gravityScale = fallGravity;

        fallingIce.linearVelocity = Vector2.zero;
        fallingIce.angularVelocity = 0f;

        Debug.Log("고드름 낙하!");
    }

    // 플레이어 사망 시 고드름 초기화
  public void ResetTrap()
{
    if (fallingIce == null)
    {
        return;
    }

    // 움직임 정지
    fallingIce.linearVelocity = Vector2.zero;
    fallingIce.angularVelocity = 0f;

    // 다시 천장에 고정
    fallingIce.bodyType = RigidbodyType2D.Kinematic;
    fallingIce.gravityScale = 0f;

    // 처음 위치로 복귀
    fallingIce.transform.position = iceStartPosition;
    fallingIce.transform.rotation = iceStartRotation;

    // 다시 X=21에서 떨어질 수 있도록 초기화
    hasDropped = false;

    Debug.Log("고드름 리셋!");
}
}