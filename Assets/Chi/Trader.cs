using UnityEngine; // 상인 화면 표시
using UnityEngine.InputSystem; // 단축키 처리
public sealed partial class Chi // 교환과 정화
{
    bool trading; // 거래 중 시간 정지
    int focusSlot; // 선택한 착용 칸
    string receipt; // 직전 거래 결과
    bool Available => mode=="play" && !touring && !choosing && !setsOpen && lesson==0 && hand==null && king==null; // 전투 중 보스 제외
    bool StoreKey() // 거래 중 입력 한정
    {
        var k=Keyboard.current; // 키 장치
        if(trading) // 창 닫기
        {
            if(k!=null && (k.escapeKey.wasPressedThisFrame || k.tKey.wasPressedThisFrame)) trading=false; // 전투 복귀
            return true; // 다른 동작 정지
        }
        if(k!=null && k.tKey.wasPressedThisFrame && Available) return StoreAction("merchant"); // 바로 열기
        return false; // 일반 입력
    }
    static readonly int[] prices={35,12,20,30}; // 회복, 철, 가루, 강화석
    static readonly string[] wares={"회복","철 +3","마력 가루 +2","강화석 +1"}; // 수령량
    int HealGain=>Mathf.Clamp(MaxHp-hp,0,25); // 실제로 채울 수 있는 체력
    int PotionFlag=>1<<((underground?4:0)+Mathf.Min(3,wave)); // 각 지역 세 웨이브와 보스 전 정비
    string Limit(int id) // 불가 사유와 결제 조건 일치
    {
        if(id==0 && (report.potions&PotionFlag)!=0) return "구매 완료"; // 중복 구매 거부
        if(id==0 && hp>=MaxHp) return "최대 체력"; // 회복 낭비 방지
        return gold<prices[id]?"골드 부족":""; // 잔액
    }
    void Purchase(int id) // 결제와 지급
    {
        if(id<0 || id>=prices.Length || Limit(id)!="") return; // 재검증
        gold-=prices[id]; // 결제
        int gain=HealGain; // 실제 회복
        if(id==0){hp+=gain; report.potions|=PotionFlag;} // 웨이브 잠금
        if(id==1) iron+=3; // 철
        if(id==2) dust+=2; // 가루
        if(id==3) stones++; // 강화석
        receipt=(id==0?"체력 +"+gain:wares[id])+"    ·    "+prices[id]+" G 사용"; // 거래 결과
        PlayCue(Cue.Coin); // 구매 효과음
    }
    bool StoreAction(string key) // 일반 명령과 분리
    {
        if(!trading) // 상점 진입
        {
            if(key!="merchant") return false; // 다른 기능
            if(Available) // 조건 충족
            {
                trading=true; focusSlot=12; showRules=false; // 착용 무기부터 표시
                receipt="장비를 고른 뒤 정화하거나 별가루를 교환하세요."; // 첫 안내
            }
            return true; // 진입 처리
        }
        if(key.StartsWith("buy") && int.TryParse(key.Substring(3),out int purchase)) Purchase(purchase); // 상품 결제
        if(key=="closeTrade") trading=false; // 복귀
        if(key.StartsWith("wear") && int.TryParse(key.Substring(4),out int i) && i>=0 && i<6) focusSlot=12+i; // 정화 대상 변경
        var it=At(focusSlot); // 현재 장비
        if(key=="cleanse" && it!=null && !it.locked && (it.magic&curses)!=0 && gold>=20) // 비용 확인
        {
            it.magic&=~curses; gold-=20; // 이로운 효과 유지
            receipt=gear[it.type].name+" 정화 완료    ·    저주 세트 조건도 갱신됐습니다."; // 적용
        }
        if(key=="refine" && report.stardust>0) // 분해 재화 사용
        {
            report.stardust--; stones+=2; receipt="별가루를 강화석 2개로 교환했습니다."; // 재료 보충
        }
        return true; // 뒤쪽 클릭 차단
    }
    void TraderView() // 두 지역 공통
    {
        page.Show("merchant",Available && !trading); page.Show("trade",trading); // 상점 표시
        if(!trading) return; // 갱신 생략
        for(int id=0;id<4;id++) // 물품 상태 갱신
        {
            string why=Limit(id); // 제한 사유
            page["buy"+id].button.interactable=why==""; // 구매 조건
            string itemName=id==0?$"체력 +{HealGain}  ·  {((report.potions&PotionFlag)==0?1:0)}회":wares[id]; // 구매 전에 회복량과 구간 잔여량 확인
            page.Label("buy"+id+"Text",itemName+"\n"+(why==""?prices[id]+" G":why)); // 가격
        }
        page.Label("stock",$"체력 {hp} / {MaxHp}     철 {iron}     가루 {dust}"); // 현재 보유량
        page.Label("funds",$"{gold:N0} G    ·    별가루 {report.stardust}    ·    강화석 {stones}"); // 자원
        page.Label("receipt",receipt); // 직전 안내
        for(int i=0;i<6;i++) // 착용 중 여섯 칸
        {
            var gearItem=At(12+i); // 실제 장비
            page.Show("worn"+i,gearItem!=null); // 빈 칸은 비워 둠
            if(gearItem!=null) page["worn"+i].image.texture=page.equipment[gearItem.type]; // 그림
            page["wear"+i].image.color=i==focusSlot-12?new Color32(255,212,111,255):new Color32(101,81,97,255); // 선택 표시
        }
        var it=At(focusSlot); // 마법 상태
        bool dirty=it!=null && (it.magic&curses)!=0; // 정화 가능
        page.Label("spellList",it==null?"빈 장비 칸":gear[it.type].name+(it.locked?"   잠금 중":"")+(it.magic==0?"\n마법 없음":Spells(it))); // 미리보기
        page.Label("cleanseText",!dirty?"저주 없음":it.locked?"잠금 해제 필요":gold<20?"골드 부족":"저주 정화    20 G"); // 거래 조건
        page["cleanse"].button.interactable=dirty && !it.locked && gold>=20; // 중복 차감 방지
        page["refine"].button.interactable=report.stardust>0; // 별가루 조건
    }
}
