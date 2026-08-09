using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
public class PlayerMovement : MonoBehaviour
{
    [Header("👟 이동 및 점프 수치")]
    public float walkSpeed = 3f;
    public float runSpeed = 6f;
    public float jumpForce = 5f;

    [Header("💨 살짝 대쉬 세팅")]
    public float dashSpeed = 12f;
    public float dashDuration = 0.12f;
    public float dashCooldown = 0.4f;
    public float doubleTapTimeLimit = 0.25f;

    private float lastTapTimeLeft = 0f;
    private float lastTapTimeRight = 0f;
    private float dashTimer = 0f;
    private float cooldownTimer = 0f;
    private bool isDashing = false;
    private float dashDirection = 0f;

    [Header("🧗 절벽 매달리기 (Ledge Grab) 세팅")]
    public LayerMask wallLayer;
    public float wallCheckDistance = 0.5f;
    public Vector2 wallRayOffset = new Vector2(0f, 0.2f);
    public Vector2 ledgeRayOffset = new Vector2(0f, 0.8f);

    private bool isLedgeGrabbing = false;
    private Vector2 ledgeClimbTargetPos;
    private float originalGravity;

    [Header("🔊 사운드 세팅")]
    public AudioSource audioSource;
    public AudioClip jumpSound;
    public AudioClip landSound;
    public AudioClip walkSound;
    public AudioClip dashSound;
    public float walkSoundInterval = 0.3f;

    private float walkSoundTimer = 0f;

    [Header("🧊 떨어지는 고드름 기믹")]
    public IceDropTrigger iceDropTrigger;

    // 컴포넌트 참조
    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer spriteRenderer;

    // 상태 플래그
    private bool isGrounded;

    // ⭐ 게임 시작 위치
    private Vector3 startPosition;

    void Start()
    {
        // 플레이어 최초 위치 저장
        startPosition = transform.position;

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
            originalGravity = rb.gravityScale;
        }
    }

    void Update()
    {
        // ----------------------------------------------------
        // 🧗 절벽 매달리기 상태
        // ----------------------------------------------------
        if (isLedgeGrabbing)
        {
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }

            if (
                Input.GetKeyDown(KeyCode.W)
                || Input.GetKeyDown(KeyCode.UpArrow)
                || Input.GetButtonDown("Jump")
            )
            {
                ClimbUpLedge();
            }

            else if (
                Input.GetKeyDown(KeyCode.S)
                || Input.GetKeyDown(KeyCode.DownArrow)
            )
            {
                DropFromLedge();
            }

            return;
        }

        // ----------------------------------------------------
        // 💨 대쉬 상태
        // ----------------------------------------------------
        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
        }

        if (isDashing)
        {
            dashTimer -= Time.deltaTime;

            if (rb != null)
            {
                rb.linearVelocity =
                    new Vector2(
                        dashDirection * dashSpeed,
                        rb.linearVelocity.y
                    );
            }

            if (dashTimer <= 0f)
            {
                isDashing = false;
                cooldownTimer = dashCooldown;
            }

            return;
        }

        // ----------------------------------------------------
        // 방향키 두 번 연타 감지
        // ----------------------------------------------------
        if (cooldownTimer <= 0f)
        {
            if (
                Input.GetKeyDown(KeyCode.D)
                || Input.GetKeyDown(KeyCode.RightArrow)
            )
            {
                if (
                    Time.time - lastTapTimeRight
                    < doubleTapTimeLimit
                )
                {
                    StartDash(1f);
                }

                lastTapTimeRight = Time.time;
            }

            else if (
                Input.GetKeyDown(KeyCode.A)
                || Input.GetKeyDown(KeyCode.LeftArrow)
            )
            {
                if (
                    Time.time - lastTapTimeLeft
                    < doubleTapTimeLimit
                )
                {
                    StartDash(-1f);
                }

                lastTapTimeLeft = Time.time;
            }
        }

        // ----------------------------------------------------
        // 일반 좌우 이동
        // ----------------------------------------------------
        float moveInput = Input.GetAxisRaw("Horizontal");

        bool hasInput =
            Mathf.Abs(moveInput) > 0.1f;

        bool shiftPressed =
            Input.GetKey(KeyCode.LeftShift);

        bool isRunning =
            hasInput && !shiftPressed;

        bool isMoving =
            hasInput && shiftPressed;

        float currentSpeed =
            isMoving
            ? runSpeed
            : (isRunning ? walkSpeed : 0f);

        // ----------------------------------------------------
        // 캐릭터 방향 반전
        // ----------------------------------------------------
        if (spriteRenderer != null)
        {
            if (moveInput > 0)
            {
                spriteRenderer.flipX = false;
            }
            else if (moveInput < 0)
            {
                spriteRenderer.flipX = true;
            }
        }

        // ----------------------------------------------------
        // 이동
        // ----------------------------------------------------
        if (rb != null)
        {
            rb.linearVelocity =
                new Vector2(
                    moveInput * currentSpeed,
                    rb.linearVelocity.y
                );
        }

        // ----------------------------------------------------
        // 점프
        // ----------------------------------------------------
        if (
            Input.GetButtonDown("Jump")
            && isGrounded
        )
        {
            ExecuteJump();
        }

        // ----------------------------------------------------
        // 절벽 감지
        // ----------------------------------------------------
        if (
            !isGrounded
            && rb != null
            && rb.linearVelocity.y <= 0.1f
        )
        {
            CheckForLedge();
        }

        // ----------------------------------------------------
        // 발소리
        // ----------------------------------------------------
        if (isGrounded && hasInput)
        {
            float currentInterval =
                isMoving
                ? walkSoundInterval * 0.6f
                : walkSoundInterval;

            walkSoundTimer -= Time.deltaTime;

            if (walkSoundTimer <= 0f)
            {
                if (
                    audioSource != null
                    && walkSound != null
                )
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
        // 애니메이터
        // ----------------------------------------------------
        if (anim != null)
        {
            anim.SetBool(
                "isRunning",
                isRunning
            );

            anim.SetBool(
                "isMoving",
                isMoving
            );

            anim.SetBool(
                "isGrounded",
                isGrounded
            );

            anim.SetBool(
                "isLedgeGrabbing",
                isLedgeGrabbing
            );
        }
    }

    // ----------------------------------------------------
    // 🧗 절벽 감지
    // ----------------------------------------------------
    private void CheckForLedge()
    {
        if (
            spriteRenderer == null
            || rb == null
        )
        {
            return;
        }

        float lookDir =
            spriteRenderer.flipX
            ? -1f
            : 1f;

        Vector2 rayDirection =
            new Vector2(lookDir, 0f);

        Vector2 wallRayOrigin =
            (Vector2)transform.position
            + new Vector2(
                wallRayOffset.x * lookDir,
                wallRayOffset.y
            );

        Vector2 ledgeRayOrigin =
            (Vector2)transform.position
            + new Vector2(
                ledgeRayOffset.x * lookDir,
                ledgeRayOffset.y
            );

        RaycastHit2D wallHit =
            Physics2D.Raycast(
                wallRayOrigin,
                rayDirection,
                wallCheckDistance,
                wallLayer
            );

        RaycastHit2D ledgeHit =
            Physics2D.Raycast(
                ledgeRayOrigin,
                rayDirection,
                wallCheckDistance,
                wallLayer
            );

        if (wallHit && !ledgeHit)
        {
            isLedgeGrabbing = true;

            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;

            ledgeClimbTargetPos =
                wallHit.point
                + new Vector2(
                    lookDir * 0.5f,
                    1.2f
                );
        }
    }

    // ----------------------------------------------------
    // 절벽 올라가기
    // ----------------------------------------------------
    private void ClimbUpLedge()
    {
        isLedgeGrabbing = false;

        if (rb != null)
        {
            rb.gravityScale = originalGravity;
        }

        transform.position =
            ledgeClimbTargetPos;
    }

    // ----------------------------------------------------
    // 절벽에서 떨어지기
    // ----------------------------------------------------
    private void DropFromLedge()
    {
        isLedgeGrabbing = false;

        if (rb != null)
        {
            rb.gravityScale =
                originalGravity;
        }
    }

    // ----------------------------------------------------
    // 💨 대쉬
    // ----------------------------------------------------
    private void StartDash(float dir)
    {
        isDashing = true;
        dashTimer = dashDuration;
        dashDirection = dir;

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX =
                dir < 0;
        }

        if (anim != null)
        {
            anim.SetTrigger("doDash");
        }

        if (
            audioSource != null
            && dashSound != null
        )
        {
            audioSource.PlayOneShot(
                dashSound
            );
        }
    }

    // ----------------------------------------------------
    // 점프
    // ----------------------------------------------------
    private void ExecuteJump()
    {
        if (rb != null)
        {
            rb.linearVelocity =
                new Vector2(
                    rb.linearVelocity.x,
                    jumpForce
                );
        }

        isGrounded = false;

        if (anim != null)
        {
            anim.SetBool(
                "isGrounded",
                false
            );

            anim.SetTrigger(
                "doJump"
            );
        }

        if (
            audioSource != null
            && jumpSound != null
        )
        {
            audioSource.PlayOneShot(
                jumpSound
            );
        }
    }

    // ----------------------------------------------------
    // 지면 충돌
    // ----------------------------------------------------
    private void OnCollisionEnter2D(
        Collision2D collision
    )
    {
        if (
            collision.gameObject.CompareTag("Ground")
            || collision.gameObject.CompareTag("Pushable")
            || collision.gameObject.name.Contains("Cube")
            || collision.gameObject.name.Contains("Circle")
        )
        {
            foreach (
                ContactPoint2D contact
                in collision.contacts
            )
            {
                if (
                    contact.normal.y > 0.5f
                )
                {
                    if (
                        !isGrounded
                        && audioSource != null
                        && landSound != null
                    )
                    {
                        audioSource.PlayOneShot(
                            landSound
                        );
                    }

                    isGrounded = true;

                    if (anim != null)
                    {
                        anim.SetBool(
                            "isGrounded",
                            true
                        );
                    }

                    break;
                }
            }
        }
    }

    // ----------------------------------------------------
    // 지면에서 떨어짐
    // ----------------------------------------------------
    private void OnCollisionExit2D(
        Collision2D collision
    )
    {
        if (
            collision.gameObject.CompareTag("Ground")
            || collision.gameObject.CompareTag("Pushable")
            || collision.gameObject.name.Contains("Cube")
            || collision.gameObject.name.Contains("Circle")
        )
        {
            if (
                rb != null
                && rb.linearVelocity.y != 0
            )
            {
                isGrounded = false;

                if (anim != null)
                {
                    anim.SetBool(
                        "isGrounded",
                        false
                    );
                }
            }
        }
    }

    // ----------------------------------------------------
    // ☠️ Hazard 충돌
    // ----------------------------------------------------
    private void OnTriggerEnter2D(
        Collider2D collision
    )
    {
        if (
            collision.CompareTag("Hazard")
        )
        {
            GameOver();
        }
    }

    // ----------------------------------------------------
    // ☠️ 게임오버 / 구간 리셋
    // ----------------------------------------------------
  private void GameOver()
{
    Debug.Log("Game Over!");

    // 현재 맵을 처음 상태로 다시 시작
    SceneManager.LoadScene(
        SceneManager.GetActiveScene().buildIndex
    );
}

    // ----------------------------------------------------
    // 🔍 Scene View 디버그
    // ----------------------------------------------------
    private void OnDrawGizmosSelected()
    {
        float lookDir =
            (
                spriteRenderer != null
                && spriteRenderer.flipX
            )
            ? -1f
            : 1f;

        Vector3 rayDirection =
            new Vector3(
                lookDir
                * wallCheckDistance,
                0f,
                0f
            );

        Vector3 wallPos =
            transform.position
            + new Vector3(
                wallRayOffset.x
                * lookDir,
                wallRayOffset.y,
                0f
            );

        Vector3 ledgePos =
            transform.position
            + new Vector3(
                ledgeRayOffset.x
                * lookDir,
                ledgeRayOffset.y,
                0f
            );

        Gizmos.color = Color.red;

        Gizmos.DrawRay(
            wallPos,
            rayDirection
        );

        Gizmos.color = Color.green;

        Gizmos.DrawRay(
            ledgePos,
            rayDirection
        );
    }
}