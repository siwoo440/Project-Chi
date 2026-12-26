using UnityEngine; // 전투 검증 기록
public sealed partial class Chi // 두 번째 시드 집합
{
    int RestGain()=>difficulty==1?MaxHp/3:difficulty==2?MaxHp/6:MaxHp/4; // 보스 직전 회복량
    void TierTrials() // 동일한 직업과 시드에서 난이도별 비교
    {
        foreach(int level in new[]{1,0,2}) // 길잡이부터 시련까지
        {
            int[] wins=new int[6]; // 직업별 완료
            int total=0,early=0,health=0; // 승리와 1구간 패배 및 생존 체력
            for(int job=0;job<6;job++) // 직업 여섯 종
            {
                for(int seed=501;seed<=520;seed++) // 기존 비교군과 별개
                {
                    Walkthrough(false,true,seed,true,false,job,level,true); // 동일 조작과 자동 공급
                    Check((mode=="win" || mode=="dead") && difficulty==level,"난이도 전투 종결"); // 시간 초과 방지
                    if(cleared){total++; wins[job]++; health+=hp;} // 승리 표본
                    else if(wave==0) early++; // 초반 이탈
                }
            }
            Debug.Log($"CHI_TIER {levels[level]} wins={total}/120 jobs={string.Join(",",wins)} firstLoss={early} hpPerRun={health/120f:F1}"); // 사망은 생존 체력 0으로 계산
        }
        foreach(int job in new[]{0,5}) // 근접 직업은 방어 시점을 바꿔 교차 확인
        {
            int wins=0; // 일반 적 공격 직전 방어와 포효 차단 검사
            for(int seed=501;seed<=520;seed++) // 비교 시험과 같은 난수
            {
                Walkthrough(false,true,seed,true,false,job,2,true,true); // 시련 대응 시험
                Check(mode=="win" || mode=="dead","대응형 전투 종결"); // 제한 시간 안에 완료
                if(cleared) wins++; // 성공 누적
            }
            Debug.Log($"CHI_TIER_REACT {roles[job]} {wins}/20"); // 조작 전략별 기록
        }
        Debug.Log("CHI_TIERS_OK"); // 전체 검사
    }
}
