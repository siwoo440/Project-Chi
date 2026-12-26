using UnityEngine; // 결과 기록의 색과 수치

public sealed partial class Chi : MonoBehaviour // 전투 결과 표시
{
    void ShowReport() // 승리와 패배 공통 표시
    {
        bool win=mode=="win"; // 완료 상태
        Breakdown(win); // 상세 화면과 요약 전환
        page.Show("deepSky",underground); // 지역별 하늘
        if(underground) for(int i=0;i<2;i++) // 광산 결과 배경 유지
        {
            page["castle"+i].image.texture=page.deepBg; // 원경
            page["ground"+i].image.texture=page.deepTrack; // 지면
        }
        page.Label("outcome",win?region.title+" 완료":"모험 종료"); // 지역 결과
        page.Label("route",levels[difficulty]+"    /    "+region.title+"    /    "+(role<0?"모험가":roles[role])+"    /    "+(wave>=3?"보스전":(wave+1)+"웨이브")); // 여정
        page.Label("duration",$"{(int)clock/60:00} : {(int)clock%60:00}"); // 시간
        page.Label("progress",$"{kills} / {EnemyGoal}"); // 지역 처치 수
        if(win) // 광산 클리어 시 두 버튼 재정렬
        {
            page.Show("descend",!underground); // 숲에서만 이동 가능
            page.Shift("play",underground?117:0); page.Shift("title",underground?-117:0); // 가운데 정렬
        } // 다음 지역
        page.Label("banner",win?$"{species[7].coins} G     +     보석 3개     +     희귀 이상 장비     +     왕관 조각 1개":"장비와 런 재화는 초기화됩니다.   영구 성장과 해금은 유지됩니다."); // 보상 또는 안내
        page.Label("stamp",win?"저장 완료":"도전 종료"); // 기록 여부
        int[] counts={report.rolls,report.rolls*3,report.manual,lost-report.manual,report.fusions,report.salvaged,report.successes,report.breaks,report.taken,report.dodges,Guard,Power}; // 구역별 값
        for(int i=0;i<counts.Length;i++) page.Label("val"+i,i==6?report.successes+" / "+report.attempts:counts[i].ToString("N0")); // 값 별도 정렬
    }
}
