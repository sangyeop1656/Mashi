using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("이동 및 점프 수치")]
    public float moveSpeed = 5f;
    public float crouchSpeed = 2f; // 앉았을 때 이동 속도
    public float jumpForce = 5f;   // 점프력

    [Header("🔊 사운드 세팅")]
    public AudioSource audioSource;
    public AudioClip jumpSound;     // 점프 소리 (.wav, .mp3)
    public AudioClip landSound;     // 착지 소리 (.wav, .mp3)
    public AudioClip walkSound;     // 👟 걷기 소리 (.wav, .mp3)
    public float walkSoundInterval = 0.3f; // 걷기 소리 재생 간격 (0.3초마다 발소리 출력)

    private float walkSoundTimer = 0f;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer spriteRenderer;
    private BoxCollider2D boxCollider;

    private bool isGrounded;
    private bool isCrouching;

    private Vector2 originalColliderSize;
    private Vector2 originalColliderOffset;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        boxCollider = GetComponent<BoxCollider2D>();

        // AudioSource 컴포넌트 자동 가져오기
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        // 원래 충돌 박스 크기 기억하기
        if (boxCollider != null)
        {
            originalColliderSize = boxCollider.size;
            originalColliderOffset = boxCollider.offset;
        }

        // 회전 고정
        if (rb != null)
        {
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
    }

    void Update()
    {
        // S키 또는 아래 화살표(↓)를 누르면 앉기
        isCrouching = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);

        // A, D 또는 좌우 화살표 입력
        float moveInput = Input.GetAxisRaw("Horizontal");

        // 앉았을 때는 느리게 이동
        float currentSpeed = isCrouching ? crouchSpeed : moveSpeed;

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(moveInput * currentSpeed, rb.linearVelocity.y);
        }

        // 애니메이터 연동 (있을 경우)
        if (anim != null)
        {
            anim.SetBool("isMoving", Mathf.Abs(moveInput) > 0.1f);
            anim.SetBool("isCrouching", isCrouching);
            anim.SetBool("isGrounded", isGrounded);
        }

        // 앉았을 때 히트박스(Collider) 크기를 절반으로 줄여주기
        if (boxCollider != null)
        {
            if (isCrouching)
            {
                boxCollider.size = new Vector2(originalColliderSize.x, originalColliderSize.y * 0.5f);
                boxCollider.offset = new Vector2(originalColliderOffset.x, originalColliderOffset.y - (originalColliderSize.y * 0.25f));
            }
            else
            {
                boxCollider.size = originalColliderSize;
                boxCollider.offset = originalColliderOffset;
            }
        }

        // 좌우 방향 반전
        if (moveInput > 0) spriteRenderer.flipX = false;
        else if (moveInput < 0) spriteRenderer.flipX = true;

        // 🔊 걷기 소리 재생 (땅에 있고, 움직이고 있고, 앉아있지 않을 때 일정 간격으로 짝! 짝!)
        if (isGrounded && Mathf.Abs(moveInput) > 0.1f && !isCrouching)
        {
            walkSoundTimer -= Time.deltaTime;
            if (walkSoundTimer <= 0f)
            {
                if (audioSource != null && walkSound != null)
                {
                    audioSource.PlayOneShot(walkSound);
                }
                walkSoundTimer = walkSoundInterval;
            }
        }
        else
        {
            walkSoundTimer = 0f; // 멈추거나 공중에 떠있을 때는 발소리 타이머 초기화
        }

        // 점프 (스페이스바) - 앉아있을 때는 점프 불가능
        if (Input.GetButtonDown("Jump") && isGrounded && !isCrouching)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            isGrounded = false;

            if (anim != null)
            {
                anim.SetBool("isGrounded", false);
            }

            // 🔊 점프 소리 재생
            if (audioSource != null && jumpSound != null)
            {
                audioSource.PlayOneShot(jumpSound);
            }
        }
    }

    // ⚡ 지면에 충돌하는 순간 즉시 실행
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // 바닥 태그("Ground") 또는 이름에 "Cube"가 포함된 바닥인지 확인
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.name.Contains("Cube"))
        {
            // 공중에 있다가 땅에 닿는 순간 착지 소리 재생
            if (!isGrounded && audioSource != null && landSound != null)
            {
                audioSource.PlayOneShot(landSound);
            }

            // 착지 상태 적용
            isGrounded = true;

            // 애니메이션 파라미터 즉시 해제
            if (anim != null)
            {
                anim.SetBool("isGrounded", true);
                anim.SetBool("isJumping", false); // 혹시 점프 변수가 따로 있다면 강제 해제
            }
        }
    }

    // ⚡ 지면에서 발이 떨어지는 순간 즉시 실행
    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.name.Contains("Cube"))
        {
            isGrounded = false;

            if (anim != null)
            {
                anim.SetBool("isGrounded", false);
            }
        }
    }
}