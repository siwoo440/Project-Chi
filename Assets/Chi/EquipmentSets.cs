using UnityEngine; // 게임 화면과 수치 계산
using static UnityEngine.Mathf; // 범위와 반올림 처리

public sealed partial class Chi : MonoBehaviour // 전투 세션 공유
{
    bool setsOpen; // 장착 현황 보기
    static readonly string[] setNames={"기사단","광전사","사냥꾼","마법사","저주받은 자"}; // 세트 이름
    static readonly string[] components={"철검  ·  낡은 투구  ·  나무 방패","양날 도끼  ·  가죽 장갑  ·  가죽 갑옷","활 또는 석궁  ·  가죽 신발  ·  반지","지팡이  ·  목걸이  ·  반지","둔화 또는 취약이 붙은 착용품 세 개"}; // 구성품
    static readonly string[] benefits={"방어 +3","체력 절반 이하에서 공격 +40%","공격 간격 -15%  ·  치명타 +10%p","스킬 피해 +30%  ·  대기 시간 -20%","기본 공격에 추가 피해 12"}; // 세 가지 완성 보너스
    static readonly int[] badges={24,10,4,5,18}; // 표시 무기
    int SetCount(int id) // 장착 부위로만 계산
    {
        switch(id) // 같은 반지를 두 번 세지 않음
        {
            case 0: return (weapon==1?1:0)+Worn(20)+Worn(24); // 기사단
            case 1: return (weapon==10?1:0)+Worn(22)+Worn(21); // 광전사
            case 2: return (weapon==4 || weapon>=15 && weapon<=17?1:0)+Worn(23)+Min(1,Worn(25)); // 사냥꾼
            case 3: return (Stance(weapon)==1?1:0)+Min(1,Worn(26))+Min(1,Worn(25)); // 마법사
            default: // 저주 장비
                int count=0; // 착용수
                foreach(var it in items) // 장착품 선별
                {
                    count+=it.slot>=12 && it.slot<18 && (it.magic&curses)!=0?1:0; // 둔화 저주
                }
                return Min(count,3); // 효과 중첩 방지
        }
    }
    bool SetActive(int id) => SetCount(id)==3; // 완성 여부
    float Rage => SetActive(1) && hp*2<=MaxHp?1.4f:1; // 저체력 공격력
    float CritRate => 0.03f*Buff(4)+ (weapon==6 || weapon==4?0.1f:0.05f)+(SetActive(2)?0.1f:0); // 활 치명
    float SpellScale => (1+0.06f*Buff(7))* (SetActive(3)?1.3f:1)*(role==3?1.25f:1); // 마법사 피해
    int CurseBonus => SetActive(4)?12:0; // 저주 타격
    void SetView() // 세트 효과 목록
    {
        int active=0; // 완성 수
        page.Show("setList",setsOpen); // 일시정지 패널
        for(int i=0;i<5;i++) // 다섯 가지 검사
        {
            int count=SetCount(i); // 보유 수량
            if(count==3) // 완성
            {
                active++; // 집계
            }
            if(!setsOpen) // 닫힌 동안 상세 갱신 생략
            {
                continue; // 다음 구성
            }
            page["badge"+i].image.texture=page.equipment[badges[i]]; // 대표 아이콘
            page.Label("setName"+i,setNames[i]+"    "+count+"/3"); // 진행 수
            page.Label("pieces"+i,components[i]); // 필요 부위
            bool on=count==3 && (i!=1 || Rage>1); // 체력 조건 확인
            page.Label("benefit"+i,(on?"적용 중   ":count==3?"체력 조건 대기   ":"미완성   ")+benefits[i]); // 실제 적용 구분
            page["benefit"+i].text.color=on?new Color32(98,255,176,255):new Color32(234,193,121,255); // 활성 강조
        }
        page.Label("setsText","장비 세트   "+active+" / 5"); // 전투 표시
    }
    void CheckSets() // 세트 완성과 해제 회귀 검사
    {
        ResetRun(); // 기본 철검
        Make(20,0,13); // 투구
        Make(24,0,14); // 방패
        Check(Guard==11 && SetActive(0),"기사단 방어"); // 2+2+4+3
        BeginJob(At(14),0); // 방패 가공
        Check(Guard==4 && !SetActive(0),"가공 시 세트 해제"); // 방어 제거
        ResetRun(); // 광전사
        At(12).type=10; // 양날 도끼
        Make(22,0,13); // 장갑
        Make(21,0,14); // 갑옷
        int baseValue=Power; // 체력 충분
        hp=MaxHp/2; // 조건 도달
        Check(Power==FloorToInt(baseValue*1.4f),"광전사"); // 발동
        ResetRun(); // 활
        At(12).type=4; // 단궁
        Make(23,0,13); // 신발
        Make(25,0,16); // 반지
        Make(25,0,17); // 두 번째 반지
        Check(Approximately(CritRate,0.2f) && Approximately(Interval,gear[4].gap*0.85f),"사냥꾼"); // 상한 확인
        At(12).type=5; // 지팡이
        Check(!SetActive(3),"중복 반지 제외"); // 목걸이 필요
        At(17).type=26; // 목걸이
        At(12).magic=At(16).magic=At(17).magic=4; // 저주 3개
        Check(SpellScale>1 && CurseBonus==12,"마법사와 저주 동시 적용"); // 복합 효과
        ResetRun(); // 초기화
        Debug.Log("CHI_SET_OK"); // 기록
    }
}
