using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    Rect Bin => page.Area("bin"); // 폐기구 위치
    string YieldText(Item it) => it.tier switch // 확정 보상
    {
        0=>"철 1",1=>"철 2",2=>"가루 1",3=>"강화석 1",_=>"강화석 1 · 별가루 1" // 등급별 재료
    };
    void Salvage(Item it) // 동일 아이템의 중복 회수 방지
    {
        if(it==null || it.locked || it.remaining>0 || !items.Remove(it)) return; // 소유 검사
        if(it.tier<2) iron+=it.tier+1; // 일반과 고급
        if(it.tier==2) dust++; // 희귀
        if(it.tier>=3) stones++; // 영웅 이상
        if(it.tier==4) report.stardust++; // 전설 부산물
        report.salvaged++; // 별도 집계
        Tell("분해 완료  ·  "+YieldText(it)); // 결과
    }
    int lost; // 폐기 횟수
}
