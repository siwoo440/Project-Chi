using UnityEngine; // 게임 화면과 수치 계산
using static UnityEngine.Mathf; // 범위와 반올림 처리

public sealed partial class Chi : MonoBehaviour // 전투 세션 공유
{
    float Success(int level) => rules.chances[level]+(Has(5)?0.05f:0); // 표시와 실제 성공 확률 공유
    float BreakOnFail => Has(5)?0.7f:0.5f; // 최고 단계 도전 실패 시 파손 비율
    string PreviewUpgrade(Item it) // 강화 장치 위에서만 안내
    {
        if(!Weapon(it.type) || it.level>=5) // 가공 불가
        {
            return Description(it)+"\n\n"+(!Weapon(it.type)?"무기만 강화할 수 있습니다":"최대 강화 단계입니다"); // 이유
        }
        int level=it.level; // 현 단계
        float win=100*Success(level); // 성공
        float fail=100-win; // 전체 실패
        float broken=level==4?fail*BreakOnFail:0; // 절대 파손 확률
        float down=level==4?fail-broken:level==0?0:fail/2; // 하락 가능성
        string state=At(20)!=null?"시설 사용 중":gold<15 || stones<1?"재료 부족":"놓으면 강화"; // 투입 조건
        string title=$"{gear[it.type].name}   +{level} → +{level+1}     공격 {Rating(it)} → {RatingAt(it,level+1)}"; // 성공 시 공격력
        string risk=$"성공 {win:0.#}%    유지 {fail-down-broken:0.#}%    하락 {down:0.#}%    파손 {broken:0.#}%"; // 상호 배타적 결과
        string cost=$"{state}    ·    15 G + 강화석 1개    ·    {Duration(2):0.#}초"; // 소요량
        string warning=level==4?"<color=#ff9983>완전 파손 시 무기 소멸 · 강화석만 1개 반환</color>":"실패해도 무기는 사라지지 않습니다"; // 손실 정보
        return title+"\n\n"+risk+"\n"+warning+"\n\n"+cost; // 한눈에 비교
    }
}
