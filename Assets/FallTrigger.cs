using UnityEngine;

public class CatTrigger : MonoBehaviour
{
    public CatController cat; // 씬에 있는 고양이 스크립트 연결

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 플레이어 태그를 가진 물체가 트리거에 들어오면
        if (other.CompareTag("Player"))
        {
            if (cat != null)
            {
                cat.StartChasing(); // 고양이 추적 시작!
            }
        }
    }
}