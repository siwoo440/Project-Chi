using UnityEngine; // 게임 화면과 수치 계산
using static UnityEngine.Mathf; // 범위와 반올림 처리

public sealed partial class Chi : MonoBehaviour // 전투 세션 공유
{
    static readonly string[] names={"숙련된 대장장이","행운의 손","정밀한 기계","피의 계약","재활용의 달인","무모한 강화","쌍둥이 모루","시간의 축복","철광맥","강화석 주머니","마력의 샘","행상인의 지갑"}; // 이번 도전 특성
    static readonly string[] perks={"새 작업 시간 -30%","희귀 이상 확률 +8%p","레일 속도 -20%","공격 +30%\n최대 체력 -15%","직접 폐기 시 35%로\n철 1개 회수","성공 +5%p\n+5 실패 시 파손 70%","대장간 두 번째\n작업 칸 개방","새 스킬 대기 시간 -15%","즉시 철 +3","즉시 강화석 +2","즉시 마력 가루 +2","즉시 골드 +30"}; // 선택 정보
    static readonly int[] emblems={11,25,23,9,24,18,2,26,27,24,5,22}; // 카드 그림
    static readonly int[] partners={8,11,-1,-1,-1,9,-1,10,0,5,7,1}; // 서로 연결된 특성의 번호
    static readonly string[] pairNames={"철 +3","강화석 +1","가루 +2","보석 +1"}; // 조합 완성 시 추가 획득
    string LinkNote(int id,bool archive=false) // 특성 카드와 서고에서 같은 보상 안내
    {
        int mate=partners[id]; // 짝이 없는 특성은 원래 설명 유지
        if(mate<0) return ""; // 단독 특성
        string reward=pairNames[Max(id,mate)-8]; // 먼저 고른 특성과 무관한 보상
        if(!archive && Has(mate)) return "<color=#7EFAD2>조합 완성   "+reward+"</color>"; // 확정 전 보너스 강조
        return names[mate]+" 조합  "+reward; // 필요한 짝 안내
    }
    void GrantPerk(int id) // 카드를 실제로 고를 때만 자원 추가
    {
        int mate=partners[id]; // 반대편의 특성 번호
        if(mate<0) return; // 조합이 없는 기존 특성
        bool pair=Has(mate); // 기존 특성을 나중에 고른 경우도 허용
        if(id<8 && !pair) return; // 기존 특성만 갖고 있으면 추가 보상 없음
        switch(Max(id,mate)) // 새 카드와 조합의 보상 분리
        {
            case 8: iron+=(id==8?3:0)+(pair?3:0); break; // 철광맥과 숙련된 대장장이
            case 9: stones+=(id==9?2:0)+(pair?1:0); break; // 강화석과 무모한 강화
            case 10: dust+=(id==10?2:0)+(pair?2:0); break; // 마력의 샘과 시간의 축복
            case 11: gold+=id==11?30:0; gems+=pair?1:0; break; // 행상인의 지갑과 행운의 손
        }
    }
    readonly int[] offers=new int[3]; // 중복 없는 후보
    System.Random draft; // 전투와 분리한 난수
    bool choosing; // 입력 잠금
    int traits; // 보유 비트
    bool Has(int i) => (traits & (1<<i))!=0; // 보유 여부
    float Speed => rules.railSpeed*(Has(2)?0.8f:1); // 현재 속도
    void Offer() // 각 웨이브 직전 선택
    {
        if(hand!=null) // 이동 중 선택
        {
            EndDrag(); // 복귀 보장
        }
        hovered=null; // 설명 닫기
        choosing=true; // 진행 정지
        showRules=false; // 설정 접기
        for(int i=0;i<3;i++) // 이미 받은 특성과 중복 제외
        {
            int pick; // 후보
            do // 남은 특성 중 추첨
            {
                pick=draft.Next(names.Length); // 별도 난수
            }
            while(Has(pick) || System.Array.IndexOf(offers,pick,0,i)>=0); // 중복이면 다시 추첨
            offers[i]=pick; // 확정
        }
    }
    void Choose(int i) // 선택 확정
    {
        if(choosingWeapon || !choosing || i<0 || i>=3) // 중복 클릭 방지
        {
            return; // 무효 입력
        }
        float previousSpeed=Speed; // 투입 간격 보정 기준
        if(Has(offers[i])) return; // 이미 받은 카드의 보상 중복 차단
        GrantPerk(offers[i]); // 선택 직전 보유한 특성으로 조합 판정
        traits|=1<<offers[i]; // 특성 획득
        feed*=previousSpeed/Speed; // 기존 중심 간격 보존
        hp=Min(hp,MaxHp); // 계약 체력 상한 반영
        choosing=false; // 재개
        Tell(names[offers[i]]+"  ·  "+(wave+1)+"웨이브"); // 안내
    }
    void TraitView() // 특성 카드와 보유 내역
    {
        GiftView(); // 광산 진입 시 먼저 장비 선택
        page.Show("sets",!choosing); // 선택창보다 앞에 배치된 세트 버튼 숨김
        page.Show("choice",choosing && !choosingWeapon); // 화면 차단
        if(choosing) // 선택 시에만 갱신
        {
            page.Label("chooseTitle",(underground?"광산":"숲")+"의 축복   ·   "+(wave+1)+" / 3"); // 차수
            for(int i=0;i<3;i++) // 세 장 표시
            {
                int id=offers[i]; // 후보
                page.Label("traitName"+i,names[id]); // 제목
                string note=LinkNote(id); // 조합 보너스
                page.Label("traitInfo"+i,perks[id]+(note==""?"":"\n"+note)); // 기본 효과와 연계 안내
                page["emblem"+i].image.texture=page.equipment[emblems[id]]; // 상징 그림
            }
        }
        string line=""; // 획득 목록
        for(int i=0;i<names.Length;i++) // 보유 순서
        {
            if(Has(i)) // 소유 항목
            {
                line+=(line==""?"":"    <color=#937F91>|</color>    ")+(partners[i]>=0 && Has(partners[i])?"<color=#7EFAD2>"+names[i]+"</color>":names[i]); // 완성 조합 강조
            }
        }
        page.Show("traitBar",traits!=0 && !choosing && king==null && hand==null); // 보스 경고 우선
        page.Label("traitLine",line); // 보유 표시
        page.Show("twin",Has(6) && !choosing); // 두 번째 모루
        if(Has(6)) // 활성 슬롯
        {
            var extra=At(21); // 보조 작업
            page.Label("twinText",extra==null?"모루 2":extra.remaining>0?$"{extra.remaining:0.0}초":"2 회수"); // 개별 남은 시간
            Icon("twinIcon",extra!=null && extra.remaining<=0?extra:null); // 수령 그림
        }
    }
    void NeutralPick() // 기존 장비 대조군의 전투 수치를 바꾸지 않는 선택
    {
        for(int i=0;i<3;i++) // 공격과 재사용 변경 제외
        {
            if(offers[i]!=3 && offers[i]!=7) // 전투 수치 유지
            {
                Choose(i); // 비교군
                return; // 한 번 선택
            }
        }
    }
}
