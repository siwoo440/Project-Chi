using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    float feed; // 투입 대기 시간
    Rect OnBelt(Item it) // 아이콘 위치
    {
        return page.Area("cargo"+CargoIndex(it)); // 레일 좌표 변환
    }
    void Transport(float dt) // 컨베이어 이동
    {
        feed -= dt; // 투입 시간 진행
        for (int i=items.Count-1;i>=0;i--) // 제거에 안전한 역순 순회
        {
            Item it = items[i]; // 현재 장비
            if (it.slot!=Belt || it==hand) // 레일 외부 검사
            {
                continue; // 이동 제외
            }
            it.pos -= dt*rules.railSpeed; // 왼쪽으로 이동
            if (!it.warned && it.pos <= rules.railSpeed*2) // 폐기 2초 전
            {
                it.warned = true; // 중복 경고 방지
                Tell(it.tier>=2 ? "희귀 장비 폐기 임박!" : "장비 폐기 2초 전"); // 손실 안내
            }
            if (it.pos<=0) // 폐기구 도착
            {
                lost++; // 자동 폐기 수량
                items.RemoveAt(i); // 반환 없이 소멸
            }
        }
        var next = At(Queue); // 첫 대기 장비
        if (next!=null && feed<=0 && CountSlot(Belt)<10) // 투입 조건
        {
            next.slot = Belt; // 레일로 이동
            next.pos = 10; // 오른쪽 입구 배치
            feed = rules.feed; // 투입 간격 설정
        }
    }
}
