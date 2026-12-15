using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    readonly Item[] reels = new Item[3]; // 최근 세 개의 결과
    float rolled; // 마지막 뽑기 시각
    void Reels() // 슬롯머신 표시
    {
        for (int i=0;i<3;i++) // 릴 세 칸 순회
        {
            var it = reels[i]; // 결과 조회
            bool spinning = it!=null && clock-rolled < 0.15f+i*0.1f; // 정지 순서
            int icon = spinning ? ((int)(clock*30)+i)%27 : it?.type ?? (i==0 ? 1 : i==1 ? 24 : 25); // 아이콘 선택
            Panel(new Rect(1030+75*i,57,70,73),it==null ? Gold : Rim(it.tier)); // 릴 테두리
            Box(new Rect(1036+75*i,63,58,60),new Color32(253,228,183,255)); // 양피지 바탕
            Pic("gear"+icon,new Rect(1039+75*i,66,52,52)); // 장비 표시
        }
    }
}
