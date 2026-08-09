using System.Collections;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("👟 이동 및 점프 수치")]
    public float walkSpeed = 3f;   // 걷기 속도
    public float runSpeed = 6f;    // 뛰기 속도
    public float jumpForce = 5f;   // 점프력

    [Header("💨 살짝 대쉬 세팅")]
    public float dashSpeed = 12f;          // 대쉬 속도 (순간적으로 빠른 속도)
    public float dashDuration = 0.12f;      // 대쉬 지속 시간 (0.12초 = 진짜 살짝 툭 나감)
    public float dashCooldown = 0.4f;       // 대쉬 연속 사용 방지 쿨타임
    public float doubleTapTimeLimit = 0.25f; // 두 번 연타 인정 시간 (0.25초 이내 연타)

    private float lastTapTimeLeft = 0f;
    private float lastTapTimeRight = 0f;
    private float dashTimer = 0f;
    private float cooldownTimer = 0f;
    private bool isDashing = false;
    private float dashDirection = 0f;

    [Header("🧗 절벽 매달리기 (Ledge Grab) 세팅")]
    public LayerMask wallLayer;             // 감지할 벽/지면 레이어
    public float wallCheckDistance = 0.5f;  // 감지 레이저 거리
    public Vector2 wallRayOffset = new Vector2(0f, 0.2f);  // 가슴 높이 레이저 위치
    public Vector2 ledgeRayOffset = new Vector2(0f, 0.8f); // 머리 위 레이저 위치

    private bool isLedgeGrabbing = false;   // 매달린 상태 플래그
    private Vector2 ledgeClimbTargetPos;   // 올라탈 목표 위치
    private float originalGravity;          // 원래 중력 저장용

    [Header("🔊 사운드 세팅")]
    public AudioSource audioSource;
    public AudioClip jumpSound;     // 점프 소리
    public AudioClip landSound;     // 착지 소리
    public AudioClip walkSound;     // 발소리
    public AudioClip dashSound;
    public float walkSoundInterval = 0.3f;

    private float walkSoundTimer = 0f;

    // 컴포넌트 참조
    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer spriteRenderer;

    // 상태 플래그
    private bool isGrounded;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (rb != null)
        {
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            originalGravity = rb.gravityScale; // 중력 값 저장
        }
    }

    void Update()
    {
        // ----------------------------------------------------
        // 🧗 절벽 매달리기 상태 처리
        // ----------------------------------------------------
        if (isLedgeGrabbing)
        {
            rb.linearVelocity = Vector2.zero; // 공중에 고정

            // W / 위쪽 화살표 / 점프 키 누르면 올라타기
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetButtonDown("Jump"))
            {
                ClimbUpLedge();
            }
            // S / 아래쪽 화살표 누르면 손놓고 떨어지기
            else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            {
                DropFromLedge();
            }

            return; // 매달린 상태에서는 일반 이동 로직 건너뀀
        }

        // ----------------------------------------------------
        // 0. 대쉬 상태 및 쿨타임 연산
        // ----------------------------------------------------
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        // 현재 대쉬 진행 중일 때
        if (isDashing)
        {
            dashTimer -= Time.deltaTime;

            // 순간 대쉬 이동 (Y축은 유지)
            rb.linearVelocity = new Vector2(dashDirection * dashSpeed, rb.linearVelocity.y);

            if (dashTimer <= 0f)
            {
                isDashing = false; // 대쉬 종료
                cooldownTimer = dashCooldown; // 쿨타임 시작
            }

            return; // 대쉬 중에는 아래의 일반 이동/입력 로직을 씹고 빠져나감
        }

        // ----------------------------------------------------
        // 1. 방향키 두 번 연타 감지 (대쉬 발동)
        // ----------------------------------------------------
        if (cooldownTimer <= 0f)
        {
            // 오른쪽 연타 (D 또는 오른쪽 화살표)
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                if (Time.time - lastTapTimeRight < doubleTapTimeLimit)
                {
                    StartDash(1f);
                }
                lastTapTimeRight = Time.time;
            }
            // 왼쪽 연타 (A 또는 왼쪽 화살표)
            else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                if (Time.time - lastTapTimeLeft < doubleTapTimeLimit)
                {
                    StartDash(-1f);
                }
                lastTapTimeLeft = Time.time;
            }
        }

        // ----------------------------------------------------
        // 2. 일반 좌우 이동 입력
        // ----------------------------------------------------
        float moveInput = Input.GetAxisRaw("Horizontal");
        bool hasInput = Mathf.Abs(moveInput) > 0.1f;
        bool shiftPressed = Input.GetKey(KeyCode.LeftShift);

        bool isRunning = hasInput && !shiftPressed; // 👟 걷기
        bool isMoving = hasInput && shiftPressed;   // 🏃 뛰기

        float currentSpeed = isMoving ? runSpeed : (isRunning ? walkSpeed : 0f);

        // ----------------------------------------------------
        // 3. 방향 반전 (Flip)
        // ----------------------------------------------------
        if (moveInput > 0) spriteRenderer.flipX = false;
        else if (moveInput < 0) spriteRenderer.flipX = true;

        // ----------------------------------------------------
        // 4. 물리 이동
        // ----------------------------------------------------
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(moveInput * currentSpeed, rb.linearVelocity.y);
        }

        // ----------------------------------------------------
        // 5. 점프 입력
        // ----------------------------------------------------
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            ExecuteJump();
        }

        // ----------------------------------------------------
        // 🧗 절벽 감지 체크 (공중에 떠 있고 하강 중일 때)
        // ----------------------------------------------------
        if (!isGrounded && rb.linearVelocity.y <= 0.1f)
        {
            CheckForLedge();
        }

        // ----------------------------------------------------
        // 6. 발소리 재생
        // ----------------------------------------------------
        if (isGrounded && hasInput)
        {
            float currentInterval = isMoving ? walkSoundInterval * 0.6f : walkSoundInterval;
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
        // 7. 애니메이터 업데이트
        // ----------------------------------------------------
        if (anim != null)
        {
            anim.SetBool("isRunning", isRunning);
            anim.SetBool("isMoving", isMoving);
            anim.SetBool("isGrounded", isGrounded);
            anim.SetBool("isLedgeGrabbing", isLedgeGrabbing); // 🧗 매달리기 Bool 전달
        }
    }

    // ----------------------------------------------------
    // 🧗 절벽 감지 및 매달리기/올라타기 로직
    // ----------------------------------------------------
    private void CheckForLedge()
    {
        float lookDir = spriteRenderer.flipX ? -1f : 1f;
        Vector2 rayDirection = new Vector2(lookDir, 0f);

        Vector2 wallRayOrigin = (Vector2)transform.position + new Vector2(wallRayOffset.x * lookDir, wallRayOffset.y);
        Vector2 ledgeRayOrigin = (Vector2)transform.position + new Vector2(ledgeRayOffset.x * lookDir, ledgeRayOffset.y);

        RaycastHit2D wallHit = Physics2D.Raycast(wallRayOrigin, rayDirection, wallCheckDistance, wallLayer);
        RaycastHit2D ledgeHit = Physics2D.Raycast(ledgeRayOrigin, rayDirection, wallCheckDistance, wallLayer);

        // 가슴은 벽에 닿고 머리 위는 비어있을 때 (모서리 감지)
        if (wallHit && !ledgeHit)
        {
            isLedgeGrabbing = true;
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;

            // 올라탈 목표 위치 계산
            ledgeClimbTargetPos = wallHit.point + new Vector2(lookDir * 0.5f, 1.2f);
        }
    }

    private void ClimbUpLedge()
    {
        isLedgeGrabbing = false;
        rb.gravityScale = originalGravity;
        transform.position = ledgeClimbTargetPos;
    }

    private void DropFromLedge()
    {
        isLedgeGrabbing = false;
        rb.gravityScale = originalGravity;
    }

    // ----------------------------------------------------
    // 대쉬 시작 메서드
    // ----------------------------------------------------
    private void StartDash(float dir)
    {
        isDashing = true;
        dashTimer = dashDuration;
        dashDirection = dir;

        // 스프라이트 방향도 대쉬 방향에 맞게 즉시 전환
        spriteRenderer.flipX = (dir < 0);

        if (anim != null)
        {
            anim.SetTrigger("doDash"); // 애니메이터에 doDash 트리거 연결 가능!
        }

        if (audioSource != null && dashSound != null)
        {
            audioSource.PlayOneShot(dashSound);
        }
    }

    // 점프 로직
    private void ExecuteJump()
    {
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }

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

    // 지면 충돌 감지 (벽 비빔 버그 예방 조건 추가)
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("Pushable") || collision.gameObject.name.Contains("Cube") || collision.gameObject.name.Contains("Circle"))
        {
            // 💡 닿은 곳이 옆면(벽)이 아니라 '발 밑 바닥'일 때만 isGrounded = true
            foreach (ContactPoint2D contact in collision.contacts)
            {
                if (contact.normal.y > 0.5f)
                {
                    if (!isGrounded && audioSource != null && landSound != null)
                    {
                        audioSource.PlayOneShot(landSound);
                    }

                    isGrounded = true;

                    if (anim != null)
                    {
                        anim.SetBool("isGrounded", true);
                    }
                    break;
                }
            }
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("Pushable") || collision.gameObject.name.Contains("Cube") || collision.gameObject.name.Contains("Circle"))
        {
            // 💡 실제 점프/낙하 이동(Y축 속도 존재)으로 바닥에서 떠날 때만 isGrounded = false
            if (rb != null && rb.linearVelocity.y != 0)
            {
                isGrounded = false;

                if (anim != null)
                {
                    anim.SetBool("isGrounded", false);
                }
            }
        }
    }

    // 🔍 씬 뷰 시각화 (디버그)
    private void OnDrawGizmosSelected()
    {
        float lookDir = (spriteRenderer != null && spriteRenderer.flipX) ? -1f : 1f;
        Vector3 rayDirection = new Vector3(lookDir * wallCheckDistance, 0f, 0f);

        Vector3 wallPos = transform.position + new Vector3(wallRayOffset.x * lookDir, wallRayOffset.y, 0f);
        Vector3 ledgePos = transform.position + new Vector3(ledgeRayOffset.x * lookDir, ledgeRayOffset.y, 0f);

        Gizmos.color = Color.red;
        Gizmos.DrawRay(wallPos, rayDirection);
        Gizmos.color = Color.green;
        Gizmos.DrawRay(ledgePos, rayDirection);
    }
}