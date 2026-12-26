using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    bool riposte; // 도적이 회피한 다음 타격
    int fired,hits; // 공격을 시작한 무기와 연속 횟수
    float firedRange; // 공격 시작 사거리
    Mob previous; // 직전 공격 대상
    void Impact() // 타격 결과 계산
    {
        if (target.hp<=0) // 대상 사망 검사
        {
            return; // 빈 공격 종료
        }
        hits = previous==target ? hits+1 : 1; // 같은 대상 기록
        previous = target; // 연속 공격 기준
        int count = fired==8 || fired==28 || fired==14 || fired==17 ? 3 : fired==3 || fired==10 || fired==13 ? 2 : 1; // 최대 타격 수
        if(Magic(8) && ++siphon%4==0) hp=Min(MaxHp,hp+2); // 흡혈은 주 대상 명중 네 번만 집계
        int initial=target.hp; // 첫 대상 체력
        if(role==5) // 도적 연타
        {
            pending+=hits%3==0?6:0; // 같은 적 세 번째 공격 추가 피해
            if(riposte) // 첫 유효 명중에서 반격
            {
                pending+=Max(6,Power); // 반격 피해
                if(hp>0 && hp<MaxHp){hp++; Pop(370+HeroStep,"회복 +1",3);} // 반격에 성공하면 한 칸 회복
            }
            riposte=false; // 공격 한 번에 소모
        } // 추가 타격까지 합산
        target.hp -= EffectiveHit(pending,fired,target.kind); // 주 대상 피해
        target.flash = 0.16f; // 명중 표시
        foreach (var m in mobs) // 추가 대상 확인
        {
            if (count>1 && m!=target && m.x<=firedRange && m.hp>0) // 범위와 대상 수 검사
            {
                int before=m.hp; // 광역 타격 전 상태
                m.hp -= EffectiveHit(Max(1,pending+FloorToInt(target.armor*0.6f)-FloorToInt(m.armor*0.6f)),fired,m.kind); // 대상별 방어 보정
                m.flash = 0.16f; // 피격 표시
                RecordStrike(before,m.hp); // 추가 대상 기여
                Pop(m.X,(before-m.hp).ToString(),critical?1:0); // 보조 대상 수치
                count--; // 남은 인원
            }
        }
        switch (fired) // 무기별 고유 효과
        {
            case 5: // 마법 지팡이
            target.hp -= Rng.value<0.2f ? 4 : 0; // 추가 마법 피해
            break; // 판정 종료
            case 16: // 연사 활
            target.hp -= hits%4==0 ? pending : 0; // 네 번째 추가 사격
            break; // 판정 종료
            case 18: // 불꽃 지팡이
            if (Rng.value<0.25f) // 화상 추첨
            {
                target.burn = 4; // 화상 시간
            }
            break; // 판정 종료
            case 19: // 냉기 지팡이
            if (Rng.value<0.2f) // 둔화 추첨
            {
                target.chill = 3; // 냉기 지속 시간
            }
            break; // 판정 종료
            case 0: // 낡은 단검
            target.hp -= hits%4==0 ? 4 : 0; // 연속 추가 피해
            break; // 판정 종료
            case 7: // 강철 장검
            target.hp -= hits%3==0 ? 6 : 0; // 세 번째 추가 피해
            break; // 판정 종료
            case 2: // 도끼
            target.hp -= Rng.value<0.2f ? 6 : 0; // 추가 피해 추첨
            break; // 판정 종료
            case 11: // 전투 망치
            if (target.kind!=7 && Rng.value<0.15f) // 기절 가능 확인
            {
                target.stun = Max(1,target.stun); // 일반 적 기절
            }
            break; // 판정 종료
            case 12: // 철제 철퇴
            if (Rng.value<0.2f) // 약화 추첨
            {
                target.weak = 3; // 방어 감소 시간
            }
            break; // 판정 종료
        }
        RecordStrike(initial,target.hp); // 주 대상 기여
        Pop(target.X,(initial-target.hp).ToString(),critical?1:0); // 주 대상 최종 피해
    }
}
