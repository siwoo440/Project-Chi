using UnityEngine; // 기기 내 실습 기록
public sealed partial class Chi // 동의한 회차만 측정
{
    int attempts,misses,cancels; // 놓기와 명시적 취소를 분리
    int wrongPick; // 목표와 다른 물건을 집은 횟수
    float waited; // 조작이 불가능한 시간
    string retryMessage=""; // 구체적인 실패 이유
    float retryUntil; // 잘못 놓은 직후 목표 안내
    void CountPlacement(bool valid,bool wrongItem) // 실습의 네 장비 이동 단계
    {
        retryUntil=valid?0:clock+2; // 성공 시 이전 경고 해제
        retryMessage=wrongItem?"다른 장비입니다  ·  금빛 표시의 검을 집으세요":"위치가 다릅니다  ·  청록색 밑줄 칸에 놓으세요"; // 실패해도 원래 칸에서 다시 시도
        if(!measuring) return; // 동의 없는 실습은 숫자 수집 제외
        if(wrongItem) wrongPick++; // 출발 물건 오류 우선 집계
        attempts++; // 왼쪽 버튼으로 직접 놓은 횟수
        if(!valid) misses++; // 목표 밖
    }
    bool studyOpen,measuring; // 메뉴와 실습 분리
    string pendingStudy="",lastStudy=""; // 저장 전 임시 결과와 최근 기록
    static string StudyKey=>Key("chi.practice.last"); // 테스트용 키 별도
    void CloseStudy() // 저장하지 않고 닫기
    {
        studyOpen=false; pendingStudy=""; // 임시 값 비우기
    }
    void FinishStudy() // 실습을 마친 경우만 안내
    {
        if(!measuring) return; // 기본 실습은 기록 안 함
        measuring=false; // 중단도 즉시 해제
        if(lesson!=11) return; // 단계 미완료
        pendingStudy=$"실습 10단계 완료   ·   조작 {clock-waited:F1}초   ·   가공 대기 {waited:F1}초\n놓기 {attempts}회   ·   선택 오류 {wrongPick}회   ·   위치 오류 {misses-wrongPick}회   ·   취소 {cancels}회"; // 진행 시간
        studyOpen=true; // 저장 전 확인
    }
    bool StudyAction(string cmd) // 동의 창의 명령만 허용
    {
        if(mode!="title" || pickingLevel) return false; // 다른 창에서 열지 않음
        if(!studyOpen && cmd=="study") // 기록 보기
        {
            lastStudy=PlayerPrefs.GetString(StudyKey,""); // 한 번만 읽기
            studyOpen=true; return true; // 열기
        }
        if(!studyOpen) return false; // 다른 입력은 기존 메뉴
        if(cmd=="studyBack") CloseStudy(); // 취소
        else if(cmd=="studyDelete" && pendingStudy=="") // 최근 결과만 지우기
        {
            PlayerPrefs.DeleteKey(StudyKey); PlayerPrefs.Save(); lastStudy=""; // 본편과 분리
        }
        else if(cmd=="studyGo") // 단계에 따라 실행 또는 저장
        {
            if(pendingStudy=="") // 명시적 시작
            {
                CloseStudy(); measuring=true; TrainingAction("practice"); // 실습 진입
            }
            else // 저장 버튼
            {
                lastStudy=pendingStudy; pendingStudy=""; // 최근 기록 교체
                PlayerPrefs.SetString(StudyKey,lastStudy); PlayerPrefs.Save(); // 장치 밖으로 전송하지 않음
            }
        }
        return true; // 뒤의 버튼 차단
    }
    void StudyView() // 실습 결과와 동의
    {
        page.Show("studyShade",studyOpen); // 메인 위에 표시
        if(!studyOpen) return; // 갱신 생략
        bool ready=pendingStudy!=""; // 완료 결과
        page.Label("studyHeadline",ready?"실습을 마쳤습니다":"조작 테스트"); // 화면 제목
        page.Label("studyDescription",ready?"저장하면 이 기기의 최근 기록 한 건을 교체합니다.":"조작과 대기 시간, 놓기와 선택·위치 오류, 취소 횟수를 확인합니다."); // 동의 범위
        page.Label("studyTag",ready?"이번 결과   /   저장 전":"최근에 저장한 결과"); // 구분
        page.Label("studySummary",ready?pendingStudy:lastStudy==""?"저장된 기록이 없습니다":lastStudy); // 임시 결과 구분
        page.Label("studyGoText",ready?"기기에 저장":"측정 시작"); // 저장 전 확인
        page.Label("studyBackText",ready?"저장 안 함":"돌아가기"); // 취소
        page.Show("studyDelete",!ready && lastStudy!=""); // 삭제 가능한 경우
    }
}
