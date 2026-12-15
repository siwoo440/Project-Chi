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
        hand = At(Belt); // 장비 잡기
        float start = hand.pos; // 현재 위치
        Transport(11); // 나머지 장비 이동
        Check(items.Contains(hand) && hand.pos==start && lost==9,"드래그 보호"); // 보호 여부
        ResetRun(); // 시험 흔적 제거
        Debug.Log("CHI_RAIL_OK"); // 성공 기록
    }
}
