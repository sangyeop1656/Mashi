using System.Collections;
using UnityEngine;

public class RepeatingIceDrop : MonoBehaviour
{
    [Header("떨어지는 간격")]
    public float dropInterval = 2f;

    [Header("떨어지는 중력")]
    public float fallGravity = 3f;

    [Header("얼음이 다시 돌아오는 시간")]
    public float resetTime = 1.5f;

    private Rigidbody2D rb;

    private Vector3 startPosition;
    private Quaternion startRotation;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        // 처음 위치 저장
        startPosition = transform.position;
        startRotation = transform.rotation;

        // 처음에는 고정
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        StartCoroutine(DropLoop());
    }

    IEnumerator DropLoop()
    {
        while (true)
        {
            // 2초 기다림
            yield return new WaitForSeconds(dropInterval);

            // 떨어뜨리기
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = fallGravity;

            // 일정 시간 동안 낙하
            yield return new WaitForSeconds(resetTime);

            // 움직임 정지
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;

            // 다시 고정
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            // 천장 원래 위치로 복귀
            transform.position = startPosition;
            transform.rotation = startRotation;
        }
    }
}