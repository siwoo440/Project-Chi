using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    readonly float[] cooldown = new float[3]; // 스킬 대기 시간
    float shield,glow,center; // 보호와 효과 시간 및 위치
    int lastSkill; // 마지막 사용 기술
    void Cast(int i) // 기술 사용
    {
        if (cooldown[i] > 0 || mode != "play") // 사용 가능 상태 검사
        {
            return; // 중복 사용 차단
        }
        var focus = Nearest(7); // 스킬 대상 탐색
        if (focus == null && i != 2) // 적 부재 확인
        {
            Tell("사거리 안에 적이 없습니다"); // 조준 실패 안내
            return; // 대기시간 유지
        }
        glow = 0.4f; // 기술 효과 시간
        lastSkill = i; // 기술 종류 기억
        center = focus?.X ?? 370; // 효과 중심
        cooldown[i] = 8 + 4*i; // 기술별 재사용 시간
        if (i == 2) // 방어 기술 확인
        {
            shield = 3; // 보호 시간 설정
            center = 370; // 주인공 위치
            return; // 공격 제외
        }
        foreach (var m in mobs) // 범위 내 적 순회
        {
            if (Abs(m.x-focus.x) <= (i==0 ? 2.5f : 3f)) // 광역 범위 확인
            {
                m.hp -= Damage(Power*(i==0 ? 2 : 0.8f),m.armor); // 광역 공격 적용
                if (i==1) // 제어 기술 확인
                {
                    if (m.kind==7) // 보스 구분
                    {
                        m.slow = 2; // 보스 둔화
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
    void SkillView() // 스킬 버튼과 연출
    {
        for (int i=0;i<3;i++) // 사용 가능 기술 순회
        {
            string title = i==0 ? "Q   회전 베기" : i==1 ? "W   빙결 사슬" : "E   수호 방벽"; // 기술명
            if (Button(new Rect(354+i*193,650,188,56),cooldown[i]>0 ? title[0]+"    "+cooldown[i].ToString("0.0")+"초" : "       "+title)) // 버튼 선택
            {
                Cast(i); // 기술 시전
            }
            Pic("Spells",new Rect(361+i*193,657,41,41),i/3f,0,1f/3,1); // 기술 그림
        }
        if (glow>0) // 효과 표시 중
        {
            var tint = lastSkill==0 ? Gold : Color.cyan; // 기술 색상
            Text(new Rect(center-150,130+glow*100,300,50),lastSkill==0 ? "회전 베기!" : lastSkill==1 ? "빙결 사슬!" : "수호 방벽!",26,tint); // 발동 표시
        }
    }
}
