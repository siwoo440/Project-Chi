using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    int weapon => At(12)?.type ?? -1; // 현재 무기 확인
    int Power => FloorToInt(BasePower*(Has(3)?1.3f:1)*Rage*(role==1?1.2f:1)); // 혈계약 반영
    int BasePower => weapon < 0 ? 5 : FloorToInt((Rating(At(12))+Worn(22)+2*Buff(0))*(1+0.05f*Worn(25))); // 기본 공격력
    float Reach => weapon < 0 ? 1.5f : gear[weapon].reach+(role==2?1:0); // 공격 범위
    float Interval => weapon < 0 ? 1f : gear[weapon].gap*(SetActive(2)?0.85f:1)/(1-0.05f*Worn(24)+0.04f*Buff(6)); // 공격 간격
    Rect Slot(int i) // 보관과 장착 위치
    {
        return page.Area("slot"+i); // 위치별 화면 좌표
    }
    bool Move(Item it,int dest) // 이동 사전 검사
    {
        if (it.slot==dest) // 제자리 복귀
        {
            return true; // 변경 생략
        }
        if (dest>=12) // 장착 위치 검사
        {
            if (!Compatible(it,dest)) // 비교창과 동일한 제약
            {
                Tell("장착 부위 또는 방어구 종류를 확인하세요"); // 장착 실패 안내
                return false; // 취소
            }
        }
        Item prev = At(dest); // 기존 장비 확인
        if (prev!=null) // 교체 시 빈칸 확인
        {
            int free = 0; // 첫 칸부터 시작
            while (free<12 && At(free)!=null && it.slot!=free) // 비어 있는 칸 검색
            {
                free++; // 다음 칸
            }
            if (free>=12 || dest<12) // 보관 불가 검사
            {
                Tell("빈 보관 칸이 필요합니다"); // 공간 안내
                return false; // 교체 중단
            }
            prev.slot = free; // 기존 장비 보관
        }
        it.slot = dest; // 새 장비 이동
        return true; // 이동 완료
    }
}
