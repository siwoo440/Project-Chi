using UnityEngine; // 직업별 고유 기술
public sealed partial class Chi // 같은 키로 같은 역할 수행
{
    static readonly string[,] arts={ // 직업 순서
        {"회전 베기","방패 강타","수호 방벽"}, // 기사
        {"대지 분쇄","전투 함성","불굴"}, // 광전사
        {"다중 사격","구속 화살","회피 집중"}, // 사냥꾼
        {"화염 폭발","빙결 사슬","마력 보호막"}, // 마법사
        {"모루 강타","장비 과열","응급 수리"}, // 대장장이
        {"연속 찌르기","독 단검","그림자 회피"} // 도적
    };
    string ArtName(int i)=>arts[Mathf.Max(0,role),i]; // 실습과 기본 동작은 기사
    float WardRatio=>role==0?0.28f:role==3?0.32f:0.4f; // 방벽 피해 배율
    bool guardedHeal; // 기사 방벽마다 첫 유효 방어 한 번만 회복
    void RecoverOnGuard() // 방어 성공 보상
    {
        if(!guardedHeal || role!=0 || shield<=0 || hp<=0) return; // 사망 및 미방어 제외
        guardedHeal=false; // 중복 처리 방지
        int gain=Mathf.Min(2,MaxHp-hp); // 실제로 회복 가능한 양
        hp+=gain; // 남은 체력 한도 반영
        Pop(370+HeroStep,"회복 +"+gain,3); // 방어 성공 안내
    }
    void Ward() // 방어 스킬별 부가 효과
    {
        guardedHeal=role==0; // 다음 방어에서만 발동
        shield=role==3?4:3; // 마법사 방벽 연장
        if(role==1 && hp*2<=MaxHp) hp=Mathf.Min(MaxHp,hp+7); // 불굴의 회복
        if(role==4) hp=Mathf.Min(MaxHp,hp+4); // 응급 수리
        if(role==5){invincible=Mathf.Max(invincible,0.7f); riposte=true;} // 짧은 무적과 반격
    }
    int Special(Mob foe,int i,int damage) // 직업과 기술에 따른 효과
    {
        if(i==0) // 주 공격
        {
            if(role==0) damage+=Guard/2; // 방어 기반 베기
            if(role==1 && hp*2<=MaxHp) damage+=Power/2; // 역전
            if(role==2) damage+=foe.x>3?6:2; // 원거리 화살
            if(role==3) foe.burn=Mathf.Max(foe.burn,3); // 화염 폭발
            if(role==4) damage+=Mathf.Min(12,foe.armor); // 방어구 분쇄
            if(role==5) damage+=Mathf.Max(3,Power/2); // 추가 찌르기
        }
        else // 보스 포효 차단은 공통
        {
            if(role==0) foe.weak=3; // 방패 충격
            if(role==1) damage+=Power/3; // 함성
            if(role==2) foe.slow=5; // 구속
            if(role==3) foe.chill=6; // 냉기
            if(role==4) foe.burn=4; // 과열
            if(role==5) foe.venom=5; // 중독
        }
        return damage; // 피해
    }
}
