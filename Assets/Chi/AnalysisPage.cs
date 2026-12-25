using UnityEngine; // 직전 도전과 비교
public sealed partial class Chi // 결과 상세 기록
{
    bool detailsOpen; // 결과 상세 표시
    int previousTaken,previousTime; // 같은 지역의 최근 도전
    void RecordStrike(int before,int after) // 주 대상과 관통 피해
    {
        if(fired>=0 && fired<29) report.strikes[fired]+=Mathf.Max(0,before-Mathf.Max(0,after)); // 초과 피해 제외
    }
    void RecordInjury(int amount,string source) // 방어 적용 후 수치
    {
        report.finalBlow=source; // 마지막 피격
        int at=System.Array.IndexOf(report.sources,source); // 같은 원인 찾기
        if(at<0) at=System.Array.FindIndex(report.sources,string.IsNullOrEmpty); // 새 원인
        if(at<0) return; // 구버전 자료 보호
        report.sources[at]=source; report.injuries[at]+=amount; // 누적
    }
    void ArchiveRun() // 지역별 직전 시도
    {
        detailsOpen=false; // 새 결과
        string key=Key("chi.last."+(underground?"mine":"forest")); // 지역별 분리
        previousTaken=PlayerPrefs.GetInt(key+".damage",-1); previousTime=PlayerPrefs.GetInt(key+".seconds",-1); // 직전 값
        PlayerPrefs.SetInt(key+".damage",report.taken); PlayerPrefs.SetInt(key+".seconds",(int)clock); // 비교값
        if(!Testing) PlayerPrefs.Save(); // 종료 직전 반영
    }
    static int Peak(int[] array) // 최대 누적값
    {
        int best=0; // 첫 값
        for(int i=1;i<array.Length;i++) if(array[i]>array[best]) best=i; // 더 큰 값
        return best; // 첫 최고 순위
    }
    static string Joint(string[] labels,int mask) // 특성과 세트명
    {
        string line=""; int count=0; // 수집
        for(int i=0;i<labels.Length;i++) if((mask&(1<<i))!=0) line+=(count++==0?"":count%3==1?"\n":"    ·    ")+labels[i]; // 세 개씩
        return count==0?"없음":line; // 빈 목록
    }
    void Breakdown(bool win) // 상세 정보 교체
    {
        page.Show("record",detailsOpen); // 상세 표시
        page.Show("ledger",!detailsOpen); // 요약 표시
        if(!detailsOpen) return; // 요약만 필요
        int best=Peak(report.strikes),foe=Peak(report.injuries); // 가장 큰 수치
        page.Label("best",report.strikes[best]==0?"기록 없음":gear[best].name+"    "+report.strikes[best].ToString("N0")); // 주 무기
        page.Label("threat",report.injuries[foe]==0?"피해 없음":report.sources[foe]+"    "+report.injuries[foe].ToString("N0")); // 피해 원인
        page.Label("ending",win?"남은 체력   "+hp+" / "+MaxHp:"마지막 피해   "+(report.finalBlow??"기록 없음")); // 결산
        page.Label("past",previousTaken<0?"이 지역에서 처음 남긴 기록입니다.":$"직전 도전    {previousTime/60:00} : {previousTime%60:00}    /    받은 피해 {previousTaken}    /    이번 피해 차이 {report.taken-previousTaken:+#;-#;0}"); // 같은 지역 비교
        page.Label("activeSets",Joint(setNames,ActiveMask())); page.Label("activeTraits",Joint(names,traits)); // 조합
        int count=0; for(int i=0;i<goals.Length;i++) if((report.earned&(1<<i))!=0) count++; // 새 업적과 의뢰 수
        page.Label("earned",count==0?"새 달성 없음":"업적·의뢰 "+count+"개   ·   마을에서 보상 확인"); // 마을 연결
        for(int i=0;i<6;i++) // 실제 착용 장비
        {
            var it=At(12+i); // 착용품
            page.Show("piece"+i,it!=null); // 빈 칸
            if(it!=null) page["piece"+i].image.texture=page.equipment[it.type]; // 원화
            page.Label("item"+i,it==null?"비어 있음":gear[it.type].name); // 명칭
            page.Label("rank"+i,it==null?"":Grades[it.tier]+(it.level>0?"    +"+it.level:"")); // 등급 및 강화
        }
    }
}
