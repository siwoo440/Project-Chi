using UnityEngine; // 난수와 시험 저장
public sealed partial class Chi // 두 지역을 연결한 직업별 검증
{
    void TestPairedMine() // 같은 숲 완료 상태에서 장비만 달리해 비교
    {
        for(int job=0;job<6;job++) // 여섯 직업을 각각 비교
        {
            int forestWins=0; // 숲 통과 수
            int[] wins=new int[5],boss=new int[5],swapped=new int[5]; // 광산 조건별 도달과 승리 횟수
            int[] deaths=new int[4]; // 광산에서 망치 장착 시 사망한 웨이브
            for(int seed=291;seed<311;seed++) // 기존 시험과 같은 전투 난수
            {
                Walkthrough(false,true,seed,true,false,job); // 사전 장비 없이 기존 시작 무기 강화와 드롭 전략
                if(!cleared) continue; // 승리한 도전만 광산 진입
                forestWins++; // 통과 기록
                string snapshot=PlayerPrefs.GetString(SaveKey); // 같은 스냅샷 재사용
                var state=Random.state; // 난수 상태 보관
                for(int plan=0;plan<5;plan++) // 승급, 망치, 가공 후 승급, 장창, 직업 무기 비교
                {
                    PlayerPrefs.SetString(SaveKey,snapshot); // 시험 저장만 복원
                    ResumeRun(); // 숲 완료 저장에서 재개
                    if(!cleared || underground || role!=job) throw new System.Exception("복원 실패"); // 자료 확인
                    Random.state=state; // 같은 난수부터 비교
                    if(CountBag()>=12) Salvage(At(11)); // 양쪽 모두 교체 공간 한 칸 확보
                    if(plan==2) // 자유 정비에서 착용 중인 무기를 추가 가공
                    {
                        for(int turn=0;turn<5;turn++) // 대장간 세 번, 강화 최대 두 번 시도
                        {
                            int station=turn<3?0:2; // 재료가 모자라면 해당 작업은 생략
                            var main=At(12); // 기존 장비 참조
                            BeginJob(main,station); // 실제 가공비와 재료 소모
                            if(main.slot==12) continue; // 시도 거절은 생략
                            while(main.remaining>0) Step(1f/60); // 자유 정비에서 가공 시간만큼 경과
                            if(!Move(main,12) || At(12)!=main) throw new System.Exception("가공 후 재장착 실패"); // 가공 무기 회수
                        }
                    }
                    Descend(); // 광산 진입
                    Check(At(12)!=null && At(12).tier<4,"승급 가능 장비로 비교"); // 조건 고정
                    int choice=plan==1?0:plan==3?1:plan==4?2:3; // 광산 보상 선택 번호
                    EquipGift(choice); // 같은 저장에서 선택지만 변경
                    Check(!choosingWeapon,"무기 결정 완료"); // 대기 해제
                    int id=serial; // 광산 입장 시 지급된 무기의 일련번호
                    bool equipped=false; // 개별 시도별 장착 확인
                    bool met=false; // 보스 도달 기록
                    for(int i=0;i<60*480 && mode=="play";i++) // 기존 통합 시험과 같은 제한
                    {
                        if(choosing) NeutralPick(); // 기존 선택 방식
                        if(choice<3 && !equipped) // 보상 도착 후 한 번만 교체
                        {
                            var gift=items.Find(x=>x.id==id && x.slot==Belt); // 레일로 전달된 시점
                            if(gift!=null && Move(gift,12)) // 직접 장착하는 절차와 동일
                            {
                                Check(At(12)==gift && gift.type==MineGift(choice) && gift.bonus==GiftBonus(choice),"광산 선택과 장비 일치"); // 실제 교체 확인
                                equipped=true; // 같은 지급품 재사용 금지
                                swapped[plan]++; // 경로별 누적 장착
                            }
                        }
                        if(Nearest(3)!=null) // 원래 광산 시험과 동일한 스킬 조건
                        {
                            if(cooldown[0]<=0) Cast(0); // 회전 베기
                            if(cooldown[1]<=0 && (king==null || roar<2.3f)) Cast(1); // 포효 방해
                            if(cooldown[2]<=0 && (king==null || collapse<2 || slam<1.5f && phaseTwo)) Cast(2); // 낙석과 강타 방어
                        }
                        Step(1f/60); // 실제 전투 한 프레임
                        met|=king!=null; // 족장 조우 여부
                    }
                    if(mode=="play") throw new System.Exception("시간 초과"); // 제한 시간 초과를 사망으로 세지 않음
                    Check(mode=="win" || mode=="dead","광산 종결"); // 유효한 결과
                    if(met) boss[plan]++; // 조우 집계
                    if(cleared) wins[plan]++; // 승리 집계
                    else if(plan==1) deaths[wave]++; // 진행 단계 기록
                }
            }
            Check(swapped[1]==forestWins && swapped[3]==forestWins && swapped[4]==forestWins,"보상 세 종류 전달 및 교체"); // 실제 장착 확인
            Debug.Log($"CHI_PAIR {roles[job]} forest={forestWins} upgradeBoss={boss[0]} upgradeWin={wins[0]} swapped={swapped[1]} hammerBoss={boss[1]} hammerWin={wins[1]} hammerDeaths={string.Join(",",deaths)} forgeBoss={boss[2]} forgeWin={wins[2]} spearWin={wins[3]} heirloomWin={wins[4]}"); // 결과 출력
        }
        Debug.Log("CHI_PAIR_OK"); // 전체 완료
    }
}
