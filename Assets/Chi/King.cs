using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    float roar; // 포효 주기
    float summon,slam; // 부하 소환과 광역 공격 대기
    Mob king; // 보스 객체
    bool phaseTwo; // 두 번째 단계
    void Boss(float dt) // 보스전 진행
    {
        if (king==null && spawnTime<=0) // 정비 종료
        {
            Spawn(7,10); // 보스 단독 등장
            roar=12; // 진입 유예
            king = mobs[0]; // 보스 기록
            collapse=11; // 낙석 대기
            Tell(species[7].name+" 등장!"); // 등장 안내
        }
        if (king==null || king.hp<=0) // 전투 가능 확인
        {
            return; // 대기
        }
        if(underground && king.x<=6) CaveAttack(dt); // 광산 패턴
        if(king.x<=6) roar-=dt; // 제어 가능한 거리
        if(roar<=0) // 차단 실패
        {
            trap=Max(trap,4); // 공격 간격 증가
            Tell("포효  ·  4초간 공격 지연"); // 실패 안내
            roar=15; // 재충전
        }
        if (!phaseTwo && king.hp<=king.limit/2) // 한 번만 전환
        {
            summon = 0; // 첫 부하 등장
            slam = 4; // 첫 강타 시간
            phaseTwo = true; // 강화 단계 진입
            Tell(species[7].name+" 분노!"); // 위험 안내
        }
        if (phaseTwo) // 보스 전용 행동
        {
            summon -= dt; // 소환 시간 경과
            slam -= dt*(king.slow>0 ? 0.7f : 1); // 제어 효과 반영
            if (summon<=0 && mobs.Count-1<6) // 일반 적 여섯 마리 제한
            {
                Spawn(1,7); // 칼잡이 소환
                summon = 6; // 다음 소환
            }
            if (slam<=0) // 강타 발동
            {
                tremor=clock+0.24f; // 강타 순간 배경 진동
                Hurt(24,species[7].name+" 강타"); // 범위 피해
                slam = 9; // 다음 강타
            }
        }
    }
}
