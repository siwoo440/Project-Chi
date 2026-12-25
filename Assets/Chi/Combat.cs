using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    bool Magic(int flag) // 착용 효과 확인
    {
        return items.Exists(it=>it.slot>=12 && it.slot<18 && (it.magic&flag)!=0); // 장착 위치만 계산
    }
    Mob target; // 공격 대기 대상
    float nextHit,windup; // 공격 주기와 준비 시간
    int pending; // 시작 시점의 피해
    Mob Nearest(float range) // 가장 가까운 적 검색
    {
        Mob best = null; // 선택 초기화
        foreach (var m in mobs) // 살아 있는 적 검색
        {
            if (m.hp > 0 && m.x <= range && (best == null || m.x < best.x)) // 사거리와 우선순위 비교
            {
                best = m; // 최근접 적 갱신
            }
        }
        return best; // 검색 결과
    }
    static int Stance(int id) => id switch // 무기 계열과 동작 행
    {
        4 or 15 or 16 or 17=>0,5 or 18 or 19=>1,2 or 10 or 11 or 12 or 27=>2,3 or 13 or 14 or 28=>3,_=>-1 // 기본 검
    };
    int StrikePower => weapon==1 ? RoundToInt(Power*1.05f) : Power; // 철검 효과를 정수 피해로 환산
    float BaseDps => (FloorToInt(StrikePower*MagicScale)+(Magic(1)?4:0)+CurseBonus)*(Magic(4)?0.85f:1)/Interval; // 방어력과 치명타 제외
    void Fight(float dt) // 자동 전투
    {
        nextHit -= dt; // 공격 간격 차감
        swing -= dt; // 공격 동작 진행
        windup -= dt; // 공격 준비 진행
        if (target != null && windup <= 0) // 타격 순간
        {
            Impact(); // 기록한 피해 적용
            target = null; // 대상 해제
        }
        Defeated(); // 쓰러진 적 제거
        if (nextHit > 0 || target != null) // 공격 중 확인
        {
            return; // 다음 기회 대기
        }
        target = Nearest(Reach); // 근접 적 탐색
        if (target == null) // 대상 부재 확인
        {
            return; // 적 접근 대기
        }
        fired = weapon; // 발사 무기 보존
        PlayCue(Stance(fired)==1?Cue.Arcane:Reach>=4?Cue.Wood:Cue.Blade); // 무기 기록
        firedRange = Reach; // 사거리 기록
        pending = Damage(StrikePower*(fired==15 && target.x>4 ? 1.15f : 1)*MagicScale,target.armor-2*Buff(5)-(role==2 && Stance(fired)==0?2:0)-(fired==27?5:0)-(target.weak>0 ? 2 : 0))+(Magic(1) ? 4 : 0); // 옵션 적용
        if(Magic(16) && gold>0) gold--; // 탐욕의 공격 비용
        if (Magic(2)) // 피의 계약 확인
        {
            hp = Max(1,hp-1); // 체력 소모
        }
        critical=Rng.value < CritRate; // 실제 치명 판정 기록
        if (critical) // 치명타 확률 검사
        {
            pending = FloorToInt(pending*(fired==9 ? 1.75f : 1.5f)); // 치명타 피해
        }
        pending+=CurseBonus; // 치명타 계산 후 고정 피해 추가
        nextHit = Interval*(trap>0 ? 1.3f : 1)/(Magic(4) ? 0.85f : 1); // 다음 공격 시각
        float contact = target.kind==7 ? 138 : 84; // 보스와 일반 적의 그림 크기 보정
        stepDistance = firedRange>=4 ? 0 : Clamp(target.RestX-370-contact,36,126); // 근접 무기만 타격 지점까지 전진
        windup = WindupTime; // 타격 준비
        swing = SwingTime; // 공격 후 원위치 복귀
    }
}
