using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    void Walkthrough(bool equipped) // 숲 전투 자동 진행
    {
        Rng.InitState(291); // 재현용 난수
        mode = "play"; // 진행 시작
        ResetRun(); // 초기화
        if (equipped) // 성장 후 생존 검사
        {
            At(12).level = 4; // 강화 철검
            Make(20,1,13); // 투구 착용
            Make(21,1,14); // 갑옷 착용
            Make(24,1,15); // 방패 착용
            Make(25,0,16); // 공격 장신구 착용
            Make(26,0,17); // 체력 장신구 착용
        }
        int observed = -1; // 직전 구간
        bool sawSecond = false; // 단계 전환 관측
        for (int i=0;i<60*480 && mode=="play";i++) // 최대 팔 분 검사
        {
            if (wave!=observed) // 구간 변경 기록
            {
                observed = wave; // 현재 구간
                Debug.Log($"CHI_WAVE {wave} time={clock:F2} hp={hp} kills={kills}"); // 시점과 생존 체력
            }
            if (Nearest(2.5f)!=null) // 적의 근접 확인
            {
                if (cooldown[0]==0) // 광역 공격 준비
                {
                    Cast(0); // 회전 베기
                }
                if (cooldown[1]==0) // 제어 가능
                {
                    Cast(1); // 빙결 사슬
                }
                if (cooldown[2]==0 && (wave<3 || king!=null && king.delay<1)) // 방어 시점
                {
                    Cast(2); // 방벽 사용
                }
            }
            Step(1f/60); // 실제 전투 한 프레임
            sawSecond |= phaseTwo; // 두 번째 단계 검사
            Check(mobs.Count-(king!=null ? 1 : 0)<=6,"동시 출현 제한"); // 수량 확인
        }
        Debug.Log($"CHI_END mode={mode} hp={hp} time={clock:F2} kills={kills} phase={sawSecond}"); // 최종 결과
        if (equipped) // 강화 장비 시험 결과
        {
            Check(cleared && mode=="win" && sawSecond,"보스 처치"); // 전투 완료 검사
        }
        Check(kills==29 && observed==3,"웨이브 구성"); // 세 구간 완료 조건
    }
    int rendered; // 그려진 화면 수
    bool capture; // 캡처용 진행 중단
    string captureFolder; // 그림 보관 위치
    string example; // 예시 장면
    System.Collections.IEnumerator Shot(string title) // 실제 화면 저장
    {
        example = title; // 장면 기록
        notice = 0; // 기존 안내 정리
        yield return null; // 화면 전환 대기
        yield return new WaitForEndOfFrame(); // 그리기 완료 대기
        Debug.Log("GUI "+rendered+" "+Screen.width+" "+Screen.height); // 실제 렌더링 확인
        var photo = ScreenCapture.CaptureScreenshotAsTexture(); // 실제 게임 화면 읽기
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(captureFolder,title+".png"),photo.EncodeToPNG()); // 화면별 사진 저장
        Destroy(photo); // 임시 그림 해제
        Debug.Log("SHOT "+title); // 완료 기록
    }
    System.Collections.IEnumerator Capture() // 화면 문서화
    {
        capture = true; // 자동 진행 정지
        Application.runInBackground = true; // 비활성 창 촬영
        captureFolder = System.IO.Path.Combine(Application.dataPath,"..","Screens"); // 빌드 전용 폴더
        System.IO.Directory.CreateDirectory(captureFolder); // 보관 위치 생성
        PlayerPrefs.DeleteKey(SaveKey); // 캡처용 저장 초기화
        Rng.InitState(714); // 재현 가능한 임시 장비
        tokens = 0; // 예시 시작 재료
        unlocks = 0; // 초기 목록
        yield return new WaitForSecondsRealtime(5f); // 글꼴 준비
        foreach (string page in "title options help credits collection".Split(' ')) // 메뉴별 촬영
        {
            mode = page; // 실제 화면 선택
            yield return Shot(page); // 메뉴 저장
        }
        NewRun(); // 예시 전투 시작
        Roll(); // 첫 뽑기
        Roll(); // 두 번째 뽑기
        Roll(); // 세 번째 뽑기
        for (int i=0;i<9;i++) // 모두 레일 투입
        {
            Transport(0.6f); // 시간 경과
        }
        clock = 6.25f; // 동작 시각
        Spawn(1,4.1f); // 칼잡이 적
        Spawn(0,6.6f); // 슬라임 적
        Spawn(3,8.8f); // 박쥐 적
        yield return Shot("battle"); // 전투 장면
        Move(At(Belt),0); // 레일에서 보관
        Move(At(Belt),1); // 두 번째 장비 보관
        BeginJob(Make(2,1,2),0); // 도끼 가공
        BeginJob(Make(5,2,3),1); // 지팡이 마법부여
        Craft(3.1f); // 회수 대기
        BeginJob(Make(7,2,4),2); // 강화 진행
        yield return Shot("workshop"); // 제작 화면
        yield return Shot("detail"); // 장비 비교 안내
        mode = "pause"; // 정지 화면
        yield return Shot("pause"); // 메뉴 촬영
        mode = "play"; // 보스 예시 시작
        mobs.Clear(); // 일반전 종료
        wave = 3; // 보스 구간
        kills = 29; // 지정 처치 완료
        spawnTime = 12; // 정비 시간
        yield return Shot("repair"); // 정비 화면
        spawnTime = 0; // 등장 시작
        Boss(0); // 보스 등장
        king.x = 5; // 접근 위치
        yield return Shot("boss"); // 첫 단계
        king.hp = 224; // 단계 전환
        Boss(0.1f); // 부하 소환
        slam = 1.2f; // 강타 전조
        yield return Shot("phase"); // 두 번째 단계
        hp = 0; // 패배 예시
        mode = "dead"; // 사망 전환
        yield return Shot("dead"); // 패배 화면
        hp = 72; // 완료 예시 체력
        Victory(); // 보상 지급과 저장
        yield return Shot("win"); // 완료 화면
        ResumeRun(); // 저장 복원
        yield return Shot("rest"); // 자유 정비
        mode = "confirm"; // 시작 전 확인
        yield return Shot("confirm"); // 확인 화면
        mode = "title"; // 이어하기 가능 메뉴
        yield return Shot("continue"); // 계속하기 화면
        Application.Quit(0); // 촬영 종료
    }
}
