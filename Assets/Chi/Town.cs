using UnityEngine; // 게임 화면과 저장

public sealed partial class Chi : MonoBehaviour // 마을 거점
{
    static readonly string[] places={"대장간 · 장비 도감","모험가 회관 · 설정","서고 · 플레이 방법","명예의 전당 · 제작진","게시판 · 조작 실습","성문 · 새 게임"}; // 건물 이름
    static readonly string[] routes={"collection","options","help","credits","practice","start"}; // 이동 경로
    void TownView() // 마을 안내
    {
        for(int i=0;i<6;i++) page.Label("houseName"+i,places[i]); // 건물 명판
    }
}
