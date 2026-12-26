using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    class Mob // 적 한 마리 정보
    {
        public float venom; // 독 단검 남은 시간
        public bool first=true,cracked; // 첫 동작과 갑옷 파괴
        public int rank; // 등장한 정예 웨이브 번호
        public bool elite=>rank!=0; // 일반 적과 구분
        public bool plating; // 첫 웨이브 전반의 추가 방어
        public bool heavy=>rank==3 && first; // 세 번째 정예의 첫 강타
        public int kind,hp,limit,power,armor; // 종류와 전투 수치
        public float x,speed,delay,stun,slow,burn,chill,weak,flash; // 거리와 효과 시간
        public float reach = 1.15f; // 공격 거리
        public float retreat; // 적의 공격 후 복귀 시간
        public float RestX => 370+x*72+(kind==7 ? 116 : 66)*Clamp01((7-x)/(7-reach)); // 그림 크기에 맞춘 대치 간격
        public float X // 타격 동작을 반영한 표시 위치
        {
            get // 실제 공격 거리와 그림 이동 분리
            {
                float approach = x<=reach && stun<=0 && delay>0 ? 1-delay/WindupTime : 0; // 피해 직전 접근
                float t = Max(approach,retreat/ReturnTime); // 접근과 복귀 중 현재 동작
                return RestX-SmoothStep(0,kind==7 ? 66 : 56,t); // 주인공 방향 돌진과 후퇴
            }
        }
    }
    readonly List<Mob> mobs = new List<Mob>(); // 현재 적
    void Spawn(int kind,float x) // 적 등장
    {
        var m = new Mob(); // 개별 적 생성
        m.kind = kind; // 그림 번호
        var data = species[kind]; // 적 수치 선택
        m.hp = m.limit = LevelHealth(data.hp,difficulty); // 체력 설정
        m.speed = data.speed; // 접근 속도
        m.power = LevelPower(data.power,difficulty); // 기본 공격력
        m.armor = data.armor; // 기본 방어력
        m.x = x; // 시작 거리
        mobs.Add(m); // 목록 등록
    }
    static readonly string[] tactics={"돌진","도약","분쇄","기습","갑옷","돌진","도약","강타"}; // 광산 적 대응
    float Pace(Mob m)=>SpeciesPace(m)*(m.rank==2 && m.x>3 && m.x<=6?1.5f:1); // 중거리에서만 돌진 가속
    float SpeciesPace(Mob m) // 종별 접근 주기
    {
        if(!underground) return m.kind==4 && m.x<3?3:1; // 숲늑대
        return m.kind switch // 광산
        {
            0 or 5=>m.x<3?1.35f:1, // 오크 돌진
            1 or 6=>m.x>3 && m.x<5?1.65f:1, // 도약
            3=>m.x>5?0.92f:1.3f, // 미믹 기습
            _=>1 // 일반 접근
        };
    }
    int OpeningForce(Mob m)=>(underground && m.kind==2 && m.first?3:0)+(m.heavy?3:0); // 트롤과 정예의 첫 공격은 각각 가산
    float WarningTime(Mob m)=>m.heavy?1.45f:underground && m.kind==2?1.25f:0.6f; // 트롤 공격 대비
    void Advance(float dt) // 적 접근
    {
        foreach (var m in mobs) // 화면 속 적 순회
        {
            m.retreat = Max(0,m.retreat-dt); // 타격 후 제자리 복귀
            m.chill -= dt; // 냉기 시간 감소
            if (m.burn>0) // 화상 확인
            {
                float before = m.burn; // 직전 남은 시간
                m.burn = Max(0,m.burn-dt); // 화상 경과
                int tick=2*(CeilToInt(before)-CeilToInt(m.burn)); // 화상 간격
                if(tick>0) // 실제 적용 시점
                {
                    Pop(m.X,tick.ToString(),0); // 화상 표시
                    m.hp-=tick; // 지속 피해 적용
                } // 매초 화상 피해
            }
            if(m.venom>0) // 중독은 화상과 별개
            {
                int seconds=CeilToInt(m.venom); m.venom=Max(0,m.venom-dt); // 경과
                int tick=(seconds-CeilToInt(m.venom))*2; // 초당 2
                if(tick>0){m.hp-=tick; Pop(m.X,tick.ToString(),0);} // 피해
            }
            m.weak -= dt; // 방어 약화 시간
            m.flash -= dt; // 피격 색상 시간
            m.stun -= dt; // 기절 시간 차감
            m.slow -= dt; // 둔화 시간 차감
            if (m.stun > 0 || m.hp <= 0) // 행동 가능 여부
            {
                continue; // 행동 생략
            }
            float elapsed = dt*(m.slow>0 ? 0.7f : m.chill>0 ? 0.8f : 1); // 둔화 반영
            if(m.plating && m.hp*2<=m.limit) // 체력 절반부터 추가 방어 해제
            {
                m.armor=Max(0,m.armor-2); m.plating=false; // 중복 해제 방지
                Pop(m.X,"철갑 해제",1); // 전투 중 상태 변경 안내
            }
            if(underground && m.kind==4 && !m.cracked && m.hp*2<=m.limit) // 갑옷 붕괴
            {
                m.cracked=true; m.armor=Max(0,m.armor-4); Pop(m.X,"방어 -4",1); // 한 번만
            }
            if (m.x>m.reach) // 접근 단계
            {
                m.delay = m.heavy?1.45f:m.kind==7 ? 1.4f : underground && m.kind==2 ? 1.3f : underground && m.kind==3 && m.first?0.5f:0.65f; // 공격 전조 시간
            }
            m.delay -= elapsed; // 다음 공격까지 대기
            if (m.x <= m.reach && m.delay <= 0) // 타격 거리와 시간 확인
            {
                m.retreat = ReturnTime; // 타격 지점에서 복귀 시작
                int beforeHit = hp; // 회피 확인용 체력
                int force=OpeningForce(m); // 예고가 끝난 첫 공격만 추가 피해
                Hurt(m.power+force,species[m.kind].name); m.first=false; // 주인공 피해 적용
                if (hp<beforeHit && !underground && m.kind==6) // 숲 거미 공격 적중
                {
                    poison = 5; // 중독 적용
                }
                if (hp<beforeHit && !underground && m.kind==5) // 광부 덫 적중
                {
                    trap = 3; // 공격 속도 감소
                }
                m.delay = species[m.kind].period; // 다음 공격 준비
            }
            m.x = Max(m.reach,m.x-m.speed*elapsed*Pace(m)); // 공격 거리에서 정지
        }
    }
}
