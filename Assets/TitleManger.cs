using UnityEngine;
using UnityEngine.SceneManagement; // 씬 이동에 필요

public class TitleManager : MonoBehaviour
{
    // [PLAY] 버튼을 눌렀을 때 호출할 함수
    public void GameStart()
    {
        Debug.Log("게임 시작!");
        // 프로젝트 뷰의 Scenes 폴더에 있는 인게임 씬 이름("SampleScene")으로 이동
        SceneManager.LoadScene("SampleScene");
    }

    // [EXIT] 버튼을 눌렀을 때 호출할 함수
    public void GameExit()
    {
        Debug.Log("게임 종료!");

#if UNITY_EDITOR
        // 유니티 에디터에서 실행 중일 때는 플레이 모드 종료
        UnityEditor.EditorApplication.isPlaying = false;
#else
            // 실제 빌드된 게임(exe 등)에서는 게임 프로그램 종료
            Application.Quit();
#endif
    }
}