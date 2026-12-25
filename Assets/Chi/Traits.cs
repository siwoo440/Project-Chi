using UnityEngine; // 게임 화면과 수치 계산
using static UnityEngine.Mathf; // 범위와 반올림 처리

public sealed partial class Chi : MonoBehaviour // 전투 세션 공유
{
    static readonly string[] names={"숙련된 대장장이","행운의 손","정밀한 기계","피의 계약","재활용의 달인","무모한 강화","쌍둥이 모루","시간의 축복"}; // 이번 도전 특성
    static readonly string[] perks={"새 작업 시간 -30%","희귀 이상 확률 +8%p","레일 속도 -20%","공격 +30%\n최대 체력 -15%","직접 폐기 시 35%로\n철 1개 회수","성공 +5%p\n+5 실패 시 파손 70%","대장간 두 번째\n작업 칸 개방","새 스킬 대기 시간 -15%"}; // 선택 정보
    static readonly int[] emblems={11,25,23,9,24,18,2,26}; // 카드 그림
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
        traits|=1<<offers[i]; // 특성 획득
        feed*=previousSpeed/Speed; // 기존 중심 간격 보존
        hp=Min(hp,MaxHp); // 계약 체력 상한 반영
        choosing=false; // 재개
        Tell(names[offers[i]]+"  ·  "+(wave+1)+"웨이브"); // 안내
    }
    void TraitView() // 특성 카드와 보유 내역
    {
        GiftView(); // 광산 진입 시 먼저 장비 선택
        page.Show("choice",choosing && !choosingWeapon); // 화면 차단
        if(choosing) // 선택 시에만 갱신
        {
            page.Label("chooseTitle",(underground?"광산":"숲")+"의 축복   ·   "+(wave+1)+" / 3"); // 차수
            for(int i=0;i<3;i++) // 세 장 표시
            {
                int id=offers[i]; // 후보
                page.Label("traitName"+i,names[id]); // 제목
                page.Label("traitInfo"+i,perks[id]); // 효과
                page["emblem"+i].image.texture=page.equipment[emblems[id]]; // 상징 그림
            }
        }
        string line=""; // 획득 목록
        for(int i=0;i<names.Length;i++) // 보유 순서
        {
            if(Has(i)) // 소유 항목
            {
                line+=(line==""?"":"    <color=#937F91>|</color>    ")+names[i]; // 구분
            }
        }
        page.Show("traitBar",traits!=0 && !choosing && king==null && hand==null); // 보스 경고 우선
        page.Label("traitLine",line); // 보유 표시
        page.Show("twin",Has(6)); // 두 번째 모루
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
