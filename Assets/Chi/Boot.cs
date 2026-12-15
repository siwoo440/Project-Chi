using System.Collections; // 순차 연출 기능
using UnityEngine; // 유니티 화면 제어
using UnityEngine.InputSystem; // 건너뛰기 입력
using UnityEngine.SceneManagement; // 메인 메뉴 전환

public sealed class Boot : MonoBehaviour // 첫 실행 로고 연출
{
    [SerializeField] Animation intro = null; // 배경과 로고의 등장 순서
    [SerializeField] CanvasGroup artwork = null; // 로고 전체 밝기
    [SerializeField] CanvasGroup curtain = null; // 메인 메뉴를 덮는 검은 화면
    [SerializeField, Min(0.1f)] float fadeOut = 0.55f; // 로고가 사라지는 시간
    [SerializeField, Min(0.1f)] float fadeIn = 0.35f; // 메뉴가 나타나는 시간

    void Awake() // 첫 화면 준비
    {
        intro.clip.SampleAnimation(intro.gameObject,0f); // 첫 프레임부터 검은 화면 표시
        DontDestroyOnLoad(gameObject); // 메뉴가 열릴 때까지 전환 화면 유지
    }

    static bool SkipPressed() // 건너뛰기 조작 확인
    {
        var keys = Keyboard.current; // 연결된 키보드
        return keys?.escapeKey.wasPressedThisFrame==true || // 나가기 키
               keys?.spaceKey.wasPressedThisFrame==true || // 스페이스 바
               keys?.enterKey.wasPressedThisFrame==true || // 확인 키
               Mouse.current?.leftButton.wasPressedThisFrame==true || // 마우스 왼쪽 버튼
               Gamepad.current?.startButton.wasPressedThisFrame==true; // 게임패드 시작 버튼
    }

    static IEnumerator Fade(CanvasGroup group,float duration) // 현재 화면을 부드럽게 숨기기
    {
        for (float t=0;t<duration;t+=Time.unscaledDeltaTime) // 게임 속도와 무관한 경과 시간
        {
            group.alpha = Mathf.SmoothStep(1f,0f,t/duration); // 양끝이 부드러운 밝기 변화
            yield return null; // 다음 화면 대기
        }
        group.alpha = 0f; // 완전한 투명 상태
    }

    IEnumerator Start() // 로고 표시와 메뉴 준비
    {
        bool capture = System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-chiCapture")>=0; // 문서용 촬영 여부
        if (capture) // 자동 촬영 준비
        {
            Application.runInBackground = true; // 숨긴 창에서도 연출 진행
        }
        var menu = SceneManager.LoadSceneAsync("MainMenu"); // 메인 메뉴 미리 읽기
        menu.allowSceneActivation = false; // 로고 종료까지 실제 전환 보류
        bool skip = Application.isBatchMode && !Application.isEditor; // 화면 없는 검사에서 연출 생략
        float elapsed = 0f; // 경과 시간
        int shots = 0; // 촬영한 단계 수
        while (!skip && elapsed<intro.clip.length) // 마지막 장면까지 표시
        {
            intro.clip.SampleAnimation(intro.gameObject,elapsed); // 편집한 등장 순서 반영
            if (capture && shots<2 && elapsed>=(shots==0 ? 1.45f : 3.45f)) // 등장 중간과 완성 화면 구분
            {
                yield return Chi.SaveScreen(GetComponent<Canvas>(),shots==0 ? "boot-reveal" : "boot"); // 실제 로고 화면 기록
                shots++; // 다음 장면 준비
            }
            yield return null; // 현재 단계 그리기
            elapsed += Mathf.Min(Time.unscaledDeltaTime,0.1f); // 시작 직후 긴 로딩 시간 제외
            skip = !capture && SkipPressed(); // 사용자 입력으로 남은 연출 생략
        }
        yield return Fade(artwork,skip ? 0.16f : fadeOut); // 검은 화면으로 전환
        menu.allowSceneActivation = true; // 메인 메뉴 활성화
        yield return menu; // 장면 전환 완료 대기
        yield return Fade(curtain,skip ? 0.18f : fadeIn); // 준비된 메뉴 공개
        Debug.Log(skip ? "CHI_BOOT_SKIPPED" : "CHI_BOOT_COMPLETE"); // 시작 연출 경로 기록
        Destroy(gameObject); // 전환용 캔버스 정리
    }
}
