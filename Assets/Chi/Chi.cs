using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    const int Width = 1280, Height = 720; // 기준 화면 크기
    bool underground,touring; // 지역과 탐방
    float clock; // 플레이 시간
    string mode = "play"; // 현재 화면
    string note = ""; // 임시 안내 문구
    float notice; // 안내 남은 시간

    public static Chi Session { get; private set; } // 현재 실행 중인 게임
    public ChiPage scenePage; // 씬에서 연결한 화면
    ChiPage page; // 활성 화면
    bool loading; // 중복 이동 방지

    void Awake() // 각 씬의 진행 정보 연결
    {
        if (Session!=null && Session!=this) // 이미 실행 중인 경우
        {
            Session.Attach(scenePage); // 새 화면으로 교체
            Destroy(gameObject); // 중복 진행 관리자 제거
            return; // 기존 상태 유지
        }
        Session = this; // 첫 씬의 진행 관리자 유지
        DontDestroyOnLoad(gameObject); // 씬 전환 시 전투 보존
        Application.targetFrameRate = 60; // 초당 목표 화면 수
        Setup(); // 소리와 설정 준비
        mode = scenePage.screen; // 직접 연 씬부터 시작
        Attach(scenePage); // 기존 화면 연결
        achieved=Testing?0:PlayerPrefs.GetInt(Key("chi.done")); // 달성 기록
        claimed=Testing?0:PlayerPrefs.GetInt(Key("chi.paid")); // 수령 기록
        nextRole=Testing?0:Mathf.Clamp(PlayerPrefs.GetInt(Key("chi.role")),0,5); // 선택 기록
        nextDifficulty=Testing?0:Clamp(PlayerPrefs.GetInt("chi.difficulty",0),0,2); // 새 게임 기본값
        if(!Testing) LoadGrowth(); // 마을 복원
        tokens = PlayerPrefs.GetInt(Key("chi.tokens")); // 해금 재료 복구
        unlocks = PlayerPrefs.GetInt(Key("chi.unlocks")); // 무기 목록 복구
        if (Testing) // 검증용 환경 준비
        {
            tokens = unlocks = 0; // 시험용 상태 초기화
        }
        ResetRun(); // 플레이 데이터 준비
        if(mode=="play" && !Testing) // 전투 장면 직접 실행
        {
            difficulty=nextDifficulty; // 직접 전투 씬 실행
            BeginRole(nextRole); // 편집기에서 직업 적용
            if(page.mine) // 광산 씬 단독 실행
            {
                cleared=true; // 지역 진입 조건
                Descend(); // 광산 준비
            }
            else Offer(); // 첫 선택
        }
        if(mode=="title" && Array.IndexOf(Environment.GetCommandLineArgs(),"-chiStudy")>=0) // 실습 바로 가기
        {
            StudyAction("study"); // 동의 화면만 표시
            Debug.Log("CHI_STUDY_READY"); // 사용자 기록과 분리된 진입 확인
        }
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-chiExit")>=0) // 촬영 없이 부트와 메뉴만 검사
        {
            Application.runInBackground=true; // 검증 창이 가려져도 진행
            StartCoroutine(ExitProbe()); // 렌더러 종료 검사
            return; // 다른 검사와 겹치지 않게 분리
        }
        if (Array.IndexOf(Environment.GetCommandLineArgs(),"-chiCapture")>=0) // 문서 촬영 요청
        {
            StartCoroutine(Capture()); // 자동 캡처
        }
        if (Array.IndexOf(Environment.GetCommandLineArgs(),"-chiTest")>=0) // 시험 실행 구분
        {
            try // 통합 검증 실행
            {
                Verify(); // 전투와 경제 검증
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-chiQuick")>=0){Application.Quit(0); return;} // 회귀 검사만 실행
                Walkthrough(false); // 기본 장비 검증
                Walkthrough(true); // 사전 장비
                Benchmarks(); // 장비 전략
                RoleSamples(); // 직업별 표본
                if(Testing && Array.IndexOf(Environment.GetCommandLineArgs(),"-chiBalance")>=0) TestPairedMine(); // 동일 출발점 비교
            if(Testing && Array.IndexOf(Environment.GetCommandLineArgs(),"-chiTiers")>=0) TierTrials(); // 여섯 직업
                Application.Quit(0); // 정상 종료
            }
            catch (Exception error) // 실패 보고
            {
                Debug.LogException(error); // 오류 기록
                Application.Quit(1); // 실패 종료
            }
        }
    }

    void OnEnable() // 재생 중 스크립트 재로드 대응
    {
        if (Session==null && page!=null) // 현재 화면은 남고 진행 관리자 연결만 끊긴 경우
        {
            Session = this; // 버튼의 진행 관리자 연결 복구
            Attach(page); // 현재 씬의 배경과 메뉴 요소 다시 연결
        }
    }

    void ResetRun() // 새 도전 준비
    {
        difficulty=0; pickingLevel=false; // 체험과 구버전 기본값
        underground=touring=false; // 초입
        role=-1; // 기본 검증과 실습은 직업 효과 제외
        scrapRule=0; // 자동 분해는 직접 활성화
        trading=false; // 거래 상태 초기화
        setsOpen=false; // 현황 닫기
        traits=0; // 새 도전 초기화
        choosingWeapon=false; // 이전 선택 정리
        choosing=false; // 선택창 닫기
        runeBag=Testing?new System.Random(139):new System.Random(); // 장비 옵션 난수
        draft=Testing?new System.Random(48):new System.Random(); // 검사 시 고정
        Array.Clear(cooldown,0,3); // 재사용 초기화
        glow = shield = 0; // 효과 초기화
        // 철검은 보관 목록에서 지급
        target = null; // 이전 대상 해제
        Array.Clear(numbers,0,numbers.Length); // 이전 전투 표시 초기화
        Array.Clear(drops,0,drops.Length); // 처치 연출 초기화
        tremor=lastDrop=0; // 진동 해제
        cursor=0; // 숫자 위치 초기화
        siphon=0; riposte=false; // 반격 대기 해제
        hits = 0; // 연속 공격 초기화
        previous = null; // 이전 대상 지우기
        nextHit = swing = 0; // 공격 초기화
        invincible = 0; // 피격 보호 초기화
        gear ??= JsonUtility.FromJson<GearTable>(Resources.Load<TextAsset>("Gear").text).entries; // 장비 표 읽기
        items.Clear(); // 기존 장비 제거
        hand = null; // 드래그 초기화
        fallingUntil=0; // 폐기 연출 제거
        Array.Clear(readyUntil,0,3); // 시설 효과 제거
        report=new RunReport(); // 한 판 통계 초기화
        lost = 0; // 폐기 통계 초기화
        feed = treadOffset = rollerAngle = 0; // 투입 시각과 벨트 위치 초기화
        selected = 0; // 첫 시설 선택
        serial = 0; // 번호 초기화
        Make(1,0,12); // 기본 철검 생성
        Wallet(); // 초기 자원 준비
        hp = MaxHp; // 체력 회복
        LoadRegion(oldTempo?1:0); // 비교 시험이나 정규 숲
        poison = trap = 0; // 상태 해제
        mobs.Clear(); // 기존 적 정리
        cleared = false; // 지역 보상 초기화
        king = null; // 보스 초기화
        summon = slam = 0; // 패턴 초기화
        phaseTwo = false; // 첫 단계 복원
        wave = sent = kills = 0; // 웨이브 초기화
        spawnTime = 0; // 즉시 소환
        travel = stepDistance = 0; // 배경 위치와 공격 보폭 초기화
        clock = 0; // 시간 초기화
        notice = 0; // 안내 초기화
    }

    void Update() // 한 프레임 진행
    {
        if (capture || loading || page==null || mode!=page.screen) // 촬영 중 확인
        {
            return; // 장면 고정
        }
        if(StoreKey()) return; // 상점 입력 우선
        if(setsOpen) // 현황을 읽는 동안 정지
        {
            if(Keyboard.current?.escapeKey.wasPressedThisFrame==true) // 닫기
            {
                setsOpen=false; // 전투 재개
            }
            return; // 조작 차단
        }
        if(choosing) // 선택 중 게임 조작 중지
        {
            return; // 시간 보존
        }
        if(touring && mode=="play") // 탐방
        {
            if(Keyboard.current?.escapeKey.wasPressedThisFrame==true) SelectAction("tourExit"); // 복귀
            else Travel(Time.deltaTime); // 지형만 이동
            return; // 일반 전투 미실행
        }
        if(lesson>0 && mode=="play") // 연습 전용
        {
            if(Keyboard.current?.escapeKey.wasPressedThisFrame==true) // 건너뛰기
            {
                if(hand!=null){CancelPlacement();return;} // 드래그 중 먼저 취소
                FinishPractice(); // 메인 메뉴
                return; // 실습 입력 해제
            }
            DragView(); // 실제 장비 처리
            var keys=Keyboard.current; // 단축키
            if(lesson==1 && keys?.spaceKey.wasPressedThisFrame==true) Roll(); // 추첨
            if(lesson>=8 && keys!=null && (lesson==8?keys.qKey:lesson==9?keys.wKey:keys.eKey).wasPressedThisFrame) Cast(lesson-8); // 해당 기술
            PracticeTick(Time.deltaTime); // 실습만 갱신
            return; // 일반 전투 분리
        }
        Controls(); // 메뉴 상태 검사
        if (mode != "play" || page.screen!=mode) // 플레이 여부 검사
        {
            return; // 정지 상태 유지
        }
        DragView(); // 하이라키의 장비 드래그
        Step(Time.deltaTime); // 실전 진행
        RecordGoals(); // 프레임 시간 적용
    }

    void Step(float dt) // 전투 한 단계
    {
        if(trading || choosing) // 모의 전투도 같은 정지 조건
        {
            return; // 진행 차단
        }
        if (Keyboard.current?.spaceKey.wasPressedThisFrame == true) // 뽑기 단축키
        {
            Roll(); // 슬롯 사용
        }
        hp = Min(hp,MaxHp); // 장비 교체 후 최대 체력 제한
        Craft(dt); // 시설 가동
        Transport(dt); // 장비 운송
        if (!cleared) // 전투 진행 여부
        {
            Waves(dt); // 웨이브 판정
            if(hp<=0){Defeat();return;} // 강타와 낙석의 치명타는 같은 프레임의 공격보다 먼저 확정
            if(choosing) // 새 선택 직후 후속 공격 차단
            {
                return; // 특성 선택 대기
            } // 적 등장
        }
        if (cleared) // 전투 종료 후 정비 상태
        {
            clock += dt; // 정비 중 레일과 슬롯 애니메이션
            notice -= dt; // 정비 알림 시간 차감
            return; // 추가 피해 및 사망 방지
        }
        Skills(dt); // 기술 입력
        Fight(dt); // 자동 공격
        if (mode=="win") // 승리 확인
        {
            return; // 사망과 중복 처리 방지
        }
        invincible -= dt; // 피격 보호 종료 검사
        Ailment(dt); // 지속 피해
        Advance(dt); // 적 접근
        Travel(dt); // 대치 중 배경 정지
        clock += dt; // 진행 시간 누적
        notice -= dt; // 안내 시간 차감
    }

    void Tell(string message) // 짧은 알림
    {
        if (!Testing) // 반복 시험 소리 방지
        {
            Ping(1.2f); // 효과 알림
        }
        note = message; // 안내 저장
        notice = 2; // 표시 시간 지정
    }

}
