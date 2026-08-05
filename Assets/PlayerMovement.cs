using System.Collections;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("이동 및 점프 수치")]
    public float walkSpeed = 3f;   // 👟 걷기 속도
    public float runSpeed = 6f;    // 🏃 뛰기 속도
    public float crouchSpeed = 2f; // 앉았을 때 이동 속도
    public float jumpForce = 5f;   // 점프력

    [Header("🧗 벽 타기 & 벽 점프")]
    public Transform wallCheck;             // 벽 감지 위치
    public LayerMask wallLayer;             // 벽 레이어
    public float wallSlideSpeed = 2f;       // 벽타고 스으윽 내려오는 속도
    public Vector2 wallJumpForce = new Vector2(6f, 8f); // 벽점프 대각선 힘 (X, Y)

    [Header("🧗‍♂️ 사다리")]
    public float climbSpeed = 3f;
    public LayerMask ladderLayer;

    [Header("📦 사물 밀기")]
    public Transform pushCheck;             // 상자 감지 위치
    public LayerMask pushableLayer;         // 밀 수 있는 상자 레이어

    [Header("🎯 던지기 (포물선)")]
    public GameObject throwablePrefab;     // 던질 물체 프리팹
    public Transform throwPoint;           // 던지는 손 위치
    public Vector2 throwForce = new Vector2(6f, 5f); // 던지는 포물선 힘 (X, Y)

    [Header("🔊 사운드 세팅")]
    public AudioSource audioSource;
    public AudioClip jumpSound;     // 점프 소리 (.wav, .mp3)
    public AudioClip landSound;     // 착지 소리 (.wav, .mp3)
    public AudioClip walkSound;     // 👟 걷기 소리 (.wav, .mp3)
    public float walkSoundInterval = 0.3f; // 걷기 소리 재생 간격

    private float walkSoundTimer = 0f;

    // 컴포넌트 참조
    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer spriteRenderer;
    private BoxCollider2D boxCollider;

    // 상태 플래그
    private bool isGrounded;
    private bool isCrouching;
    private bool isTouchingWall;
    private bool isWallSliding;
    private bool isLadder;
    private bool isClimbing;
    private bool isPushing;
    private bool isHurt;

    private Vector2 originalColliderSize;
    private Vector2 originalColliderOffset;
    private float originalGravity;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        boxCollider = GetComponent<BoxCollider2D>();

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (boxCollider != null)
        {
            originalColliderSize = boxCollider.size;
            originalColliderOffset = boxCollider.offset;
        }

        if (rb != null)
        {
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            originalGravity = rb.gravityScale; // 기본 중력값 기억
        }
    }

    void Update()
    {
        if (isHurt) return; // 피격 중에는 제어 불가능

        // A, D 또는 좌우 화살표 입력
        float moveInput = Input.GetAxisRaw("Horizontal");

        // S키 또는 아래 화살표(↓)를 누르면 앉기
        isCrouching = (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) && isGrounded;

        // Shift 키 누르고 있으면 '뛰기', 아니면 '걷기'
        bool isRunning = Input.GetKey(KeyCode.LeftShift) && Mathf.Abs(moveInput) > 0.1f;

        float currentSpeed = walkSpeed;
        if (isCrouching) currentSpeed = crouchSpeed;
        else if (isRunning) currentSpeed = runSpeed;

        // ----------------------------------------------------
        // 1. 벽 타기 (Wall Slide) 체크
        // ----------------------------------------------------
        if (wallCheck != null)
        {
            isTouchingWall = Physics2D.OverlapCircle(wallCheck.position, 0.2f, wallLayer);
        }

        if (isTouchingWall && !isGrounded && moveInput != 0)
        {
            isWallSliding = true;
        }
        else
        {
            isWallSliding = false;
        }

        // ----------------------------------------------------
        // 2. 물리 이동 연산
        // ----------------------------------------------------
        if (rb != null)
        {
            if (isClimbing)
            {
                // 사다리 타는 중
                float verticalInput = Input.GetAxisRaw("Vertical");
                rb.gravityScale = 0f;
                rb.linearVelocity = new Vector2(moveInput * walkSpeed, verticalInput * climbSpeed);
            }
            else if (isWallSliding)
            {
                // 벽 타고 스으윽 내려오기
                rb.gravityScale = originalGravity;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Clamp(rb.linearVelocity.y, -wallSlideSpeed, float.MaxValue));
            }
            else
            {
                // 일반 이동
                rb.gravityScale = originalGravity;
                rb.linearVelocity = new Vector2(moveInput * currentSpeed, rb.linearVelocity.y);
            }
        }

        // ----------------------------------------------------
        // 3. 사물 밀기 감지
        // ----------------------------------------------------
        if (pushCheck != null)
        {
            isPushing = Physics2D.OverlapCircle(pushCheck.position, 0.2f, pushableLayer) && isGrounded && Mathf.Abs(moveInput) > 0.1f;
        }

        // ----------------------------------------------------
        // 4. 점프 & 마리오식 벽 점프
        // ----------------------------------------------------
        if (Input.GetButtonDown("Jump") && !isCrouching)
        {
            if (isGrounded)
            {
                // 일반 점프
                ExecuteJump(new Vector2(rb.linearVelocity.x, jumpForce));
            }
            else if (isWallSliding)
            {
                // 마리오식 벽 점프 (벽 반대 대각선 방향으로 튀어나감)
                float jumpDir = spriteRenderer.flipX ? 1f : -1f;
                ExecuteJump(new Vector2(jumpDir * wallJumpForce.x, wallJumpForce.y));

                // 스프라이트 반전
                spriteRenderer.flipX = !spriteRenderer.flipX;
            }
        }

        // ----------------------------------------------------
        // 5. 던지기 (마우스 우클릭)
        // ----------------------------------------------------
        if (Input.GetMouseButtonDown(1))
        {
            ThrowItem();
        }

        // ----------------------------------------------------
        // 6. 히트박스(Collider) 조절 (앉기)
        // ----------------------------------------------------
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

        // ----------------------------------------------------
        // 7. 방향 반전 (Flip)
        // ----------------------------------------------------
        if (!isWallSliding)
        {
            if (moveInput > 0) spriteRenderer.flipX = false;
            else if (moveInput < 0) spriteRenderer.flipX = true;
        }

        // ----------------------------------------------------
        // 8. 🔊 걷기/뛰기 발소리 재생
        // ----------------------------------------------------
        if (isGrounded && Mathf.Abs(moveInput) > 0.1f && !isCrouching && !isClimbing)
        {
            // 뛰고 있을 때는 발소리 인터벌 단축
            float currentInterval = isRunning ? walkSoundInterval * 0.6f : walkSoundInterval;

            walkSoundTimer -= Time.deltaTime;
            if (walkSoundTimer <= 0f)
            {
                if (audioSource != null && walkSound != null)
                {
                    audioSource.PlayOneShot(walkSound);
                }
                walkSoundTimer = currentInterval;
            }
        }
        else
        {
            walkSoundTimer = 0f;
        }

        // ----------------------------------------------------
        // 9. 애니메이터 파라미터 업데이트
        // ----------------------------------------------------
        if (anim != null)
        {
            anim.SetFloat("Speed", Mathf.Abs(moveInput));
            anim.SetBool("isRunning", isRunning);
            anim.SetBool("isMoving", Mathf.Abs(moveInput) > 0.1f);
            anim.SetBool("isCrouching", isCrouching);
            anim.SetBool("isGrounded", isGrounded);
            anim.SetBool("isWallSliding", isWallSliding);
            anim.SetBool("isClimbing", isClimbing);
            anim.SetBool("isPushing", isPushing);
        }
    }

    // 점프 공통 로직
    private void ExecuteJump(Vector2 force)
    {
        rb.linearVelocity = force;
        isGrounded = false;

        if (anim != null)
        {
            anim.SetBool("isGrounded", false);
            anim.SetTrigger("doJump");
        }

        if (audioSource != null && jumpSound != null)
        {
            audioSource.PlayOneShot(jumpSound);
        }
    }

    // 🎯 던지기 메서드 (포물선 구현)
    private void ThrowItem()
    {
        if (anim != null) anim.SetTrigger("doThrow");

        if (throwablePrefab != null && throwPoint != null)
        {
            GameObject item = Instantiate(throwablePrefab, throwPoint.position, Quaternion.identity);
            Rigidbody2D itemRb = item.GetComponent<Rigidbody2D>();

            if (itemRb != null)
            {
                float facingDir = spriteRenderer.flipX ? -1f : 1f;
                Vector2 finalForce = new Vector2(throwForce.x * facingDir, throwForce.y);
                itemRb.AddForce(finalForce, ForceMode2D.Impulse);
            }
        }
    }

    // 💥 피격 메서드 (외부 몬스터/가시 등에 부딪쳤을 때 호출)
    public void TakeDamage(Vector2 knockbackForce)
    {
        if (isHurt) return;

        isHurt = true;
        if (anim != null) anim.SetTrigger("doHit");

        if (rb != null)
        {
            rb.linearVelocity = knockbackForce;
        }

        StartCoroutine(ResetHurt());
    }

    private IEnumerator ResetHurt()
    {
        yield return new WaitForSeconds(0.4f);
        isHurt = false;
    }

    // 🧗‍♂️ 사다리 감지 (Trigger)
    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.CompareTag("Ladder"))
        {
            isLadder = true;
            if (Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.1f)
            {
                isClimbing = true;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Ladder"))
        {
            isLadder = false;
            isClimbing = false;
            rb.gravityScale = originalGravity;
        }
    }

    // ⚡ 지면 충돌 감지
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.name.Contains("Cube"))
        {
            if (!isGrounded && audioSource != null && landSound != null)
            {
                audioSource.PlayOneShot(landSound);
            }

            isGrounded = true;

            if (anim != null)
            {
                anim.SetBool("isGrounded", true);
                anim.SetBool("isJumping", false);
            }
        }
    }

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