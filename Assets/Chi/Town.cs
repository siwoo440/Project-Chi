using UnityEngine; // 게임 화면과 저장

public sealed partial class Chi : MonoBehaviour // 마을 거점
{
    static readonly string[] places={"대장간 · 영구 성장","모험가 회관 · 직업","서고 · 통합 도감","명예의 전당 · 업적","게시판 · 의뢰","성문 · 새 게임"}; // 건물 이름
    static readonly string[] routes={"growth","roles","archive","honors","quests","start"}; // 이동 경로
    int nextRole,role=-1; // 다음 도전과 현재 직업
    static readonly string[] roles={"기사","광전사","사냥꾼","마법사","대장장이","도적"}; // 여섯 직업
    static readonly int[] starters={1,2,4,5,11,0}; // 주무기
    static readonly string[] talents={"방어 +2 · 첫 방어 회복 +2","공격 +20% · 최대 체력 -10","사거리 +1 · 원거리 관통","스킬 피해 +25%","초기 철 +3 · 골드 +20","회피 +15%p · 반격 회복 +1"}; // 고유 효과
    void PickRole(int id) // 다음 도전에 적용
    {
        nextRole=id; // 선택 표시
        PlayerPrefs.SetInt(Key("chi.role"),id); // 설정 저장
        PlayerPrefs.Save(); // 즉시 반영
    }
    void BeginRole(int id) // 새 도전 전용
    {
        role=id; // 직업 고정
        At(12).type=starters[id]; // 시작 무기
        if(id==4) // 대장장이
        {
            iron+=3; // 철
            gold+=20; // 자금
        }
        hp=MaxHp; // 체력 조정
    }
    void RolesView() // 직업 선택
    {
        page.Label("facilityTitle","모험가 회관  ·  "+roles[nextRole]); // 선택 직업
        page.Label("facilityHint","직업을 선택하면 다음 새 게임에 적용됩니다"); // 시점 안내
        for(int i=0;i<6;i++) // 전원 공개
        {
            page.Show("entry"+i,true); // 이전 시설 상태 제거
            page["entry"+i].button.interactable=true; // 변경 가능
            page["medal"+i].image.texture=page["portraits"].image.texture; // 초상화 원본
            page["medal"+i].image.uvRect=new Rect(i%3/3f,i<3?0.5f:0,1f/3,0.5f); // 시작 무기
            page.Label("kit"+i,arts[i,0]+"    /    "+arts[i,1]+"    /    "+arts[i,2]); // 세 기술 소개
            page.Label("entry"+i+"Text",(i==nextRole?"[선택] ":"")+roles[i]+" · "+gear[starters[i]].name+"\n"+talents[i]); // 효과
        }
    }
    Species[] libraryWoods,libraryMine; // 서고 자료
    int shelf,leaf; // 분류와 쪽
    void ArchiveView() // 서고 목록
    {
        libraryWoods??=JsonUtility.FromJson<Bestiary>(Resources.Load<TextAsset>("Forest").text).entries; // 숲
        libraryMine??=JsonUtility.FromJson<Bestiary>(Resources.Load<TextAsset>("Mine").text).entries; // 광산
        int total=shelf==2?setNames.Length:shelf==1?names.Length:shelf==3?6:8; // 분류별 수량
        page.Label("facilityTitle","여명의 서고  ·  "+new[]{"숲 몬스터","특성","장비 세트","광산 몬스터"}[shelf]+"     "+(leaf+1)+" / "+((total+5)/6)); // 페이지
        page.Label("facilityHint","왼쪽 아래에서 분류를 바꾸고 오른쪽에서 광산의 적을 확인하세요"); // 조작
        page.Show("turn",total>6); // 한 장이면 생략
        page.Label("turnText",leaf==0?"다음 쪽":"처음으로"); // 순환
        for(int i=0;i<6;i++) // 한 장 여섯 항목
        {
            int index=leaf*6+i; // 실제 번호
            page.Show("entry"+i,index<total); // 빈 칸 숨김
            if(index>=total) continue; // 마지막 장
            if(shelf==3 && index==5) index=7; // 마지막 칸 족장
            var enemy=shelf==3?libraryMine[index]:shelf==0?libraryWoods[index]:null; // 적 정보
            string value=shelf==1?names[index]+"\n"+perks[index].Replace("\n"," ")+(index>=8?"\n<color=#7EFAD2>"+LinkNote(index,true)+"</color>":""):shelf==2?setNames[index]+"  ·  "+benefits[index]+"\n"+components[index]:enemy.name+"  ·  약점 "+(shelf==3?oreWeak[index]:weakness[index])+"\n체력 "+enemy.hp+"    공격 "+enemy.power+"    방어 "+enemy.armor; // 원본 값
            page["entry"+i].button.interactable=true; // 이전 상태 해제
            page.Label("entry"+i+"Text",value); // 설명
            if(shelf==0 || shelf==3) CreatureArt(page["medal"+i].image,index,shelf==3); // 적의 시트
            else page["medal"+i].image.texture=page.equipment[shelf==1?emblems[index]:badges[index]]; // 분류별 아이콘
        }
    }
    bool ArchiveKey(string command) // 서고 전환
    {
        if(command=="oreBook" || command=="archive" || command=="creature" || command=="perk" || command=="family") // 분류 선택
        {
            shelf=command=="oreBook"?3:command=="perk"?1:command=="family"?2:0; // 책장
            leaf=0; // 첫 쪽
            room="archive"; // 서고
            return true; // 처리 완료
        }
        if(command=="turn") // 다음 쪽
        {
            leaf=1-leaf; // 순환
            return true; // 원래 장면 유지
        }
        if(command=="armory") // 장비 도감
        {
            room=""; // 창 닫기
            Open("collection"); // 장비 목록
            return true; // 거점 복귀 보장
        }
        return false; // 기타 명령
    }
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
        if(ArchiveKey(key)) return true; // 서고
        if(key=="growth" || key=="roles" || key=="honors" || key=="quests") room=key; // 시설 열기
        else if(key=="shade" || key=="leaveRoom") room=""; // 닫기
        else if(room!="" && key.StartsWith("entry") && int.TryParse(key.Substring(5),out int id)) // 메뉴 선택
        {
            if(room=="honors" || room=="quests") Claim(room=="honors"?id:6+id); // 업적 보상
            if(room=="roles") PickRole(id); // 다음 직업
            if(room=="growth") UpgradeTown(id); // 발전
        }
        else return false; // 장면 전환 명령
        return true; // 처리 완료
    }
    void FacilityView() // 열린 화면만 표시
    {
        for(int i=0;i<6;i++) // 직업 정보 전용 줄
        {
            page.Show("kit"+i,room=="roles"); // 직업 화면
            page["entry"+i+"Text"].rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,room=="roles"?61:91); // 제목과 효과
        }
        page.Show("shelves",room=="archive"); // 서고 전용
        if(room!="") // 분류 전환 잔상 방지
        {
            for(int i=0;i<6;i++) page["medal"+i].image.uvRect=new Rect(0,0,1,1); // 원본 그림 전체
        }
        page.Show("shade",room!=""); // 배경 차단
        if(room=="") return; // 마을 전경
        if(room=="honors" || room=="quests") // 업적과 의뢰
        {
            DeedView(); // 수령 화면
            return; // 단독 표시
        }
        if(room=="archive") // 도감
        {
            ArchiveView(); // 설명
            return; // 다른 화면 생략
        }
        if(room=="roles") // 직업 시설
        {
            RolesView(); // 여섯 장
            return; // 성장 창 생략
        }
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
