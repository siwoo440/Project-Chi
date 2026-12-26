using UnityEngine; // 지역 전환과 표시

public sealed partial class Chi : MonoBehaviour // 숲에서 광산으로
{
    bool choosingWeapon; // 광산 첫 보상 선택
    static readonly int[] heirlooms={7,10,15,18,11,9}; // 각 직업 전용 세 번째 후보
    int MineGift(int index)=>index==0?27:index==1?28:heirlooms[Mathf.Max(0,role)]; // 후보 번호
    int GiftBonus(int pick) // 광산 보상에만 적용되는 가공량
    {
        if(pick!=2) return 0; // 광산 전용 무기는 고유 효과 유지
        return role==5?3:role==1?4:6; // 연타 단검과 두 명을 치는 도끼의 가공량 차등 적용
    }
    int PromotionGain(Item it) // 광산에서 뒤처진 기사·사냥꾼의 기본 무기 보정
    {
        bool starter=role==0 && it.type==1 || role==2 && it.type==4; // 직업과 장비를 함께 확인
        return starter?Mathf.Max(4,7-Mathf.Max(0,it.bonus)):4; // 기존 가공이 높을수록 추가 지원 축소
    }
    string PromotionNote(Item it) // 확인 전 실제 등급과 기본 공격력 비교
    {
        if(it==null) return "승급할 무기를 착용하지 않았습니다"; // 맨손
        if(it.tier>=4) return "최고 등급 무기입니다"; // 전설
        int gain=PromotionGain(it); // 추가 가공량
        var next=new Item{type=it.type,level=it.level,bonus=it.bonus+gain,tier=Mathf.Max(2,it.tier+1)}; // 선택 전 복사
        return $"{gear[it.type].name} 승급     {Grades[it.tier]} → {Grades[next.tier]}      공격 {Rating(it)} → {Rating(next)}      가공 +{gain}"; // 숫자로 안내
    }
    void EquipGift(int pick) // 하나만 선택
    {
        if(!choosingWeapon || pick<0 || pick>3) return; // 중복 및 잘못된 입력 거부
        if(pick==3) // 기존 무기 승급
        {
            var w=At(12); // 착용 중 장비
            if(w==null || w.tier>=4) return; // 대상 확인
            w.tier=Mathf.Max(2,w.tier+1); // 최소 희귀 등급
            w.bonus+=PromotionGain(w); Imbue(w); // 기존 제작 수치 유지
        }
        else // 희귀 무기 한 개 지급
        {
            var gift=Imbue(Make(MineGift(pick),2,Queue)); // 선택한 무기만 대기열에 공급
            gift.bonus=GiftBonus(pick); // 미리보기와 같은 수치 적용
        }
        choosingWeapon=false; // 일반 특성 화면으로 이동
    }
    void GiftView() // 광산 선택지
    {
        if(!page.mine) return; // 광산 전용
        page.Show("gifts",choosingWeapon); // 선택 상태
        if(!choosingWeapon) return; // 갱신 종료
        for(int i=0;i<3;i++) // 세 장비의 정보
        {
            int id=MineGift(i); // 종류
            page["present"+i].image.texture=page.equipment[id]; // 원본 그림
            int bonus=GiftBonus(i); // 보상 전용 추가 가공
            page.Label("giftName"+i,gear[id].name+(bonus>0?$"  ·  가공 +{bonus}":"")); // 선택한 무기에만 적용
            page.Label("giftNote"+i,gear[id].effect); // 고유 효과
            page.Label("giftPower"+i,$"공격 {Rating(new Item{type=id,tier=2,bonus=bonus})}  ·  {gear[id].gap:0.##}초  ·  {gear[id].reach:0.##}칸"); // 실제 수치
        }
        var w=At(12); // 승급 조건
        page["gift3"].button.interactable=w!=null && w.tier<4; // 최대 등급은 제외
        page.Label("gift3Text",PromotionNote(w)); // 확정 전후 수치
    }
    float collapse; // 낙석까지 남은 시간
    void Descend() // 보상과 장비를 보존하는 전환
    {
        if(!cleared || underground || (mode!="win" && mode!="play")) return; // 중복 입장 금지
        EndDrag(); // 손에 든 장비 복귀
        if(mode=="play" && !page.mine) SaveRest(); // 숲 정비 이후 장비와 가공 상태 반영
        underground=true; // 광산
        LoadRegion(); // 몬스터와 편성
        pool.Add(27); // 망치
        pool.Add(28); // 창
        choosingWeapon=true; // 지역 장비 한 개
        hp=MaxHp; // 입장 시 회복
        wave=kills=sent=0; // 지역별 진행
        spawnTime=travel=nextHit=invincible=0; // 이동 정리
        previous=target=king=null; // 이전 표적 해제
        phaseTwo=cleared=autoRoll=setsOpen=false; // 상태 정리
        hits=0; // 누적 타수
        collapse=10; // 첫 낙석
        mobs.Clear(); // 소환물 정리
        mode="play"; // 전투
        Offer(); // 네 번째 특성
    }
    void CaveAttack(float dt) // 족장의 별도 공격
    {
        collapse-=dt; // 예고 시간
        if(collapse>0) return; // 대기
        Hurt(shield>0?8:25,"광산 낙석"); // 방벽 대응
        if(shield<=0) trap=3; // 방벽이 없으면 추가 지연
        collapse=phaseTwo?9:13; // 후반 가속
        tremor=clock+0.24f; // 충격
    }
}
