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
        bookChanged = true; // 새 화면에서 도감 정보 갱신
        loading = false; // 조작 재개
        hovered = hand = null; // 이전 화면 드래그 정리
        page.ShowAutoRoll(autoRoll); // 메뉴 복귀 시 체크 상태 복원
        if (page.volume!=null) // 설정 화면 확인
        {
            page.volume.SetValueWithoutNotify(volume); // 기존 효과음
            if(page.songLevel!=null) page.songLevel.SetValueWithoutNotify(musicVolume); // 저장한 음량 표시
        }
    }
    public void SetSound(float value) // 슬라이더 변경 처리
    {
        volume = value; // 음량 반영
        PlayerPrefs.SetFloat(Key("chi.volume"),value); // 설정 보관
        if(!Testing) Ping(1); // 시험 재생
    }
    public void SelectAction(string command) // 하이라키의 클릭 이벤트 처리
    {
        if (loading || mode!=page.screen) // 전환 중 입력 검사
        {
            return; // 중복 클릭 방지
        }
        if(mode=="win" || mode=="dead") // 결과 표시 중
        {
            if(RatingAction(command)) return; // 결과 평가 우선
            if(command=="moreRecord"){detailsOpen=true; return;} // 세부 기록
            if(detailsOpen){if(command=="summary") detailsOpen=false; return;} // 요약 버튼
        }
        if(StudyAction(command)) return; // 실습 측정 창
        if(LevelAction(command)) return; // 난이도 입력
        if(StoreAction(command)) return; // 상점 거래 입력
        if(command=="descend") // 숲 완료 후
        {
            Descend(); // 다음 지역
            return; // 다른 메뉴 제외
        }
        if(command=="tour" && mode=="town") // 탐방
        {
            ResetRun(); // 별도 임시 상태
            touring=underground=true; // 광산
            LoadRegion(); // 광산 입장
            mode="play"; // 이동
            return; // 완료
        }
        if(touring) // 진행 보호
        {
            if(command=="tourExit") // 종료
            {
                ResetRun(); // 탐방 초기화
                mode="town"; // 귀환
            }
            return; // 다른 입력 무시
        }
        if(mode=="town" && command.StartsWith("house") && int.TryParse(command.Substring(5),out int home)) command=routes[home]; // 건물 이동
        if(command=="townExit") // 기본 메뉴
        {
            mode=back="title"; // 복귀
            return; // 종료
        }
        if(mode=="town" && Facility(command)) return; // 마을 내부 전환
        if(TrainingAction(command)) return; // 실습 우선
        if (mode=="collection" && command!="back") // 도감 안에서 조작
        {
            BookAction(command); // 분류와 미리보기 및 해금
            return; // 도감 유지
        }
        if(!choosing && mode=="play" && (setsOpen || command=="sets")) // 장비 세트
        {
            if(command=="sets" || command=="closeSets") // 전환 버튼
            {
                EndDrag(); // 집은 장비 안전 복귀
                setsOpen=command=="sets"; // 표시 선택
            }
            return; // 하위 요소 무시
        }
        if(choosingWeapon) // 광산 무기 선택
        {
            if(command.StartsWith("gift") && int.TryParse(command.Substring(4),out int pick)) EquipGift(pick); // 실제 선택
            return; // 배경 입력 차단
        }
        if(choosing) // 선택 화면 입력 제한
        {
            if(command.StartsWith("pick") && int.TryParse(command.Substring(4),out int idx)) // 카드 버튼
            {
                Choose(idx); // 특성 적용
            }
            return; // 다른 입력 차단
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
            case "shakeMode": // 화면 진동 분리
            vibration=!vibration; PlayerPrefs.SetInt(Key("chi.shake"),vibration?1:0); // 독립 저장
            break; // 종료
            case "motion": // 배경 이동 선택
            motion = !motion; // 사용 여부 반전
            PlayerPrefs.SetInt("chi.motion",motion ? 1 : 0); // 설정 저장
            break; // 설정 종료
            case "back": // 이전 화면
            PlayerPrefs.Save(); // 환경설정 저장
            mode = back; // 이전 화면 복원
            break; // 복귀 처리 끝
            case "scrapRule": scrapRule=(scrapRule+1)%3; break; // 회수 기준 순환
            case "rule": // 설정 펼치기
                showRules=!showRules; // 현재 상태 반전
                break; // 다른 메뉴 차단
            case "reserve": // 0~5개 순환
                reserve=(reserve+1)%6; // 보석 보유선
                break; // 적용
            case "rare": // 희귀 정지
                stopRare=!stopRare; // 조건 전환
                break; // 적용
            case "full": // 공간 부족 정지
                stopFull=!stopFull; // 조건 전환
                break; // 적용
            case "autoRoll": // 자동 반복
            halt=""; // 수동 전환 시 사유 제거 // 자동 뽑기 체크박스
            autoRoll = page.autoRoll.isOn; // 체크한 동안만 반복
            page.ShowAutoRoll(autoRoll); // 체크박스 색상 갱신
            break; // 설정 변경 완료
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
        if (mode!=page.screen || mode=="play" && underground!=page.mine) // 다음 씬 요청 확인
        {
            loading = true; // 중복 이동 차단
            switch (mode) // 씬 이름 확인
            {
                case "town": // 거점
                UnityEngine.SceneManagement.SceneManager.LoadScene("Town"); // 마을 이동
                break; // 전환
                case "title": // MainMenu 화면
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu"); // 저장된 씬 열기
                break; // 이동 종료
                case "play": // ForestBattle 화면
                UnityEngine.SceneManagement.SceneManager.LoadScene(underground?"MineBattle":"ForestBattle"); // 저장된 씬 열기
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
        TryAutoRoll(); // 수동 입력과 체크 해제를 먼저 반영
        Refresh(); // 이미 연결된 요소 갱신
    }
    void Refresh() // 현재 씬의 변경 사항 표시
    {
        bool battle = mode=="play"; // 전투 여부
        float time = battle ? travel : motion ? Time.unscaledTime*0.28f : 0; // 배경 이동 시각
        for (int i=0;i<2;i++) // 두 장의 반복 배경
        {
            page.Shift("castle"+i,-Round(time*13%1450),battle?Shake:0); // 먼 풍경
            page.Shift("ground"+i,-Round(time*154%1280),battle?Shake:0); // 가까운 지면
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
            Music(); // 전투 테마 전환
            BattleView(); // 전투
            if(!page.mine) page.Show("descend",cleared && !setsOpen); // 자유 정비
            else // 광산
            {
                page.Show("tourExit",touring); // 탐방
            } // 탐방만
            if(touring) page.Label("stage","수정 광산  ·  탐방"); // 임시 입장
            PracticeView(); TraderView(); // 전투와 제작 갱신
        }
        else if(mode=="pause" && cleared) page.Label("titleText","정비 저장 후 메뉴로"); // 나가기 전 저장 여부 안내
        else if(mode=="town") TownView(); // 마을 배치
        else if (mode=="title") // 시작 화면
        {
            StudyView(); // 동의 화면
            LevelView(); // 난이도 표시
            page.Shift("emblem",0,motion?Sin(Time.unscaledTime*1.8f)*3:0); // 은은한 로고 움직임
            string saved=ResumeLabel(); bool canResume=saved!=null; // 저장 확인
            page["resume"].button.interactable = canResume; // 사용 가능 상태
            page.Label("resumeText",canResume ? "이어하기\n<size=15>"+saved+"</size>" : "이어하기   ·   "+SaveStatus()); // 버튼 안내
        }
        else if(mode=="confirm") // 덮어쓰는 기록 명시
        {
            page.Label("savedName",ResumeLabel()??SaveStatus()); // 삭제 대상
        }
        else if (mode=="options") // 설정 화면
        {
            page.Show("practice",back=="title"); // 진행 중 도전 보호
            page.Label("songValue","배경 음악      "+RoundToInt(musicVolume*100)+"%"); // 음악 수치
            page.Label("shakeModeText","화면 흔들림     "+(vibration?"켜짐":"꺼짐")); // 진동
            page.Label("volumeText","효과음          "+RoundToInt(volume*100)+"%"); // 음량 수치
            page.Label("fullscreenText",Screen.fullScreen ? "창 모드로 변경" : "전체 화면으로 변경"); // 화면 방식 표시
            page.Label("motionText","메뉴와 기술 움직임   "+(motion ? "켜짐" : "꺼짐")); // 배경 설정 표시
        }
        else if (mode=="collection") // 도감
        {
            BookView(); // 선택된 아이템 목록과 정보
        }
        else if (mode=="dead" || mode=="win") // 결과 화면
        {
            RatingView(); // 직접 평가
            ShowReport(); // 진행 기록
        }
    }
}
