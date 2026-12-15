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
        public int kind,hp,limit,power,armor; // 종류와 전투 수치
        public float x,speed,delay,stun,slow,burn,chill,weak,flash; // 거리와 효과 시간
        public float reach = 1.15f; // 공격 거리
        public float X => 370 + x * 72; // 화면 위치
    }
    readonly List<Mob> mobs = new List<Mob>(); // 현재 적
    void Spawn(int kind,float x) // 적 등장
    {
        var m = new Mob(); // 개별 적 생성
        m.kind = kind; // 그림 번호
        var data = species[kind]; // 적 수치 선택
        m.hp = m.limit = data.hp; // 체력 설정
        m.speed = data.speed; // 접근 속도
        m.power = data.power; // 기본 공격력
        m.armor = data.armor; // 기본 방어력
        m.x = x; // 시작 거리
        mobs.Add(m); // 목록 등록
    }
    void Advance(float dt) // 적 접근
    {
        foreach (var m in mobs) // 화면 속 적 순회
        {
            m.chill -= dt; // 냉기 시간 감소
            if (m.burn>0) // 화상 확인
            {
                float before = m.burn; // 직전 남은 시간
                m.burn = Max(0,m.burn-dt); // 화상 경과
                m.hp -= 2*(CeilToInt(before)-CeilToInt(m.burn)); // 매초 화상 피해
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
            if (m.x>m.reach) // 접근 단계
            {
                m.delay = m.kind==7 ? 1.4f : 0.65f; // 공격 전조 시간
            }
            m.delay -= elapsed; // 다음 공격까지 대기
            if (m.x <= m.reach && m.delay <= 0) // 타격 거리와 시간 확인
            {
                int beforeHit = hp; // 회피 확인용 체력
                Hurt(m.power); // 주인공 피해 적용
                if (hp<beforeHit && m.kind==6) // 숲 거미 공격 적중
                {
                    poison = 5; // 중독 적용
                }
                if (hp<beforeHit && m.kind==5) // 광부 덫 적중
                {
                    trap = 3; // 공격 속도 감소
                }
                m.delay = species[m.kind].period; // 다음 공격 준비
            }
            m.x = Max(m.reach,m.x-m.speed*elapsed*(m.kind==4 && m.x<3 ? 3 : 1)); // 공격 거리에서 정지
        }
    }
    void DrawMobs() // 적 표시
    {
        foreach (var m in mobs) // 등장한 적 순회
        {
            if (m.delay<=0.6f && m.x<=m.reach) // 공격 임박
            {
                Text(new Rect(m.X-50,176,100,41),"!",30,Gold); // 전조 표시
            }
            Bar(new Rect(m.X-38,224,76,8),m.hp/(float)m.limit,Color.red); // 적 체력 비율
            float bob = Abs(Sin(clock*9+m.x))*5+(m.kind==3 ? 30+Sin(clock*6)*12 : m.kind==4 && m.x>1.2f && m.x<3 ? 26 : 0); // 발걸음 높이
            GUI.color = m.flash>0 ? new Color(1,0.5f,0.5f) : m.stun>0 ? Color.cyan : Color.white; // 상태 표시
            Pic("mob"+m.kind,m.kind==7 ? new Rect(m.X-139,143-bob,280,280) : new Rect(m.X-63,239-bob,126,126)); // 적 위치에 그림 표시
            GUI.color = Color.white; // 색상 복귀
        }
    }
}
