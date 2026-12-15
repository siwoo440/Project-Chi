using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    string back = "title"; // 이전 화면
    float volume; // 소리 크기
    AudioSource speaker; // 소리 출력
    AudioClip bell; // 방울 소리
    bool motion; // 메뉴 움직임
    void Setup() // 환경설정 불러오기
    {
        mode = "title"; // 첫 화면
        motion = PlayerPrefs.GetInt("chi.motion",1)==1; // 배경 움직임 설정
        volume = PlayerPrefs.GetFloat("chi.volume",0.55f); // 소리 크기 복원
        speaker = gameObject.AddComponent<AudioSource>(); // 재생 장치
        bell = AudioClip.Create("모루",7938,1,44100,false); // 짧은 효과음 생성
        float[] samples = new float[7938]; // 소리 파형
        for (int i=0;i<samples.Length;i++) // 파형 구성
        {
            float t = i/44100f; // 재생 위치
            samples[i] = (Sin(t*4147)+0.35f*Sin(t*8310))*Exp(-29*t)*0.4f; // 서서히 사라지는 금속음
        }
        bell.SetData(samples,0); // 효과음 저장
    }
    void Ping(float pitch) // 효과음 재생
    {
        speaker.pitch = pitch; // 음높이 조절
        speaker.PlayOneShot(bell,volume); // 저장 음량 적용
    }
    void NewRun() // 새 런 시작
    {
        PlayerPrefs.DeleteKey(SaveKey); // 이전 런 무효화
        PlayerPrefs.Save(); // 변경 기록
        ResetRun(); // 시작 장비와 재화 지급
        mode = "play"; // 전투 시작
    }
    void Controls() // 메뉴와 패배 전환
    {
        if (mode=="dead" && PlayerPrefs.HasKey(SaveKey)) // 사망 시 이전 기록 확인
        {
            PlayerPrefs.DeleteKey(SaveKey); // 진행 기록만 무효화
            PlayerPrefs.Save(); // 디스크 반영
        }
        if (Keyboard.current?.escapeKey.wasPressedThisFrame==true) // 메뉴 단축키
        {
            if (mode=="play" || mode=="pause") // 플레이와 정지 전환
            {
                hand = null; // 잡은 장비 원위치
                mode = mode=="play" ? "pause" : "play"; // 전체 진행 정지 또는 재개
            }
            else if (mode=="options" || mode=="help" || mode=="collection" || mode=="credits") // 보조 화면 확인
            {
                mode = back; // 이전 화면 복귀
            }
        }
    }
    void Open(string screen) // 화면 이동
    {
        back = mode; // 이전 화면 기억
        mode = screen; // 화면 전환
        notice = 0; // 전투 알림 숨김
    }
    void ScreenView() // 게임 화면 분기
    {
        if (mode=="play") // 전투 화면
        {
            PlayView(); // 장비와 전투 표시
            DragView(); // 장비 조작
            return; // 메뉴 생략
        }
        float time = motion ? Time.unscaledTime : 0; // 메뉴 배경 시간
        GUI.BeginGroup(new Rect(0,0,1280,720)); // 배경 표시 범위
        GUI.matrix = GUI.matrix*Matrix4x4.Scale(new Vector3(1,1.65f,1)); // 배경 높이 보정
        Landscape(time*0.28f); // 왕국 전경
        GUI.matrix = GUI.matrix*Matrix4x4.Scale(new Vector3(1,1/1.65f,1)); // 원래 배율
        GUI.EndGroup(); // 배경 영역 닫기
        if (mode=="title") // 타이틀 화면 확인
        {
            Pic("Shops",new Rect(52,246,337,337),0,0,1f/3,1); // 대장간 배치
            Runner(449,580,205,time); // 주인공 표시
            Panel(new Rect(90,78,523,136),Gold); // 제목 장식
            Text(new Rect(90,92,523,75),"룰렛 대장간",56,Gold); // 게임 제목
            Text(new Rect(90,166,523,30),"왕 국   외 곽   숲     ◆     첫 번 째   모 험",17,Cream); // 지역 부제
            Panel(new Rect(779,79,383,552),Gold); // 메뉴 배경
            Text(new Rect(796,106,350,39),"모험 준비",25,Gold); // 메뉴 이름
            if (Button(new Rect(810,166,321,55),"새 게임",22)) // 새 게임 선택
            {
                if (PlayerPrefs.HasKey(SaveKey)) // 기존 저장 점검
                {
                    mode = "confirm"; // 덮어쓰기 안내
                }
                else // 첫 플레이
                {
                    NewRun(); // 즉시 시작
                }
            }
            GUI.enabled = PlayerPrefs.HasKey(SaveKey); // 이어하기 가능 여부
            if (Button(new Rect(810,231,321,55),GUI.enabled ? "이어하기" : "이어하기  ·  저장 없음")) // 지역 기록 선택
            {
                ResumeRun(); // 자동 저장 복원
            }
            GUI.enabled = true; // 버튼 다시 활성화
            if (Button(new Rect(810,296,321,49),"무기 도감  ·  영구 해금")) // 도감 선택
            {
                Open("collection"); // 도감 화면
            }
            if (Button(new Rect(810,355,321,49),"플레이 방법")) // 도움말 선택
            {
                Open("help"); // 도움말 표시
            }
            if (Button(new Rect(810,414,321,49),"환경설정")) // 옵션 선택
            {
                Open("options"); // 설정 화면
            }
            if (Button(new Rect(810,473,321,49),"제작진")) // 제작 정보
            {
                Open("credits"); // 크레딧
            }
            if (Button(new Rect(810,532,321,49),"게임 종료")) // 종료 선택
            {
                Application.Quit(); // 프로그램 종료
            }
            Text(new Rect(48,655,580,36),"PALETTA  GAMES     /     PROJECT  χ",18,Cream); // 제작사 표시
            return; // 타이틀 표시 완료
        }
        Box(new Rect(0,0,1280,720),new Color(0.06f,0.04f,0.1f,0.58f)); // 배경 어둡게
        if (mode=="collection") // 도감 구분
        {
            Collection(); // 해금 화면
            return; // 도감 종료
        }
        Panel(new Rect(312,85,656,550),Gold); // 메뉴 틀
        if (mode=="options") // 환경설정
        {
            Heading("환경설정"); // 제목
            Text(new Rect(370,220,540,40),"효과음  "+RoundToInt(volume*100)+"%",21,Cream); // 현재 값
            float value = GUI.HorizontalSlider(new Rect(420,276,440,40),volume,0,1); // 음량 조절
            if (Abs(value-volume)>0.001f) // 값 변경 검사
            {
                volume = value; // 새 음량
                PlayerPrefs.SetFloat("chi.volume",volume); // 음량 기록
                Ping(1); // 미리 듣기
            }
            if (Choice(325,Screen.fullScreen ? "창 모드로 변경" : "전체 화면으로 변경")) // 화면 전환
            {
                Screen.fullScreen = !Screen.fullScreen; // 화면 모드 적용
            }
            if (Choice(402,"메뉴 애니메이션   "+(motion ? "켜짐" : "꺼짐"))) // 움직임 선택
            {
                motion = !motion; // 표시 변경
                PlayerPrefs.SetInt("chi.motion",motion ? 1 : 0); // 설정 기록
            }
        }
        else if (mode=="help") // 튜토리얼
        {
            Heading("플레이 방법"); // 제목
            Text(new Rect(330,183,620,330),"자동으로 달리며 가까운 적을 공격합니다.\n\nQ   회전 베기      W   빙결 사슬      E   수호 방벽\n\n스페이스로 장비 3개를 뽑고 왼쪽 끝에 닿기 전에\n마우스로 보관함이나 착용 칸에 옮기세요.\n\n1 · 2 · 3 키로 시설을 확인하고 장비를 끌어 넣으세요.\n가공은 취소할 수 없으며 완료품은 직접 회수합니다.\n\n세 웨이브와 고블린 왕을 물리치면 숲을 완료합니다.",18,Cream); // 조작과 목표
        }
        else if (mode=="credits") // 제작진 안내
        {
            Heading("제작진"); // 제목
            Text(new Rect(340,220,600,205),"룰렛 대장간  ·  프로젝트 χ\n\n기획 · 개발     Paletta Games\n\n제작 도구     Unity 2D  /  GPT 이미지",22,Cream); // 제작 정보
        }
        else if (mode=="pause") // 일시정지
        {
            Heading("일시정지"); // 정지 안내
            if (Choice(229,"계속하기")) // 게임 복귀
            {
                mode = "play"; // 시간 재개
            }
            if (Choice(308,"환경설정")) // 설정 진입
            {
                Open("options"); // 현재 진행 보존
            }
            if (Choice(387,"플레이 방법")) // 도움말 진입
            {
                Open("help"); // 설명 표시
            }
            if (Choice(502,"메인 메뉴 · 미저장 진행 종료")) // 게임 나가기
            {
                mode = "title"; // 타이틀 이동
            }
            return; // 정지 화면 종료
        }
        else if (mode=="confirm") // 새 게임 확인
        {
            Heading("새로운 도전"); // 제목
            Text(new Rect(336,215,608,130),"새 게임을 시작하면 숲 완료 저장이 사라집니다.\n영구 해금 내역은 유지됩니다.",21,Cream); // 초기화 범위
            if (Choice(405,"새 게임 시작")) // 진행 동의
            {
                NewRun(); // 이전 저장 정리
            }
            back = "title"; // 취소 위치
        }
        else // 승리 또는 패배
        {
            bool win = mode=="win"; // 결과 구분
            Heading(win ? "왕국 외곽 숲 완료" : "모험 종료"); // 결과 제목
            Text(new Rect(350,190,580,145),"처치  "+kills+" / 29      경과  "+(int)clock+"초      폐기  "+lost+"개\n\n"+(win ? "100 G · 보석 3개 · 희귀 이상 장비 · 왕관 조각 1개\n지역 완료 상태를 저장했습니다." : "장비와 재화가 초기화됩니다. 영구 해금은 유지됩니다."),18,Cream); // 런 결과
            if (Choice(370,win ? "자유 정비" : "다시 도전")) // 결과 선택
            {
                if (win) // 완료 후 정비
                {
                    mode = "play"; // 정비 재개
                }
                else // 패배 후 재도전
                {
                    NewRun(); // 초기화
                }
            }
            if (Choice(488,"메인 메뉴")) // 게임 복귀
            {
                mode = "title"; // 메인 화면
            }
            return; // 결과 화면 종료
        }
        if (Choice(536,"돌아가기")) // 보조 메뉴 복귀
        {
            PlayerPrefs.Save(); // 설정 저장
            mode = back; // 이전 화면
        }
    }
    bool Choice(int y,string s) // 공통 메뉴 버튼
    {
        return Button(new Rect(432,y,416,54),s,20); // 선택 결과
    }
    void Heading(string title) // 메뉴 제목
    {
        Text(new Rect(337,119,606,60),title,34,Gold); // 제목 출력
    }
}
