using UnityEngine; // 게임 화면과 수치 계산
using static UnityEngine.Mathf; // 범위와 반올림 처리

public sealed partial class Chi : MonoBehaviour // 전투 세션 공유
{
    [System.Serializable] // 저장 가능한 한 판 기록
    class RunReport // 장비 손실과 전투 실적
    {
        public int earned; // 새 달성 비트
        public int[] strikes=new int[29],injuries=new int[24]; // 장비 기여와 받은 피해
        public string[] sources=new string[24]; // 두 지역 피해 원인
        public string finalBlow; // 마지막 피해
        public int potions; // 웨이브별 회복 구매 기록
        public int fusions,salvaged,stardust,rolls,manual,attempts,successes,breaks,taken,dodges; // 누적 기록
        public string Summary(int losses) // 결과 화면
        {
            return $"뽑기 {rolls}회   ·   생성 {rolls*3}개   ·   합성 {fusions}개  ·  분해 {salvaged}개   ·   직접 폐기 {manual}개   ·   자동 폐기 {losses-manual}개\n강화 성공 {successes}/{attempts}   ·   파손 {breaks}개   ·   받은 피해 {taken}   ·   회피 {dodges}회"; // 보스 보상은 뽑기에서 제외
        }
    }
    RunReport report; // 이번 도전
    bool oldTempo; // 검증 전용 비교 조건
    bool switchGear; // 전략을 분리한 시험 조건

    void ManageSample(int step) // 실제 아이템으로만 진행하는 자동 검사
    {
        autoRoll=true; // 보석 소진까지 반복
        TryAutoRoll(); // 결제 규칙 공통
        if(step==0) // 첫 등장 전 기본 무기 강화
        {
            BeginJob(At(12),2); // 무기 공백 감수
        }
        if(At(20) is Item done && done.remaining<=0) // 완료 즉시
        {
            Move(done,12); // 철검 재장착
        }
        if(step%90!=0 || At(Belt)==null) // 1.5초마다 한 개 판단
        {
            return; // 대기
        }
        var next=At(Belt); // 가장 먼저 들어온 물건
        if(switchGear && Weapon(next.type) && At(12) is Item worn && Rating(next)/gear[next.type].gap+gear[next.type].reach>Rating(worn)/Interval+Reach) // 초당 피해와 사거리 비교
        {
            if(Move(next,12)) // 실제 칸 교체
            {
                Salvage(worn); // 이전 무기 재료화
                return; // 같은 대상 중복 방지
            }
        }
        if(!Weapon(next.type)) // 방어구와 장신구
        {
            for(int i=13;i<18;i++) // 비어 있는 사용 가능 부위
            {
                if(At(i)==null && Fits(next,i)) // 중복 장착 금지
                {
                    Move(next,i); // 장착
                    return; // 다음 판단 시점 대기
                }
            }
        }
        if(switchGear) // 사용하지 않는 잉여품
        {
            Salvage(next); // 보관 공간 확보
            return; // 자동 분류 완료
        }
        for(int i=0;i<12;i++) // 남는 물건은 보관
        {
            if(At(i)==null) // 빈칸
            {
                Move(next,i); // 레일에서 회수
                return; // 모두 차면 레일 유지
            }
        }
    }
    void Benchmarks() // 실제 사용자 저장과 분리한 비교
    {
        for(int phase=0;phase<2;phase++) // 변경 전후
        {
            oldTempo=phase==0; // 간격만 전환
            for(int plan=0;plan<4;plan++) // 세 전략
            {
                switchGear=plan==3; // 교체 실험
                float seconds=0,remaining=0,losses=0; // 합계
                int wins=0; // 성공 수
                for(int seed=291;seed<311;seed++) // 같은 스무 난수
                {
                    Walkthrough(plan==1,plan>=2,seed,true); // 자동 스킬 동일
                    Check(mode=="win" || mode=="dead","시험 제한 시간"); // 미완료 제외
                    seconds+=clock; // 전투 시간
                    remaining+=hp; // 최종 체력
                    losses+=lost; // 소멸량
                    wins+=cleared?1:0; // 승패
                    if(plan==2) // 실제 결제 및 강화
                    {
                        Check(report.rolls>0 && report.attempts==1,"장비 수급 시험"); // 진행 확인
                    }
                }
                Debug.Log($"CHI_BENCH phase={phase} plan={plan} wins={wins}/20 seconds={seconds/20:F2} hp={remaining/20:F2} lost={losses/20:F2}"); // 비교 요약
            }
        }
        switchGear=false; // 시험 상태 해제
        oldTempo=false; // 기본값
        Debug.Log("CHI_BENCH_OK"); // 검증 완료
    }
}
