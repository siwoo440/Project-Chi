using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    int bookTab,bookItem=1,bookTier,bookLevel; // 도감의 분류와 선택 및 예상 등급
    bool bookChanged; // 화면 변경 확인
    static readonly string[] Grades = "일반 고급 희귀 영웅 전설".Split(' '); // 합성 등급 순서
    static readonly string[] Groups = "전체 무기 장비 장신구".Split(' '); // 도감 분류
    static int Category(int index) // 아이템별 탭 구분
    {
        return Weapon(index) ? 1 : index<25 ? 2 : 3; // 무기와 장비 및 장신구
    }
    void Browse(int index) // 아이템 상세 보기
    {
        bookItem = index; // 현재 아이템 선택
        bookTier = bookLevel = 0; // 기본 수치부터 비교
    }
    void BookAction(string key) // 도감 버튼 처리
    {
        if (key.StartsWith("gear")) // 아이템 선택
        {
            Browse(int.Parse(key.Substring(4))); // 소비 없이 열람
        }
        else if (key.StartsWith("tab")) // 분류 선택
        {
            bookTab = int.Parse(key.Substring(3)); // 목록 분류 변경
            if (bookTab!=0 && Category(bookItem)!=bookTab) // 현재 아이템이 필터 밖인지 검사
            {
                Browse(bookTab==1 ? 0 : bookTab==2 ? 20 : 25); // 해당 분류의 첫 아이템
            }
        }
        else if (key=="combineUp" || key=="combineDown") // 합성 미리보기
        {
            bookTier = Clamp(bookTier+(key=="combineUp" ? 1 : -1),0,Grades.Length-1); // 한 단계 이동
        }
        else if ((key=="enhanceUp" || key=="enhanceDown") && Weapon(bookItem)) // 무기 강화 미리보기
        {
            bookLevel = Clamp(bookLevel+(key=="enhanceUp" ? 1 : -1),0,5); // 최대 강화 제한
        }
        else if (key=="unlock" && Weapon(bookItem) && !Unlocked(bookItem) && tokens>0) // 해금 버튼과 비용 확인
        {
            tokens--; // 왕관 조각 사용
            unlocks |= 1<<bookItem; // 영구 해금
            SaveMeta(); // 다음 도전용 목록 저장
        }
        bookChanged = true; // 다음 화면 갱신
    }
    void Highlight(string button,string face,bool current) // 선택 표시
    {
        if(button.StartsWith("tab")) // 분류 버튼은 금속 장식으로 표시
        {
            var skin=page[button].rect.GetComponent<ForgeButton>(); // 저장된 테마
            if(skin!=null){skin.Mark(current);return;} // 선택을 색으로 구분
        }
        page[button].image.color = current ? new Color32(255,214,107,255) : new Color32(150,106,84,255); // 테두리 강조
        page[face].image.color = current ? new Color32(122,58,31,255) : new Color32(54,38,57,255); // 선택한 칸만 밝게 표시
    }
    void BookView() // 도감 목록 갱신
    {
        if (!bookChanged) // 선택 변화 확인
        {
            return; // 이전 화면 유지
        }
        bookChanged = false; // 변경 처리 시작
        int count = 0; // 보이는 항목 수
        for (int i=0;i<4;i++) // 네 분류 표시
        {
            Highlight("tab"+i,"tabFace"+i,bookTab==i); // 활성 탭 표시
        }
        for (int i=0;i<gear.Length;i++) // 장비 전체 순회
        {
            string id = "gear"+i; // 저장된 카드 이름
            bool shown = bookTab==0 || Category(i)==bookTab; // 분류 조건 검사
            page.Show(id,shown); // 해당 카드 표시
            if (!shown) // 다른 분류
            {
                continue; // 숨은 항목 제외
            }
            page[id].rect.anchoredPosition = page["gear"+count].origin; // 앞쪽 빈 칸부터 배치
            count++; // 표시 개수 증가
            Highlight(id,"cardFace"+i,bookItem==i); // 선택한 카드 강조
            bool active = Unlocked(i); // 기본 제공과 영구 해금 여부
            string summary = !active ? "잠김" : Weapon(i) ? "공격 "+gear[i].power : i<25 ? "방어구" : "장신구"; // 짧은 정보
            page.Label(id+"Text",gear[i].name+"\n"+summary); // 이름과 상태
            page["icon"+i].image.color = active || bookItem==i ? Color.white : new Color32(151,146,164,255); // 잠긴 항목 구분
        }
        page.Label("quantity",Groups[bookTab]+"   "+count+"종"); // 현재 분류 수
        page.Label("tokens","왕관 조각   "+tokens+"개"); // 보유량
        BookDetails(); // 선택한 정보 갱신
    }
    void BookDetails() // 아이템 그림과 상세 수치
    {
        int i = bookItem; // 선택 번호
        var data = gear[i]; // 기본 능력
        bool weaponType = Weapon(i); // 무기 판정
        bool armor = i>=20 && i<25; // 방어구 판정
        bool locked = weaponType && !Unlocked(i); // 해금 가능 여부
        page["preview"].image.texture = page.equipment[i]; // 확대 그림
        page.Label("itemName",data.name); // 그림 아래 이름
        page.Label("type",weaponType ? data.reach>=4 ? "원거리 무기" : "근접 무기" : armor ? "장비  ·  방어구" : "장신구"); // 세부 종류
        page.Label("state",i>=27?"광산 전용":locked ? "잠김" : data.initial ? "기본 제공" : "해금 완료"); // 해금 상태
        page.Label("properties",weaponType ? $"공격 간격 {data.gap:0.00}초   ·   사거리 {data.reach:0.##}칸" : armor ? "착용   ·   서로 다른 방어구 3개" : "착용   ·   장신구 2개"); // 간격과 사거리 또는 착용 한도
        page.Label("ability",data.effect); // 장착 효과
        page.Show("guidance",!locked); // 선택 안내
        page.Show("unlock",locked); // 해금 버튼 표시
        page.Show("unlockNote",locked); // 비용 안내
        page["unlock"].button.interactable = locked && tokens>0; // 조각 부족 시 차단
        page.Label("unlockNote",tokens>0 ? "해금하면 다음 도전부터 등장합니다." : "고블린 왕을 처치해 조각을 모으세요."); // 재화 획득 방법
        page.Label("combineValue",Grades[bookTier]); // 가상 합성 결과
        page.Label("enhanceValue",weaponType ? "+"+bookLevel : "대상 아님"); // 강화 적용 범위
        page["combineDown"].button.interactable = bookTier>0; // 최저 등급 제한
        page["combineUp"].button.interactable = bookTier<Grades.Length-1; // 최고 등급 제한
        page["enhanceDown"].button.interactable = weaponType && bookLevel>0; // 강화 최저 제한
        page["enhanceUp"].button.interactable = weaponType && bookLevel<5; // 강화 최대 제한
        page.Label("measure",weaponType ? "공격력  ·  기본 → 예상" : armor ? "방어력  ·  기본 → 예상" : "고유 효과  ·  기본 → 예상"); // 비교할 능력
        if (!weaponType && !armor) // 장신구의 고정 효과
        {
            string stat = i==25 ? "+5%" : "+10"; // 반지와 목걸이 수치
            page.Label("numbers",stat+"    →    "+stat); // 등급별 동일 수치
            page.Label("change","장신구는 등급에 따른 수치 변화 없음"); // 증가량 안내
        }
        else // 무기 또는 방어구 수치
        {
            var preview = new Item(); // 보유 목록과 분리한 임시 장비
            preview.type = i; // 선택한 종류 적용
            int basic = weaponType ? Rating(preview) : ArmorDefense(preview); // 일반 등급 기준
            preview.tier = bookTier; // 미리보기 등급
            int afterTier = weaponType ? Rating(preview) : ArmorDefense(preview); // 등급 적용 수치
            preview.level = weaponType ? bookLevel : 0; // 미리보기 강화
            int result = weaponType ? Rating(preview) : afterTier; // 전투 공식과 동일한 수치
            page.Label("numbers",$"{basic}    →    {result}     (+{result-basic})"); // 기준과 최종 수치
            page.Label("change",weaponType ? $"합성 +{afterTier-basic}     ·     강화 +{result-afterTier}" : $"합성 +{afterTier-basic}     ·     강화는 무기 전용"); // 증가분 분리
        }
        page.Label("rule","같은 종류·등급 2개 → 한 등급 상승\n미리보기에는 장비와 재화가 들지 않습니다."); // 실제 소비 없는 예상치
    }
}
