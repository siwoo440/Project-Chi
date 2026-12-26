using UnityEngine; // 전조 시각화
public sealed partial class Chi // 상단 고정 경고 줄
{
    bool Covered(float seconds)=>shield>seconds; // 타격보다 오래 남은 방벽만 유효
    static float SlamTime(float counter,float slow)=>counter+0.3f*Mathf.Min(Mathf.Max(0,slow),counter/0.7f); // 둔화가 풀리는 시점까지의 지연만 합산
    void Telegraph(int id,string name,float time,float lead,bool enabled,int skill) // 패턴별 독립 안내
    {
        string key="hazard"+id; // 표시 영역
        bool visible=enabled && time<=lead; // 경고 시간
        page.Show(key,visible); // 다중 전조 허용
        if(!visible) return; // 숨긴 항목 생략
        bool protectedNow=skill==2 && Covered(time); // 피격 시점 기준
        bool ready=cooldown[skill]<=0; // 즉시 사용 가능
        string action=protectedNow?"방벽 유지":skill==2 && shield>0?"만료 주의":(skill==1?"W":"E")+(ready?skill==1?" 차단":" 방어":$" {cooldown[skill]:0.0}초"); // 수단 표시
        page.Label(key+"Text",$"{name} {Mathf.Max(0,time):0.0}초    {action}"); // 남은 시간
        page.Fill("fuse"+id,time/lead); // 피격 때 소진
        page["fuse"+id].image.color=protectedNow?new Color32(92,235,169,255):ready?new Color32(255,201,107,255):new Color32(255,118,103,255); // 상태 구분
    }
    void Threats() // 충돌하지 않는 경고 배치
    {
        Telegraph(0,"포효",roar,2.5f,king!=null,1); // 차단
        float hit=SlamTime(slam,king?.slow??0); // 둔화 적용 후 실제 남은 시간
        bool strike=king!=null && phaseTwo && hit<=1.8f; // 강타 예고 구간
        bool rock=king!=null && underground && collapse<=2.5f; // 광산 낙석 예고 구간
        bool both=strike && rock; // 동시 경고 순서
        Telegraph(1,both?(hit<=collapse?"① 강타":"② 강타"):"강타",hit,1.8f,strike,2); // 먼저 오는 타격 표시
        Telegraph(2,both?(hit<=collapse?"② 낙석":"① 낙석"):"낙석",collapse,2.5f,rock,2); // 낙석 순서
        page.Show("landing",strike || rock); // 타격 범위 표시
        if(!strike && !rock) return; // 색 갱신 생략
        bool guarded=(!strike || Covered(hit)) && (!rock || Covered(collapse)); // 예고 중인 마지막 타격까지 방어 가능한지 확인
        page["landing"].image.color=guarded?new Color32(42,179,198,152):cooldown[2]<=0 && shield<=0?new Color32(255,161,34,160):new Color32(211,64,45,161); // 유지와 시전 가능 및 위험 구분
    }
}
