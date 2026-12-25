using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    static void Check(bool pass,string reason) // 검증 조건
    {
        if (!pass) // 실패 여부
        {
            throw new InvalidOperationException(reason); // 원인 기록
        }
    }
    void CheckAutoRoll() // 자동 뽑기 조건 검사
    {
        mode = "play"; // 전투 상태
        ResetRun(); // 시작 보석 준비
        int start = gems; // 비교할 보석 수
        TryAutoRoll(); // 기본값 확인
        Check(!autoRoll && gems==start,"자동 뽑기 기본 해제"); // 자동 차감 방지
        autoRoll = true; // 반복 시작
        mode = "pause"; // 일시정지
        TryAutoRoll(); // 멈춘 상태에서 검사
        Check(gems==start,"정지 중 보석 보존"); // 메뉴에서 결제 방지
        mode = "play"; // 전투 복귀
        gems = 0; // 보석 부족
        TryAutoRoll(); // 보충 대기
        Check(gems==0 && At(Queue)==null && notice==0,"보석 부족 대기"); // 반복 알림 방지
        gems = start; // 보석 보충
        TryAutoRoll(); // 첫 번째 뽑기
        TryAutoRoll(); // 다음 프레임
        Check(gems==start-1 && CountSlot(Queue)==3,"자동 뽑기 중복 방지"); // 세 개 한 묶음
        Transport(2.5f*Pitch/rules.railSpeed); // 세 번째 장비가 입구에 있는 상태
        TryAutoRoll(); // 간격 확보 대기
        Check(gems==start-1 && CountSlot(Belt)==3 && At(Queue)==null,"입구 간격 대기"); // 추가 소모 방지
        Transport(Pitch/rules.railSpeed); // 입구 비우기
        Roll(); // 수동 뽑기 우선
        TryAutoRoll(); // 같은 프레임의 자동 요청
        Check(gems==start-2 && CountSlot(Queue)==3,"수동과 자동 중복 방지"); // 보석 한 개만 지불
        ResetRun(); // 레일 포화 준비
        autoRoll = true; // 자동 뽑기 선택
        for (int i=0;i<10;i++) // 레일 채우기
        {
            Make(1,0,Belt).pos = (i+1)*Pitch; // 일정한 간격의 장비
        }
        TryAutoRoll(); // 빈자리 대기
        Check(gems==start && At(Queue)==null,"가득 찬 레일 대기"); // 보석 보존
        At(Belt).slot = 0; // 첫 장비 보관
        TryAutoRoll(); // 빈자리 확인
        Check(gems==start-1 && CountSlot(Queue)==3,"빈자리에서 자동 재개"); // 재개 확인
        ResetRun(); // 다음 검사 준비
        Check(!autoRoll,"새 도전 자동 해제"); // 이전 설정 초기화
        Debug.Log("CHI_AUTO_RULES_OK"); // 조건 검사 성공
    }

    void CheckRail() // 레일 통합 시험
    {
        mode = "play"; // 자동 시험 진입
        ResetRun(); // 초기 데이터
        for (int i=0;i<5;i++) // 시작 보석 모두 사용
        {
            Roll(); // 장비 세 개 생성
        }
        Check(CountSlot(Queue)==15 && gems==0,"뽑기 수량"); // 총수 확인
        var ids = new HashSet<int>(); // 고유 번호 확인용 목록
        foreach (var it in items) // 장비 순회
        {
            Check(ids.Add(it.id),"장비 번호 중복"); // 고유성 검사
        }
        for (int i=0;i<11;i++) // 레일 포화
        {
            Transport(0.5f); // 순서대로 투입
        }
        Check(CountSlot(Belt)==10 && CountSlot(Queue)==5,"레일 포화"); // 대기열 유지
        float previous = 0; // 직전 장비의 위치
        foreach (var it in items) // 한꺼번에 뽑은 장비 검사
        {
            if (it.slot!=Belt) // 레일에 올라온 장비 확인
            {
                continue; // 보관과 대기 장비 제외
            }
            if (previous>0) // 두 번째 장비부터 간격 검사
            {
                Check(Abs((it.pos-previous)*RailUnit-TreadWidth)<0.01f,"레일 중심 간격"); // 프레임 오차 확인
            }
            previous = it.pos; // 다음 비교 위치
        }
        Check(treadOffset>0 && rollerAngle>0,"상판과 롤러 동작"); // 운송 애니메이션 검사
        hand = At(Belt); // 장비 잡기
        float start = hand.pos; // 현재 위치
        Transport(11); // 나머지 장비 이동
        Check(items.Contains(hand) && hand.pos==start && lost==9,"드래그 보호"); // 보호 여부
        var saved = hand; // 오래 잡은 장비
        EndDrag(); // 직접 취소
        Check(hand==null && saved.pos==start && saved.slot==Belt,"장시간 드래그 취소"); // 위치 복구 확인
        ResetRun(); // 겹침 검사 준비
        var lead = Make(1,0,Belt); // 보호할 장비
        var tail = Make(2,0,Belt); // 뒤 장비
        lead.pos = 4; // 중간 위치
        tail.pos = lead.pos+Pitch; // 한 장 간격
        hand = lead; // 첫 장비 선택
        Transport(0.45f); // 뒤 장비가 접근한 상황
        EndDrag(); // 원래 자리 복귀
        Check(lead.pos==4 && tail.pos>=lead.pos+Pitch-0.0001f && lost==0,"복귀 시 겹침 방지"); // 장비 보존
        lead.pos = 0.01f; // 폐기 직전 재현
        hand = lead; // 마지막 순간 선택
        EndDrag(); // 선택 취소
        Transport(0.25f); // 복귀 직후
        Check(items.Contains(lead) && lead.pos==0.01f && lost==0,"폐기 직전 재선택 보호"); // 즉시 폐기 방지
        Transport(0.8f); // 보호 종료
        Check(!items.Contains(lead) && lost==1,"정상 자동 폐기"); // 원래 폐기 규칙
        ResetRun(); // 시험 흔적 제거
        hand=Make(1,2,Belt); hand.pos=0.5f; // 폐기 직전 보유
        SaveRun(); ResumeRun(); // 잡은 채 완료한 상황
        var restored=At(Belt); // 복원한 장비
        Check(restored.rescued && Approximately(restored.rest,0.85f),"보호 저장"); // 최초 연장
        Transport(0.25f); SaveRun(); ResumeRun(); // 일부 시간 소모
        hand=At(Belt); Check(Approximately(hand.rest,0.6f),"남은 보호 시간"); // 중복 연장 검사
        EndDrag(); Check(Approximately(At(Belt).rest,0.2f),"재취소 보호"); // 짧은 유예만 적용
        Transport(0.71f); Check(lost==1 && At(Belt)==null,"보호 만료"); // 한 번만 소멸
        ResetRun(); // 초기화
        Debug.Log("CHI_RAIL_OK"); // 성공 기록
    }
}
