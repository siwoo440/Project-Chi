using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    string Description(Item it) // 장비 옵션 확인
    {
        string title = gear[it.type].name+"  +"+it.level+"   ·   "+("일반 고급 희귀 영웅 전설".Split(' ')[it.tier]); // 이름과 등급
        string info = "가공 "+it.bonus; // 가공 보정값
        if ((it.magic&1)!=0) // 화염 확인
        {
            info += "   화염 +4"; // 화염 표시
        }
        if ((it.magic&2)!=0) // 계약 확인
        {
            info += "   공격 +20% / 체력 -1"; // 양면 효과
        }
        if ((it.magic&4)!=0) // 저주 확인
        {
            info += "   저주 공속 -15%"; // 저주 표시
        }
        string stats = it.type<20 ? "  공격 "+Rating(it)+" / "+gear[it.type].gap+"초" : ""; // 비교용 성능
        return title+stats+"\n"+gear[it.type].effect+"\n"+info; // 도움말 조합
    }
    void Tooltip(Item it,Vector2 p) // 장비 정보창
    {
        Rect r = new Rect(Clamp(p.x+24,10,830),Max(12,p.y-98),440,88); // 화면 범위 내 배치
        Panel(r,Rim(it.tier)); // 등급 테두리
        Text(r,Description(it),16,Cream); // 장비 설명
    }
}
