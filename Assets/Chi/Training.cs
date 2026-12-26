using UnityEngine; // 화면과 저장
using UnityEngine.InputSystem; // 단축키

public sealed partial class Chi : MonoBehaviour // 저장과 분리한 실습
{
    int lesson; // 현재 실습 번호
    Item practice; // 지급된 연습 검
    static readonly string[] guides={"","장비 뽑기를 눌러 보석 한 개를 사용하세요","금빛 표시의 검을 보관함 첫 칸으로 옮기세요","검 위에서 L을 눌러 잠그세요","다시 L을 눌러 잠금을 해제하세요","검을 대장간으로 끌어 놓으세요","가공이 끝나면 첫 칸으로 가져오세요","검을 무기 칸에 장착하세요","Q로 회전 베기를 사용하세요","W로 방패 강타를 사용해 적을 멈추세요","E로 수호 방벽을 펼치세요"}; // 순서
    static readonly string[] focusKeys={"","roll","slot0","slot0","slot0","shop0","slot0","slot12","q","w","e"}; // 강조 목표
    void PracticeView() // 시각 안내
    {
        page.Show("lesson",lesson>0); // 실습만 표시
        page.Show("focusMark",lesson>0); // 강조선
        bool showSource=lesson>0 && practice!=null && hand!=practice && (lesson==2 || lesson==5 || lesson==6 || lesson==7); // 옮길 물건만 안내
        page.Show("practiceFrom",showSource); // 목적지와 구분되는 금색 표시
        if(showSource) // 실제 물건의 위치를 추적
        {
            var src=Bounds(practice); // 현재 레일 또는 칸의 좌표
            float pulse=motion?Mathf.Sin(clock*6)*3:0; // 움직임 설정 준수
            page.Shift("practiceFrom",src.center.x-26,src.yMin-22+pulse); // 위쪽에 화살표 표시
            page["practiceLine"].rect.sizeDelta=new Vector2(Mathf.Min(src.width,62),4); // 출발 칸 폭에 맞춘 강조선
        }
        if(lesson<=0) return; // 일반 전투
        var area=page.Area(focusKeys[lesson]); // 실제 영역
        page.Shift("focusMark",area.x,area.yMax-4); // 아래쪽 강조
        page["focusMark"].rect.sizeDelta=new Vector2(area.width,4); // 폭
        string prompt=clock<retryUntil?retryMessage:""; // 원래 자리에서 재시도
        page.Label("guide",prompt!=""?prompt:lesson==6 && practice.remaining>0?"작업이 끝나면 금빛 표시의 검을 회수하세요":guides[lesson]); // 목표 안내
        page.Show("trialCounter",measuring); // 측정 동의한 실습에서만
        if(measuring) page.Label("trialStats",$"조작 {clock-waited:F1}초   대기 {waited:F1}초   놓기 {attempts}   선택 오류 {wrongPick}   위치 오류 {misses-wrongPick}   취소 {cancels}"); // 실시간 집계 // 한 가지 목표
        page.Label("lessonStep",lesson+" / 10"); // 진행 상황 분리
        page.Fill("lessonMeter",lesson/10f); // 안내
    }
    void PracticeTick(float dt) // 일반 웨이브와 폐기 타이머 정지
    {
        clock+=dt; // 연출
        if(measuring && practice!=null) waited+=Mathf.Min(dt,practice.remaining); // 자동으로 지나가는 가공 시간만 분리
        Craft(dt); // 실제 작업 처리
        if(lesson==1 && report.rolls>0) // 첫 추첨
        {
            practice=reels[0]; // 첫 장비로 고정
            practice.type=1; // 연습 검
            Transport(4); // 레일 중앙에서 대기
            lesson++; // 이동 안내
        }
        else if(lesson==2 && At(0)==practice || lesson==3 && practice.locked || lesson==4 && !practice.locked || lesson==5 && At(18)==practice || lesson==6 && At(0)==practice) lesson++; // 장비 단계
        else if(lesson==7 && At(12)==practice) // 장착
        {
            Spawn(2,1.5f); // 훈련 상대
            mobs[0].hp=mobs[0].limit=500; // 세 기술 연습
            lesson++; // 기술 안내
        }
        else if(lesson>=8 && cooldown[lesson-8]>0) lesson++; // 실제 시전 확인
        if(lesson>10) FinishPractice(); // 실습 완료
    }
    void FinishPractice() // 기존 세이브 보존
    {
        FinishStudy(); // 동의와 완료 여부 확인
        lesson=0; // 종료
        practice=null; // 연습품 해제
        ResetRun(); // 연습 자원 정리
        mode="title"; // 메뉴
    }
    bool TrainingAction(string key) // 실습 전용 입력 제한
    {
        if(key=="practice" && (mode=="options" && back=="title" || mode=="town" || mode=="title")) // 메뉴에서만
        {
            ResetRun(); // 연습 세션
            mode="play"; // 실습 화면
            attempts=misses=cancels=wrongPick=0; waited=retryUntil=0; // 이번 회차 초기화
            lesson=1; // 첫 과제
            return true; // 전환 완료
        }
        if(lesson==0) return false; // 일반 입력
        if(key=="skip") // 건너뛰기
        {
            FinishPractice(); // 원본 저장 유지
            return true; // 처리
        }
        return key!=focusKeys[lesson]; // 안내된 버튼만
    }
}
