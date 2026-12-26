using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    float invincible; // 피격 무적 시간
    float Evade => Min(0.6f,(role==5?0.2f:0.05f)+0.03f*Worn(23)+0.02f*Buff(3)+(role==2 && shield>0?0.25f:0)); // 회피율 상한
    int hp; // 현재 체력
    int MaxHp => FloorToInt((120+6*Buff(2)-(role==1?10:0)+10*Worn(26)-(weapon==9 ? 10 : 0))*(Has(3)?0.85f:1)); // 최대 체력
    int Guard => Max(0,ArmorValue()+Buff(1)+(role==0?2:0)-(Magic(32)?2:0)); // 기본 방어력
    static int Damage(float power,int armor) // 방어력 반영
    {
        return Max(1,FloorToInt(power)-FloorToInt(Max(0,armor)*0.6f)); // 최소 피해 보장
    }
    void Hurt(int amount,string source="공격") // 주인공 피격
    {
        if (invincible > 0 || hp<=0) // 무적과 사망 검사
        {
            return; // 피해 제외
        }
        if (Rng.value < Evade) // 자동 회피 판정
        {
            report.dodges++; // 회피 기록
            if(role==5) riposte=true; // 회피 성공
            PlayCue(Cue.Dodge); // 회피음
            Pop(370+HeroStep,"회피",3); // 성공 안내
            return; // 피해 무효화
        }
        PlayCue(Cue.Hit); // 피격음
        int before=hp; // 실제 감소량 측정
        invincible = 0.35f; // 피격 직후 보호
        hp = Max(0,hp-Max(1,FloorToInt(Damage(amount,Guard)*(shield>0 ? WardRatio : 1)))); // 피해만큼 체력 감소
        report.taken+=before-hp; RecordInjury(before-hp,source); // 실제 피격 피해
        Pop(370+HeroStep,"-"+(before-hp),2); // 방어와 방벽 반영
        RecoverOnGuard(); // 피해와 회복 기록 분리
        if (hp == 0) // 패배 확인
        {
            Defeat(); // 진행 중단
        }
    }
}
