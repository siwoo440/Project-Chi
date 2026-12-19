using UnityEngine; // 게임 화면과 저장

public sealed partial class Chi : MonoBehaviour // 마을 거점
{
    static readonly string[] places={"대장간 · 영구 성장","모험가 회관 · 설정","서고 · 장비 도감","명예의 전당 · 제작진","게시판 · 조작 실습","성문 · 새 게임"}; // 건물 이름
    static readonly string[] routes={"growth","options","collection","credits","practice","start"}; // 이동 경로
    string room=""; // 마을 시설 화면
    static readonly string[] projects={"비상 금고","광석 창고","마력 도서관"}; // 시설별 성장
    static readonly string[] extras={"초기 골드 +15","초기 철 +1","초기 마력 가루 +1"}; // 단계 효과
    int[] growth=new int[3]; // 영구 단계
    void LoadGrowth() // 저장 복구
    {
        for(int i=0;i<3;i++) growth[i]=Mathf.Clamp(PlayerPrefs.GetInt(Key("chi.rank"+i)),0,3); // 상한 적용
    }
    void UpgradeTown(int id) // 왕관 조각 사용
    {
        if(id>=3 || growth[id]>=3 || tokens<1) return; // 비용과 상한 확인
        tokens--; // 한 개 차감
        growth[id]++; // 단계 반영
        PlayerPrefs.SetInt(Key("chi.rank"+id),growth[id]); // 변경 단계
        SaveMeta(); // 비용과 함께 저장
    }
    bool Facility(string key) // 마을 내부 클릭
    {
        if(key=="growth") room=key; // 시설 열기
        else if(key=="shade" || key=="leaveRoom") room=""; // 닫기
        else if(room!="" && key.StartsWith("entry") && int.TryParse(key.Substring(5),out int id)) // 메뉴 선택
        {
            if(room=="growth") UpgradeTown(id); // 발전
        }
        else return false; // 장면 전환 명령
        return true; // 처리 완료
    }
    void FacilityView() // 열린 화면만 표시
    {
        page.Show("shade",room!=""); // 배경 차단
        if(room=="") return; // 마을 전경
        page.Label("facilityTitle","대장간  ·  영구 성장      왕관 조각 "+tokens); // 비용 정보
        page.Label("facilityHint","한 단계에 왕관 조각 1개  ·  다음 새 도전부터 적용"); // 적용 시점
        for(int i=0;i<6;i++) // 시설 항목
        {
            page.Show("entry"+i,i<3); // 성장 세 항목
            if(i>=3) continue; // 나머지 숨김
            page["entry"+i].button.interactable=growth[i]<3 && tokens>0; // 구매 가능
            page["medal"+i].image.texture=page.equipment[new[]{24,11,5}[i]]; // 아이콘
            page.Label("entry"+i+"Text",projects[i]+"   "+growth[i]+" / 3\n"+extras[i]); // 안내
        }
    }
    void TownView() // 마을 안내
    {
        FacilityView(); // 시설 표시
        for(int i=0;i<6;i++) page.Label("houseName"+i,places[i]); // 건물 명판
    }
}
