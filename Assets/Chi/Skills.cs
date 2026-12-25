using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    readonly float[] recast=new float[3]; // 최초 대기 시간
    readonly float[] cooldown = new float[3]; // 스킬 대기 시간
    float shield,glow,center; // 보호와 효과 시간 및 위치
    int lastSkill; // 마지막 사용 기술
    void Cast(int i) // 기술 사용
    {
        if (cleared || cooldown[i] > 0 || mode != "play") // 사용 가능 상태 검사
        {
            return; // 중복 사용 차단
        }
        var focus = Nearest(7); // 스킬 대상 탐색
        if (focus == null && i != 2) // 적 부재 확인
        {
            Tell("사거리 안에 적이 없습니다"); // 조준 실패 안내
            return; // 대기시간 유지
        }
        PlayCue(i==0?Cue.Blade:Cue.Arcane); // 기술 발동
        glow = 0.4f; // 기술 효과 시간
        lastSkill = i; // 기술 종류 기억
        center = focus?.X ?? 370; // 효과 중심
        recast[i] = cooldown[i] = (8+4*i)*(Has(7)?0.85f:1)*(SetActive(3)?0.8f:1); // 기술별 재사용 시간
        if (i == 2) // 방어 기술 확인
        {
            Ward(); // 보호 시간 설정
            center = 370; // 주인공 위치
            return; // 공격 제외
        }
        foreach (var m in mobs) // 범위 내 적 순회
        {
            if (Abs(m.x-focus.x) <= (i==0 ? role==2?4:2.5f : 3f)) // 광역 범위 확인
            {
                int dealt=Damage(Power*SpellScale*(i==0 ? 2 : 0.8f),m.armor); // 스킬 실피해
                dealt=Special(m,i,dealt); // 직업 효과 추가
                Pop(m.X,dealt.ToString(),0); // 개별 적 표시
                m.hp-=dealt; // 광역 공격 적용
                if (i==1) // 제어 기술 확인
                {
                    if (m.kind==7) // 보스 구분
                    {
                        if(roar<=2.5f) // 포효 준비 중
                        {
                            roar=15; // 이번 주기 무효
                            Tell("포효 차단 성공"); // 성공 안내
                        }
                        m.slow = Max(2,m.slow); // 보스 둔화
                    }
                    else // 일반 적 판정
                    {
                        m.stun = 2; // 이동과 공격 중단
                    }
                }
            }
        }
    }
    void Skills(float dt) // 스킬 시간과 단축키
    {
        glow -= dt; // 효과 종료 확인
        shield -= dt; // 방어 시간 차감
        for (int i=0;i<3;i++) // 스킬 순회
        {
            cooldown[i] = Max(0,cooldown[i]-dt); // 대기시간 차감
        }
        var k = Keyboard.current; // 현재 키보드
        if (k?.wKey.wasPressedThisFrame == true) // 제어 키 입력
        {
            Cast(1); // 빙결 사슬
        }
        if (k?.eKey.wasPressedThisFrame == true) // 방어 키 입력
        {
            Cast(2); // 수호 방벽
        }
        if (k != null && k.qKey.wasPressedThisFrame) // 광역 공격 입력
        {
            Cast(0); // 광역 공격 발동
        }
    }
}
