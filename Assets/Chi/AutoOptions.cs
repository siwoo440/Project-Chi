using UnityEngine; // 게임 화면과 수치 계산
using static UnityEngine.Mathf; // 범위와 반올림 처리

public sealed partial class Chi : MonoBehaviour // 전투 세션 공유
{
    bool stopRare,stopFull,showRules; // 선택 조건
    int scrapRule; // 분해 등급 상한
    int reserve; // 보석 보유선
    string halt=""; // 마지막 정지 사유
    void StopRolling(string reason) // 다음 자동 결제만 중단
    {
        autoRoll=false; // 체크 해제
        halt=reason; // 중단 원인
        Tell(reason); // 화면 안내
    }
    string RollStatus() // 실제 간격과 적재량 사용
    {
        if(!autoRoll) // 정지한 경우
        {
            return halt==""?"자동 조건  +":halt; // 다시 열기
        }
        if(gems<=reserve) // 여유 재화 없음
        {
            return reserve==0?"보석 대기":"보석 "+reserve+"개 유지"; // 자동 재개
        }
        if(CountSlot(Belt)+CountSlot(Queue)>10) // 입구 정체
        {
            return "레일 대기"; // 남은 시간 미정
        }
        if(CountSlot(Belt)+CountSlot(Queue)==10) // 마지막 칸
        {
            return "빈칸 대기"; // 회수 후 진행
        }
        return $"다음 {(feed+CountSlot(Queue)*Pitch/Speed):0.0}초  ·  조건"; // 다음 묶음까지
    }
    void AutoView() // 조건 창 표시
    {
        page.ShowAutoRoll(autoRoll); // 자동 중지 반영
        page.Label("ruleText",showRules?"자동 조건 닫기":RollStatus()); // 상태 버튼
        page.Show("rulePanel",showRules); // 세부 조건
        if(showRules) // 열었을 때만 갱신
        {
            page.Label("scrapTitle","자동 분해   "+(scrapRule==0?"꺼짐":scrapRule==1?"일반":"고급 이하")); // 선택한 기준
            page.Label("reserveText","보석 남기기   "+reserve+"개"); // 누르면 순환
            page.Label("rareText","희귀 이상 정지    "+(stopRare?"켜짐":"꺼짐")); // 희귀 조건
            page.Label("fullText","보관함 가득 차면 정지    "+(stopFull?"켜짐":"꺼짐")); // 공간 조건
        }
    }
}
