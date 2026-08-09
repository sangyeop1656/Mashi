using UnityEngine;

public class MouseTrigger : MonoBehaviour
{
    public MouseBoss mouseBoss; // 씬의 쥐 스크립트 연결

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (mouseBoss != null)
            {
                mouseBoss.StartMouseAttack(); // 쥐 공격 시작!
            }

            // 트리거가 한 번만 작동하도록 자신을 비활성화
            gameObject.SetActive(false);
        }
    }
}