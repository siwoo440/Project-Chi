using UnityEngine; // 표시 색상과 계산

public sealed partial class Chi : MonoBehaviour // 무기 상성
{
    static readonly string[] weakness={"마법","창","망치·철퇴","활","단검","도끼","활","없음"}; // 적별 유효 무기
    static readonly string[] oreWeak={"창","활","도끼","단검","망치·철퇴","창","활","없음"}; // 광산 상성
    string Weakness(int id) => (underground?oreWeak:weakness)[id]; // 지역별 추천
    bool Matches(int id,int kind) => underground ? kind switch // 광산 약점
    {
        0 or 5=>Stance(id)==3,1 or 6=>Stance(id)==0,2=>id==2 || id==10,3=>id==0 || id==9,4=>id==11 || id==12 || id==27,_=>false // 광산 계열
    } : kind switch // 계열 검사
    {
        0=>Stance(id)==1,1=>Stance(id)==3,2=>id==11 || id==12 || id==27, // 슬라임과 고블린
        3 or 6=>Stance(id)==0,4=>id==0 || id==9,5=>id==2 || id==10,_=>false // 박쥐와 거미 등
    };
    int EffectiveHit(int value,int id,int kind) => value+(Matches(id,kind)?Mathf.Max(1,value/5):0); // 최소 1 추가
    void MatchView() // 가장 가까운 적 표시
    {
        var foe=Nearest(12); // 전방 적
        bool show=foe!=null && king==null && hand==null && !choosing && !setsOpen; // 다른 안내 우선
        page.Show("match",show); // 상태 반영
        if(!show) return; // 빈 화면 생략
        bool good=Matches(weapon,foe.kind); // 현재 무기
        string effect=foe.rank switch // 가장 가까운 적의 현재 상태
        {
            1=>foe.plating?"방어 +2":"철갑 해제", // 절반 체력으로 전환
            2=>foe.x>6?"돌진 준비":foe.x>3?"돌진 중":"돌진 종료", // 접근 구간
            3=>foe.heavy?"첫 강타 +"+OpeningForce(foe):"강타 소진", // 일반 공격으로 복귀
            _=>underground?(foe.cracked?"파괴":tactics[foe.kind]):"" // 일반 적 안내
        };
        string label=(foe.elite?"정예 ":"")+species[foe.kind].name+(effect!=""?" ["+effect+"]":""); // 정예 이름과 예고
        page.Label("matchText",label+"  ·  약점 "+Weakness(foe.kind)+(good?"  +20%":"")); // 추천
        page["matchText"].text.color=good?new Color32(117,255,184,255):new Color32(255,222,149,255); // 강조
    }
}
