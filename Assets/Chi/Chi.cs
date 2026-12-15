using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    const int Width = 1280, Height = 720; // 기준 화면 크기
    float clock; // 플레이 시간
    Font korean; // 한글 글꼴
    GUIStyle label; // 글자 표시 방식
    readonly Dictionary<string,Texture2D> art = new Dictionary<string,Texture2D>(); // 그림 보관함
    static readonly Color Gold = new Color32(255,211,112,255), Ink = new Color32(23,17,34,250), Cream = new Color32(255,244,217,255); // 기본 색상
    string mode = "play"; // 현재 화면
    string note = ""; // 임시 안내 문구
    float notice; // 안내 남은 시간

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] // 씬 로드 후 시작
    static void Boot() // 게임 자동 연결
    {
        new GameObject("룰렛 대장간").AddComponent<Chi>(); // 게임 객체 생성
    }

    void Awake() // 첫 화면 준비
    {
        Application.targetFrameRate = 60; // 초당 목표 화면 수
        korean = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 22); // 윈도우 한글 글꼴 선택
        Camera.main.orthographic = true; // 원근 없는 카메라
        Camera.main.backgroundColor = Color.black; // 화면 밖 여백
        Setup(); // 메뉴 준비
        if (Array.IndexOf(Environment.GetCommandLineArgs(),"-chiCapture")>=0) // 문서 촬영 요청
        {
            StartCoroutine(Capture()); // 자동 캡처
        }
        tokens = PlayerPrefs.GetInt(Key("chi.tokens")); // 해금 재료 복구
        unlocks = PlayerPrefs.GetInt(Key("chi.unlocks")); // 무기 목록 복구
        ResetRun(); // 플레이 데이터 준비
        if (Array.IndexOf(Environment.GetCommandLineArgs(),"-chiTest")>=0) // 시험 실행 구분
        {
            try // 통합 검증 실행
            {
                Verify(); // 전투와 경제 검증
                Walkthrough(false); // 기본 장비 검증
                Walkthrough(true); // 강화 장비 검증
                Application.Quit(0); // 정상 종료
            }
            catch (Exception error) // 실패 보고
            {
                Debug.LogException(error); // 오류 기록
                Application.Quit(1); // 실패 종료
            }
        }
    }

    void ResetRun() // 새 도전 준비
    {
        Array.Clear(cooldown,0,3); // 재사용 초기화
        glow = shield = 0; // 효과 초기화
        // 철검은 보관 목록에서 지급
        target = null; // 이전 대상 해제
        hits = 0; // 연속 공격 초기화
        previous = null; // 이전 대상 지우기
        nextHit = swing = 0; // 공격 초기화
        invincible = 0; // 피격 보호 초기화
        gear ??= JsonUtility.FromJson<GearTable>(Resources.Load<TextAsset>("Gear").text).entries; // 장비 표 읽기
        items.Clear(); // 기존 장비 제거
        hand = null; // 드래그 초기화
        lost = 0; // 폐기 통계 초기화
        feed = 0; // 투입 시간 초기화
        serial = 0; // 번호 초기화
        Make(1,0,12); // 기본 철검 생성
        Wallet(); // 초기 자원 준비
        hp = MaxHp; // 체력 회복
        species ??= JsonUtility.FromJson<Bestiary>(Resources.Load<TextAsset>("Forest").text).entries; // 적 능력 읽기
        poison = trap = 0; // 상태 해제
        mobs.Clear(); // 기존 적 정리
        cleared = false; // 지역 보상 초기화
        king = null; // 보스 초기화
        summon = slam = 0; // 패턴 초기화
        phaseTwo = false; // 첫 단계 복원
        wave = sent = kills = 0; // 웨이브 초기화
        spawnTime = 0; // 즉시 소환
        clock = 0; // 시간 초기화
        notice = 0; // 안내 초기화
    }

    void Update() // 한 프레임 진행
    {
        if (capture) // 촬영 중 확인
        {
            return; // 장면 고정
        }
        Controls(); // 메뉴 상태 검사
        if (mode != "play") // 플레이 여부 검사
        {
            return; // 정지 상태 유지
        }
        Step(Time.deltaTime); // 프레임 시간 적용
    }

    void Step(float dt) // 전투 한 단계
    {
        if (Keyboard.current?.spaceKey.wasPressedThisFrame == true) // 뽑기 단축키
        {
            Roll(); // 슬롯 사용
        }
        hp = Min(hp,MaxHp); // 장비 교체 후 최대 체력 제한
        Craft(dt); // 시설 가동
        Transport(dt); // 장비 운송
        if (!cleared) // 전투 진행 여부
        {
            Waves(dt); // 적 등장
        }
        if (cleared) // 전투 종료 후 정비 상태
        {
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

    void Box(Rect r, Color c) // 색상 영역 표시
    {
        GUI.color = c; // 색상 적용
        GUI.DrawTexture(r,Texture2D.whiteTexture); // 사각형 그리기
        GUI.color = Color.white; // 색상 복원
    }

    void Panel(Rect r, Color rim) // 금속 테두리 표시
    {
        Box(r,Ink); // 외곽 그림자
        Box(new Rect(r.x+2,r.y+2,r.width-4,r.height-5),rim); // 테두리
        Box(new Rect(r.x+4,r.y+4,r.width-8,r.height-9),new Color32(45,31,46,255)); // 안쪽 바탕
        Box(new Rect(r.x+6,r.y+5,r.width-12,2),new Color32(113,76,61,255)); // 윗면 반사광
    }

    void Text(Rect r,string s,int size,Color c) // 가운데 한글 표시
    {
        label.fontSize = size; // 글자 크기
        label.normal.textColor = Color.black; // 그림자 색
        GUI.Label(new Rect(r.x+1,r.y+2,r.width,r.height),s,label); // 글자 그림자
        label.normal.textColor = c; // 글자 색
        GUI.Label(r,s,label); // 본문
    }

    bool Button(Rect r,string s,int size=18) // 마우스 버튼
    {
        bool hover = r.Contains(Event.current.mousePosition); // 마우스 위치 확인
        Panel(r,hover ? Cream : Gold); // 강조 표시
        Text(r,s,size,hover ? Gold : Cream); // 버튼 이름
        return GUI.Button(r,GUIContent.none,GUIStyle.none); // 선택 여부 반환
    }

    void Pic(string key,Rect r,float x=0,float y=0,float w=1,float h=1) // 그림 영역 표시
    {
        if (!art.TryGetValue(key,out var tex)) // 첫 사용 검사
        {
            tex = Resources.Load<Texture2D>(key); // 그림 읽기
            if (tex == null) // 파일 누락 확인
            {
                return; // 표시 생략
            }
            tex.filterMode = FilterMode.Point; // 픽셀 경계 보존
            art.Add(key,tex); // 그림 재사용
        }
        GUI.DrawTextureWithTexCoords(r,tex,new Rect(x,y,w,h)); // 선택 영역 그리기
    }

    void OnGUI() // 기준 해상도 화면 구성
    {
        float scale = Min(Screen.width/1280f,Screen.height/720f); // 화면 맞춤 비율
        GUI.matrix = Matrix4x4.TRS(new Vector3(Round((Screen.width-Width*scale)/2),Round((Screen.height-Height*scale)/2),0),Quaternion.identity,Vector3.one*scale); // 화면 중앙 정렬
        GUI.BeginGroup(new Rect(0,0,Width,Height)); // 게임 표시 범위
        label ??= new GUIStyle(GUI.skin.label); // 기본 글자 모양
        label.font = korean; // 한글 글꼴
        label.alignment = TextAnchor.MiddleCenter; // 가운데 정렬
        label.fontStyle = FontStyle.Bold; // 굵은 글자
        Box(new Rect(0,0,Width,Height),Ink); // 배경 초기화
        ScreenView(); // 화면 분기
        if (capture && example=="detail") // 장비 설명 예시
        {
            Tooltip(At(0),new Vector2(350,290)); // 실제 도움말 촬영
        }
        if (notice > 0 && mode=="play") // 알림 확인
        {
            Panel(new Rect(340,15,600,42),Gold); // 알림 바탕
            Text(new Rect(340,15,600,42),note,17,Cream); // 안내 문구
        }
        GUI.EndGroup(); // 화면 범위 종료
        rendered++; // 화면 출력 확인
    }

    void PlayView() // 게임 화면 그리기
    {
        Landscape(clock); // 숲 배경 이동
        LoadoutView(); // 무기 표시
        ShopsView(); // 제작 시설 표시
        BinView(); // 폐기구 안내
        ConveyorView(); // 레일 표시
        RailView(); // 운송 상태
        if (Button(new Rect(18,654,138,47),"무기 도감")) // 도감 열기
        {
            Open("collection"); // 전투 정지
        }
        if (Button(new Rect(166,654,110,47),"메뉴 Esc")) // 정지 버튼
        {
            mode = "pause"; // 진행 중지
        }
        WalletView(); // 자원 표시
        WaveView(); // 진행 확인
        HealthView(); // 체력 표시
        SkillView(); // 스킬 조작
        if (target!=null && firedRange>=4) // 원거리 공격 확인
        {
            float x = Lerp(409,target.X,1-windup/0.14f); // 투사체 이동
            Box(new Rect(x,281,24,6),fired==19 ? Color.cyan : Gold); // 탄환 표시
        }
        DrawMobs(); // 적 그리기
        Runner(370,346,136,clock); // 주인공 달리기
    }
}
