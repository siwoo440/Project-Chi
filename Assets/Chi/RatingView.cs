using UnityEngine; // 사용자 선택을 기기 안에 보관
public sealed partial class Chi // 전투 후 직접 평가
{
    static string FeelingKey=>Key("chi.last.feeling"); // 조작 테스트 기록과 분리
    static readonly string[] feelings={"매우 쉬움","쉬움","보통","어려움","매우 어려움"}; // 응답 범위
    bool ratingOpen; // 모달
    int feeling; // 저장 전에는 0
    string recentFeeling; // 마지막 평가
    string DescribeRun()=>region.title+"    /    "+levels[difficulty]+"    /    "+(role<0?"모험가":roles[role])+"    /    "+(mode=="win"?"완료":"패배"); // 저장되는 정보
    bool RatingAction(string cmd) // 결과 화면에서만 호출
    {
        if(!ratingOpen && cmd=="rate" && !detailsOpen) // 자발적으로 연 경우
        {
            feeling=0; recentFeeling=PlayerPrefs.GetString(FeelingKey,""); // 초기 선택 없음
            ratingOpen=true; return true; // 포커스 이동
        }
        if(!ratingOpen) return false; // 기존 동작
        if(cmd=="rateBack") ratingOpen=false; // 미저장
        else if(cmd=="rateClear") // 소유자의 삭제 요청
        {
            PlayerPrefs.DeleteKey(FeelingKey); PlayerPrefs.Save(); recentFeeling=""; // 다른 기록 유지
        }
        else if(cmd=="rateSave" && feeling>0) // 확인 후 한 건만
        {
            recentFeeling=DescribeRun()+"    ·    "+feeling+"/5 "+feelings[feeling-1]; // 한 줄 요약
            PlayerPrefs.SetString(FeelingKey,recentFeeling); PlayerPrefs.Save(); // 로컬
            ratingOpen=false; // 결과 복귀
        }
        else if(cmd.StartsWith("score") && int.TryParse(cmd.Substring(5),out int score) && score>=1 && score<=5) feeling=score; // 저장 전 선택 변경
        return true; // 창 밖 입력 차단
    }
    void RatingView() // 지역 결과와 주관적 평가
    {
        page.Show("rateShade",ratingOpen); // 창 열림
        if(!ratingOpen) return; // 비표시
        page.Label("rateRun",DescribeRun()); // 해당 도전
        page.Label("rateRecent",recentFeeling==""?"저장된 평가가 없습니다":recentFeeling); // 최근 기록
        page.Show("rateClear",recentFeeling!=""); // 삭제 대상
        page["rateSave"].button.interactable=feeling>0; // 미응답은 저장하지 않음
        for(int i=1;i<=5;i++) // 기준 1에서 5
        {
            string key="score"+i; bool picked=feeling==i; // 선택 비교
            page[key].image.color=picked?new Color32(255,218,114,255):new Color32(111,86,98,255); // 테두리
            page[key+"Inner"].image.color=picked?new Color32(34,88,89,255):new Color32(49,35,60,255); // 선택 면
            page.Label(key+"Text",(picked?"선택  ":"")+i+"\n"+feelings[i-1]); // 수치와 말
        }
    }
}
