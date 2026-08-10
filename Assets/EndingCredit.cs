using System.Collections;
using UnityEngine;
using UnityEngine.UI;          // UI Image 사용
using UnityEngine.SceneManagement; // 씬 이동에 필수!
using TMPro;                   // TextMeshProUGUI 사용

public class EndingCredit : MonoBehaviour
{
    [Header("추적할 플레이어 설정")]
    public Transform player;            // 플레이어
    public RectTransform creditTextRect; // 크레딧 Text의 RectTransform
    public Vector3 textOffset = new Vector3(0, 100f, 0); // UI 좌표 오프셋

    [Header("페이드 요소 설정 (UI)")]
    public Image whiteFadeImage;        // EndingCanvas 안의 Image
    public TextMeshProUGUI creditText;  // EndingCanvas 안의 Text (TMP)

    [Header("엔딩 크레딧 문구 목록")]
    [TextArea(2, 5)]
    public string[] creditMessages = new string[] {
        "기획 / 개발 : 1인 제작",
        "아트 / 그래픽 : 나",
        "Special Thanks To : 시청해 주신 분들",
        "끝까지 해주셔서 감사합니다!"
    };

    [Header("시간 설정")]
    public float fadeDuration = 3f;      // 배경이 하얗게 변하고 BGM 꺼지는 시간
    public float timePerMessage = 2f;    // 각 문구가 유지되는 시간 (초)
    public float timeBeforeTitleLoad = 2f; // 마지막 크레딧 후 메인 타이틀로 넘어가기 전 대기 시간

    [Header("사운드 설정")]
    public AudioSource bgmAudioSource;  // 서서히 끌 BGM AudioSource

    [Header("이동할 씬 이름")]
    public string mainTitleSceneName = "MainTitle"; // 메인 타이틀 씬 이름

    private Camera mainCamera;
    private bool isEndingStarted = false;

    void Start()
    {
        mainCamera = Camera.main;

        // 씬 뷰에서 배치한 텍스트 오프셋 사용 (자동 위치 계산)
        if (player != null && creditTextRect != null && mainCamera != null)
        {
            Vector3 playerScreenPos = mainCamera.WorldToScreenPoint(player.position);
            textOffset = creditTextRect.position - playerScreenPos;
        }

        // 시작 시 화면 및 글자 투명하게 초기화
        if (whiteFadeImage != null)
        {
            Color c = whiteFadeImage.color;
            c.a = 0f;
            whiteFadeImage.color = c;
        }

        if (creditText != null)
        {
            Color c = creditText.color;
            c.a = 0f;
            creditText.color = c;
        }
    }

    void LateUpdate()
    {
        // 떨어지는 동안 플레이어의 위치를 계속 따라다님
        if (isEndingStarted && player != null && creditTextRect != null && mainCamera != null)
        {
            Vector3 screenPos = mainCamera.WorldToScreenPoint(player.position) + textOffset;
            creditTextRect.position = screenPos;
        }
    }

    public void StartEndingSequence()
    {
        if (!isEndingStarted)
        {
            StartCoroutine(EndingRoutine());
        }
    }

    private IEnumerator EndingRoutine()
    {
        isEndingStarted = true;
        float timer = 0f;

        Color imgColor = whiteFadeImage.color;
        Color txtColor = creditText.color;
        float startVolume = bgmAudioSource != null ? bgmAudioSource.volume : 0f;

        // 1. 화면이 서서히 하얗게 변하고 BGM이 서서히 꺼짐
        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            float progress = timer / fadeDuration;

            // 하얀 배경 알파값 0 -> 1
            imgColor.a = Mathf.Lerp(0f, 1f, progress);
            whiteFadeImage.color = imgColor;

            // BGM 볼륨 감소
            if (bgmAudioSource != null)
            {
                bgmAudioSource.volume = Mathf.Lerp(startVolume, 0f, progress);
            }

            yield return null;
        }

        // 배경 완전 하얗게, BGM 완전히 정지
        imgColor.a = 1f;
        whiteFadeImage.color = imgColor;

        if (bgmAudioSource != null)
        {
            bgmAudioSource.volume = 0f;
            bgmAudioSource.Stop();
        }

        // 2. 여러 크레딧 문구가 순차적으로 바뀌는 연출
        for (int i = 0; i < creditMessages.Length; i++)
        {
            // 문구 교체
            creditText.text = creditMessages[i];

            // 글자 Fade In (투명 -> 선명)
            timer = 0f;
            float textFadeSpeed = 0.5f;
            while (timer < textFadeSpeed)
            {
                timer += Time.deltaTime;
                txtColor.a = Mathf.Lerp(0f, 1f, timer / textFadeSpeed);
                creditText.color = txtColor;
                yield return null;
            }
            txtColor.a = 1f;
            creditText.color = txtColor;

            // 글씨 유지 시간 동안 대기
            yield return new WaitForSeconds(timePerMessage);

            // 마지막 문구가 아니라면 글자 Fade Out (선명 -> 투명)
            if (i < creditMessages.Length - 1)
            {
                timer = 0f;
                while (timer < textFadeSpeed)
                {
                    timer += Time.deltaTime;
                    txtColor.a = Mathf.Lerp(1f, 0f, timer / textFadeSpeed);
                    creditText.color = txtColor;
                    yield return null;
                }
                txtColor.a = 0f;
                creditText.color = txtColor;
            }
        }

        // 3. 모든 크레딧 연출 종료 후 잠시 대기했다가 메인 타이틀 씬으로 이동!
        yield return new WaitForSeconds(timeBeforeTitleLoad);
        SceneManager.LoadScene(mainTitleSceneName);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            StartEndingSequence();
        }
    }
}