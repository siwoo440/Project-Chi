using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    float invincible; // 피격 무적 시간
    float Evade => Min(0.6f,0.05f+0.03f*Worn(23)); // 회피율 상한
    int hp; // 현재 체력
    int MaxHp => 120+10*Worn(26)-(weapon==9 ? 10 : 0); // 최대 체력
    int Guard => ArmorValue(); // 기본 방어력
    static int Damage(float power,int armor) // 방어력 반영
    {
        return Max(1,FloorToInt(power)-FloorToInt(Max(0,armor)*0.6f)); // 최소 피해 보장
    }
    void Hurt(int amount) // 주인공 피격
    {
        if (invincible > 0 || hp<=0) // 무적과 사망 검사
        {
            return; // 피해 제외
        }
        if (Rng.value < Evade) // 자동 회피 판정
        {
            Tell("회피!"); // 성공 안내
            return; // 피해 무효화
        }
        invincible = 0.35f; // 피격 직후 보호
        hp = Max(0,hp-Max(1,FloorToInt(Damage(amount,Guard)*(shield>0 ? 0.4f : 1)))); // 피해만큼 체력 감소
        if (hp == 0) // 패배 확인
        {
            mode = "dead"; // 진행 중단
        }
    }
    void Bar(Rect r,float ratio,Color c) // 비율 막대
    {
        Box(r,Ink); // 빈 막대
        Box(new Rect(r.x+2,r.y+2,(r.width-4)*Clamp01(ratio),r.height-4),c); // 남은 양 표시
    }
    void HealthView() // 전투 정보
    {
        Panel(new Rect(16,14,288,72),Gold); // 체력창
        Text(new Rect(30,19,260,25),"왕국 외곽 숲   ·   회피 "+RoundToInt(Evade*100)+"%",17,Gold); // 지역 안내
        Bar(new Rect(28,46,264,29),hp/(float)MaxHp,new Color32(202,52,64,255)); // 현재 체력 비율
        Text(new Rect(28,46,264,29),hp+" / "+MaxHp+(shield>0 ? "   방벽" : ""),17,Cream); // 남은 체력
    }
}
