using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// SpriteRenderer 컴포넌트가 필수적으로 필요하다고 명시 (실수 방지)
[RequireComponent(typeof(SpriteRenderer))]
public class MouseBoss : MonoBehaviour
{
    [Header("사운드 설정")]
    public AudioSource bgmAudioSource; // 켜두었던 BGM AudioSource

    [Header("대기 및 이동 설정")]
    public float waitTime = 5f;         // 대기 시간 (5초 추천)
    public float flySpeed = 50f;        // 날아가는 속도 (엄청 빠르게 50 이상 권장)

    private bool isFlying = false;
    private SpriteRenderer spriteRenderer;

    void Awake()
    {
        // 내 오브젝트에 있는 SpriteRenderer 컴포넌트를 미리 가져옴
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        // 날아가는 상태가 되면 왼쪽(-X) 방향으로 날아감 (Space.Self 사용 시 뒤집힌 상태 기준이 될 수 있으므로 World 기준)
        if (isFlying)
        {
            transform.Translate(Vector3.left * flySpeed * Time.deltaTime, Space.World);
        }
    }

    // ──────────────────────────────────────────
    // 🎬 트리거 발동 시 호출할 함수
    // ──────────────────────────────────────────
    public void StartMouseAttack()
    {
        // 코루틴 시작
        StartCoroutine(MouseAttackRoutine());
    }

    private IEnumerator MouseAttackRoutine()
    {
        // 1. 모든 BGM/소리 끄기
        StopAllBGM();

        // 2. 지정된 시간 동안 대기
        yield return new WaitForSeconds(waitTime);

        // ──────────────────────────────────────────────────────────
        // 3. 5초 뒤 -> 피봇은 고정하고 이미지방향만 뒤집기!
        // ──────────────────────────────────────────────────────────
        // transform.localScale 대신 spriteRenderer.flipX를 사용합니다.
        // 쥐 원본 이미지가 왼쪽을 바라보고 있다면 true, 오른쪽이라면 false로 설정해 보세요.
        spriteRenderer.flipX = true; // 왼쪽 방향을 바라보게 뒤집음 (원본 방향에 따라 false로 바꿀 수 있음)

        // 4. 날아가기 시작!
        isFlying = true;
    }

    // ──────────────────────────────────────────
    // 🔊 BGM 끄기 함수
    // ──────────────────────────────────────────
    private void StopAllBGM()
    {
        if (bgmAudioSource != null)
        {
            bgmAudioSource.Stop();
        }

        AudioSource[] allAudioSources = FindObjectsOfType<AudioSource>();
        foreach (AudioSource audio in allAudioSources)
        {
            audio.Stop();
        }
    }

    // ──────────────────────────────────────────
    // 💀 플레이어 충돌 시 게임 오버
    // ──────────────────────────────────────────
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            GameOver();
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            GameOver();
        }
    }

    private void GameOver()
    {
        Debug.Log("Game Over!");
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}