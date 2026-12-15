using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    void Attach(ChiPage visible) // 새 씬의 연결 정보 준비
    {
        page = visible; // 현재 화면 보관
        page.Bind(); // 씬에 배치한 요소 등록
        loading = false; // 조작 재개
        hovered = hand = null; // 이전 화면 드래그 정리
        if (page.volume!=null) // 설정 화면 확인
        {
            page.volume.SetValueWithoutNotify(volume); // 저장한 음량 표시
        }
    }
    public void SetSound(float value) // 슬라이더 변경 처리
    {
        volume = value; // 음량 반영
        PlayerPrefs.SetFloat("chi.volume",value); // 설정 보관
        Ping(1); // 시험 재생
    }
    public void SelectAction(string command) // 하이라키의 클릭 이벤트 처리
    {
        if (loading || mode!=page.screen) // 전환 중 입력 검사
        {
            return; // 중복 클릭 방지
        }
        if (command.StartsWith("gear")) // 도감 선택 확인
        {
            int i = int.Parse(command.Substring(4)); // 무기 번호
            if (!Unlocked(i) && tokens>0) // 조각 보유량 확인
            {
                tokens--; // 해금 비용 지불
                unlocks |= 1<<i; // 영구 무기 추가
                SaveMeta(); // 해금 저장
            }
            return; // 도감 유지
        }
        switch (command) // 버튼 종류 확인
        {
            case "start": // 새 게임
            if (PlayerPrefs.HasKey(SaveKey)) // 기존 저장 검사
            {
                Open("confirm"); // 삭제 확인
            }
            else // 첫 플레이
            {
                NewRun(); // 시작
            }
            break; // 시작 처리 종료
            case "restart": // 새 게임 확정
            NewRun(); // 재도전
            break; // 초기화 종료
            case "resume": // 이어하기
            ResumeRun(); // 완료 상태 복구
            break; // 복원 종료
            case "quit": // 종료 선택
            Application.Quit(); // 플레이어 종료
            break; // 종료 요청 끝
            case "fullscreen": // 표시 방식 변경
            Screen.fullScreen = !Screen.fullScreen; // 창 모드 전환
            break; // 화면 변경 끝
            case "motion": // 배경 이동 선택
            motion = !motion; // 사용 여부 반전
            PlayerPrefs.SetInt("chi.motion",motion ? 1 : 0); // 설정 저장
            break; // 설정 종료
            case "back": // 이전 화면
            PlayerPrefs.Save(); // 환경설정 저장
            mode = back; // 이전 화면 복원
            break; // 복귀 처리 끝
            case "roll": // 뽑기
            Roll(); // 보석 사용
            break; // 추첨 종료
            case "q": // 첫 번째 기술
            Cast(0); // 회전 베기
            break; // 기술 처리 종료
            case "w": // 두 번째 기술
            Cast(1); // 빙결 사슬
            break; // 기술 처리 종료
            case "e": // 세 번째 기술
            Cast(2); // 수호 방벽
            break; // 기술 처리 종료
            default: // 화면 이동
            Open(command); // 지정한 화면 선택
            break; // 이동 처리 끝
        }
    }
    void LateUpdate() // 입력과 전투 직후 화면 동기화
    {
        if (loading || page==null) // 전환 여부
        {
            return; // 연결 대기
        }
        if (mode!=page.screen) // 다음 씬 요청 확인
        {
            loading = true; // 중복 이동 차단
            switch (mode) // 씬 이름 확인
            {
                case "title": // MainMenu 화면
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu"); // 저장된 씬 열기
                break; // 이동 종료
                case "play": // ForestBattle 화면
                UnityEngine.SceneManagement.SceneManager.LoadScene("ForestBattle"); // 저장된 씬 열기
                break; // 이동 종료
                case "options": // Settings 화면
                UnityEngine.SceneManagement.SceneManager.LoadScene("Settings"); // 저장된 씬 열기
                break; // 이동 종료
                case "collection": // Armory 화면
                UnityEngine.SceneManagement.SceneManager.LoadScene("Armory"); // 저장된 씬 열기
                break; // 이동 종료
                case "help": // HowToPlay 화면
                UnityEngine.SceneManagement.SceneManager.LoadScene("HowToPlay"); // 저장된 씬 열기
                break; // 이동 종료
                case "pause": // Pause 화면
                UnityEngine.SceneManagement.SceneManager.LoadScene("Pause"); // 저장된 씬 열기
                break; // 이동 종료
                case "credits": // Credits 화면
                UnityEngine.SceneManagement.SceneManager.LoadScene("Credits"); // 저장된 씬 열기
                break; // 이동 종료
                case "confirm": // NewGame 화면
                UnityEngine.SceneManagement.SceneManager.LoadScene("NewGame"); // 저장된 씬 열기
                break; // 이동 종료
                case "dead": // Defeat 화면
                UnityEngine.SceneManagement.SceneManager.LoadScene("Defeat"); // 저장된 씬 열기
                break; // 이동 종료
                case "win": // Victory 화면
                UnityEngine.SceneManagement.SceneManager.LoadScene("Victory"); // 저장된 씬 열기
                break; // 이동 종료
            }
            return; // 새 씬 연결 대기
        }
        Refresh(); // 이미 연결된 요소 갱신
    }
    void Refresh() // 현재 씬의 변경 사항 표시
    {
        bool battle = mode=="play"; // 전투 여부
        float time = battle ? travel : motion ? Time.unscaledTime*0.28f : 0; // 배경 이동 시각
        for (int i=0;i<2;i++) // 두 장의 반복 배경
        {
            page.Shift("castle"+i,-Round(time*13%1450)); // 먼 풍경
            page.Shift("ground"+i,-Round(time*154%1280)); // 가까운 지면
        }
        if (battle || mode=="title") // 주인공이 보이는 장면
        {
            bool attack = battle && swing>0; // 공격 동작 여부
            bool ready = battle && (Engaged || cleared); // 대치 중 기본 자세
            int frame = attack ? Clamp((int)((SwingTime-swing)*5/SwingTime),0,4) : ready ? 0 : (int)(time*(battle ? 12 : 32))%6; // 기본 자세와 달리기 및 공격
            page["hero"].image.uvRect = new Rect(frame/6f,ready ? 0 : 0.5f,1f/6,0.5f); // 현재 프레임만 표시
            page.Shift("hero",battle ? Round(HeroStep) : 0); // 공격 직후 원래 위치로 복귀
        }
        if (battle) // 전투 화면
        {
            BattleView(); // 전투와 제작 갱신
        }
        else if (mode=="title") // 시작 화면
        {
            bool canResume = PlayerPrefs.HasKey(SaveKey); // 저장 확인
            page["resume"].button.interactable = canResume; // 사용 가능 상태
            page.Label("resumeText",canResume ? "이어하기" : "이어하기   ·   저장 없음"); // 버튼 안내
        }
        else if (mode=="options") // 설정 화면
        {
            page.Label("volumeText","효과음   "+RoundToInt(volume*100)+"%"); // 음량 수치
            page.Label("fullscreenText",Screen.fullScreen ? "창 모드로 변경" : "전체 화면으로 변경"); // 화면 방식 표시
            page.Label("motionText","메뉴 애니메이션   "+(motion ? "켜짐" : "꺼짐")); // 배경 설정 표시
        }
        else if (mode=="collection") // 도감
        {
            page.Label("tokens","무기 도감    ·    왕관 조각 "+tokens+"개"); // 보유량 표시
            for (int i=0;i<20;i++) // 전체 무기 확인
            {
                bool active = Unlocked(i); // 획득 여부
                page.Label("gear"+i+"Text",gear[i].name+"\n"+(active ? "공격 "+gear[i].power : "잠김 · 1개")); // 무기 정보
                page["icon"+i].image.color = active ? Color.white : Color.gray; // 해금 색상
            }
        }
        else if (mode=="dead" || mode=="win") // 결과 화면
        {
            page.Label("result","처치  "+kills+" / 29      경과  "+(int)clock+"초      폐기  "+lost+"개"); // 진행 기록
        }
    }
}
