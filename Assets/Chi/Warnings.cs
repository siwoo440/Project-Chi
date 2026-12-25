using UnityEngine; // 전조 시각화
public sealed partial class Chi // 상단 고정 경고 줄
{
    void Telegraph(int id,string name,float time,float lead,bool enabled,int skill) // 패턴별 독립 안내
    {
        string key="hazard"+id; // 표시 영역
        bool visible=enabled && time<=lead; // 경고 시간
        page.Show(key,visible); // 다중 전조 허용
        if(!visible) return; // 숨긴 항목 생략
        bool protectedNow=skill==2 && shield>time; // 피격 시점 기준
        bool ready=cooldown[skill]<=0; // 즉시 사용 가능
        string action=protectedNow?"방어 중":(skill==1?"W":"E")+(ready?skill==1?" 차단":" 방어":$" {cooldown[skill]:0.0}초"); // 수단 표시
        page.Label(key+"Text",$"{name} {Mathf.Max(0,time):0.0}초    {action}"); // 남은 시간
        page.Fill("fuse"+id,time/lead); // 피격 때 소진
        page["fuse"+id].image.color=protectedNow?new Color32(92,235,169,255):ready?new Color32(255,201,107,255):new Color32(255,118,103,255); // 상태 구분
    }
    void Threats() // 충돌하지 않는 경고 배치
    {
        Telegraph(0,"포효",roar,2.5f,king!=null,1); // 차단
        Telegraph(1,"강타",slam,1.8f,king!=null && phaseTwo,2); // 반경
        Telegraph(2,"낙석",collapse,2.5f,king!=null && underground,2); // 낙석
        bool severe=king!=null && (phaseTwo && slam<=1.8f || underground && collapse<=2.5f); // 지면 경고
        page.Show("landing",severe); // 착탄 범위
        if(severe) page["landing"].image.color=shield>0?new Color32(42,179,198,152):new Color32(211,64,45,161); // 방어 중 전환
    }
}
