using UnityEngine;
using UnityEngine.SceneManagement;

public class CatController : MonoBehaviour
{
    public Transform playerTarget; // 플레이어 위치 참고용
    public float speed = 12f;       // 쌩 지나가야 하므로 속도를 조금 높여주세요!

    private bool isChasing = false;
    private Vector3 moveDirection;  // 돌진할 방향 벡터

    void Update()
    {
        // 추적(돌진) 신호가 들어왔다면 계산된 방향으로 계속 직진!
        if (isChasing)
        {
            transform.position += moveDirection * speed * Time.deltaTime;
        }
    }

    // 트리거 영역에 들어왔을 때 실행될 함수
    public void StartChasing()
    {
        if (playerTarget != null && !isChasing)
        {
            // 발동되는 '그 순간' 플레이어가 있는 방향을 계산해서 저장합니다.
            moveDirection = (playerTarget.position - transform.position).normalized;

            // 만약 X축으로만 평평하게 쌩 지나가게 하고 싶다면 아래 주석을 해제하세요.
            // moveDirection.y = 0; 
            // moveDirection.Normalize();

            isChasing = true;
        }
    }

    // ──────────────────────────────────────────
    // 💀 스쳐 지나가면서 닿으면 게임 오버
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