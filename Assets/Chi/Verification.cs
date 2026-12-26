using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    static bool Testing => Array.IndexOf(Environment.GetCommandLineArgs(),"-chiTest")>=0 || Array.IndexOf(Environment.GetCommandLineArgs(),"-chiCapture")>=0 || Array.IndexOf(Environment.GetCommandLineArgs(),"-chiExit")>=0; // 시험 실행 구분
    static string Key(string key) // 저장 경로 분리
    {
        return Testing ? "test."+key : key; // 실제 기록 보호
    }
    void CheckMotion() // 대치와 전진 후 복귀 시험
    {
        mode = "play"; // 전투 시험 시작
        ResetRun(); // 초기 상태
        spawnTime = 20; // 다른 적 등장 보류
        Step(0.1f); // 빈 구간 이동
        float stopped = travel; // 이동한 배경 위치
        Check(stopped>0,"교전 전 이동"); // 달리기 확인
        var cargo = Make(1,0,Queue); // 레일 확인용 장비
        Transport(0.01f); // 첫 투입
        Spawn(1,1.15f); // 사거리 안에 상대 배치
        var opponent = mobs[0]; // 상대 보관
        opponent.delay = 0.55f; // 공격 대기
        Step(0.01f); // 철검 공격 시작
        Check(Engaged && HeroStep==0 && opponent.RestX-370>140,"교전 간격"); // 서로 닿기 전 간격
        Step(WindupTime); // 타격 순간
        Check(HeroStep>35 && opponent.hp<opponent.limit,"공격 전진"); // 피해 시점과 이동 일치
        Step(ReturnTime+0.01f); // 복귀 시간 경과
        Check(HeroStep==0 && travel==stopped && cargo.pos<10,"복귀 및 배경 정지"); // 교전 중 레일 이동
        Step(0.20f); // 적의 첫 공격
        Check(opponent.X<opponent.RestX-40,"적 전진"); // 적 타격 자세
        Step(ReturnTime+0.01f); // 적 복귀
        Check(opponent.X==opponent.RestX && travel==stopped,"적 복귀"); // 배경 정지 유지
        opponent.hp = 0; // 전투 종료
        Step(SwingTime+0.01f); // 마지막 동작 마무리
        Check(!Engaged && travel>stopped,"배경 이동 재개"); // 정지 해제
        ResetRun(); // 원거리 시험 초기화
        At(12).type = 4; // 단궁 선택
        Spawn(1,5); // 원거리 대상
        Fight(0.01f); // 원거리 공격 시작
        Fight(WindupTime); // 명중 시각
        Check(HeroStep==0 && Engaged,"원거리 제자리 공격"); // 장거리 돌진 방지
        Debug.Log("CHI_MOTION_OK"); // 검증 완료
    }
    void Verify() // 통합 검증
    {
        ResetRun(); // 특성 조합 검증
        SaveRun(); // 기존 이어하기 생성
        mode="play"; // 마지막 프레임 재현
        Spawn(7,1.15f); king=mobs[0]; wave=3; phaseTwo=true; // 보스 강타 설정
        king.hp=hp=1; target=king; pending=5; // 양쪽 체력 1
        windup=slam=0.005f; summon=roar=4; Rng.InitState(291); // 같은 프레임의 강타와 반격
        int beforeTie=tokens; // 보상 확인
        Step(1f/60); // 한 프레임 판정
        Victory(); // 지연된 승리 호출도 검사
        Check(mode=="dead" && !cleared && hp==0 && tokens==beforeTie && !PlayerPrefs.HasKey(SaveKey),"동시 사망 우선 처리"); // 중복 지급 및 무효 저장 방지
        Debug.Log("CHI_TIE_OK"); // 판정 기록
        mode="play"; ResetRun(); // 뒤 시험 분리
        traits=255; // 여덟 효과 동시 적용
        Check(Power==18 && MaxHp==102 && Approximately(Speed,0.8f) && Approximately(Success(4),0.45f),"특성 수치"); // 능력치
        BeginJob(Make(2,0,0),0); // 주 모루
        BeginJob(Make(1,0,1),0); // 보조 모루
        Craft(1.75f); // 단축 시간
        Check(At(18).remaining==0 && At(21).remaining==0 && iron==1,"동시 가공"); // 재료와 완료
        ResetRun(); // 새 세션
        Check(traits==0 && At(21)==null,"특성 초기화"); // 이월 방지
        foreach(bool reverse in new[]{true,false}) // 카드 선택 순서 두 방향 비교
        {
            for(int id=8;id<12;id++) // 자원 특성 네 종류
            {
                ResetRun(); // 이전 자원과 특성 제거
                int ore=iron,crystal=stones,powder=dust,money=gold,jewels=gems; // 초기 자원
                choosing=true; offers[0]=reverse?id:partners[id]; Choose(0); // 첫 카드
                choosing=true; offers[0]=reverse?partners[id]:id; Choose(0); Choose(0); // 조합 완성과 중복 클릭
                Check(iron-ore==(id==8?6:0) && stones-crystal==(id==9?3:0) && dust-powder==(id==10?4:0) && gold-money==(id==11?30:0) && gems-jewels==(id==11?1:0),"특성 보상과 조합 순서"); // 실제 자원
                SaveRun(); ResetRun(); ResumeRun(); // 다시 불러올 때 보너스 중복 방지
                Check(Has(id) && Has(partners[id]) && iron+stones+dust+gold+gems==ore+crystal+powder+money+jewels+(id==8?6:id==9?3:id==10?4:31),"조합 복원"); // 상위 비트와 자원 검증
            }
        }
        ResetRun(); // 기존 저장의 복원도 별도로 검증
        traits=65; // 시간 단축과 두 번째 모루
        BeginJob(Make(1,0,0),0); // 첫 작업
        BeginJob(Make(1,0,1),0); // 보조 작업
        Craft(0.5f); // 두 작업 일부 진행
        SaveRun(); // 저장 시점
        ResumeRun(); // 복원
        var copy=JsonUtility.FromJson<Snapshot>(PlayerPrefs.GetString(SaveKey)); // 저장 복제
        Check(GoodSave(copy),"유효한 저장"); // 정상
        copy.traits|=1<<names.Length; // 등록되지 않은 특성
        Check(!GoodSave(copy),"미등록 특성 거절"); // 범위 초과 검사
        copy.traits=65; // 정상 값 복구
        copy.items[0].tier=5; // 잘못된 등급
        Check(!GoodSave(copy),"잘못된 등급 거절"); // 범위
        copy.items[0].tier=0; // 복구
        copy.pool.Add(99); // 잘못된 무기
        Check(!GoodSave(copy),"존재하지 않는 무기 거절"); // 범위
        copy.pool.Remove(99); // 복구
        copy.mine=true; // 광산 무기 누락
        Check(!GoodSave(copy),"광산 목록 누락 거절"); // 검증
        Debug.Log("CHI_SAVE_OK"); // 기록
        Check(Has(6) && At(21)!=null && Approximately(At(21).remaining,1.25f) && Approximately(At(18).remaining,1.25f),"보조 작업 저장"); // 중복 처리 방지
        ResetRun(); // 검사 상태 격리
        Debug.Log("CHI_TRAIT_OK"); // 검증 완료
        CheckSets(); // 세트별 검증
        ResetRun(); BeginRole(0); hp=80; Ward(); RecoverOnGuard(); RecoverOnGuard(); // 방벽 동일 회차
        Check(hp==82,"첫 방어만 회복"); // 중복 회복 차단
        hp=0; Ward(); RecoverOnGuard(); Check(hp==0,"방벽 부활 방지"); // 패배 우선
        ResetRun(); BeginRole(5); hp=80; Spawn(1,1); // 도적 반격 조건
        target=mobs[0]; fired=0; pending=5; riposte=true; Impact(); // 단검 타격
        Check(!riposte && hp==81 && target.hp==16 && Approximately(Evade,0.20f),"도적 반격 소비"); // 첫 공격만 14 피해
        ResetRun(); cleared=true; mode="play"; At(12).level=3; // 승급 후보
        Descend(); EquipGift(3); // 기존 무기
        Check(At(12).tier==2 && At(12).bonus==4 && At(12).level==3 && CountSlot(Queue)==0,"무기 승급 보존"); // 중복 지급 차단
        ResetRun(); var charm=Imbue(Make(25,4,16)); // 전설 등급
        Check(ModLine(charm).Contains("   ") && charm.mods!=0,"전설 옵션"); // 최소 두 개
        charm.mods=255; Check(MaxHp==126 && Guard==3 && Buff(5)==1,"옵션 장착"); // 적용 시점
        charm.slot=2; Check(MaxHp==120 && Guard==2,"옵션 해제"); // 해제 시점
        ResetRun(); var rod=At(12); // 마법 가공 원본
        for(int i=0;i<6;i++) Enchant(rod); // 중복 없는 여섯 효과
        Check(rod.magic==63 && Guard==0 && MagicScale>1.3f,"마법 여섯 효과"); // 양면 효과와 취약
        gold=0; Check(Approximately(MagicScale,1.2f),"탐욕 비용"); // 골드가 없으면 혈약만 사용
        for(int id=0;id<6;id++) // 직업별 기술 조합
        {
            ResetRun(); mode="play"; BeginRole(id); Spawn(7,2); king=mobs[0]; roar=1; hp=40; // 보스와 대치
            Cast(0); Cast(1); Cast(2); // 세 기술
            Check(shield>=3 && roar==15 && cooldown[0]>0 && king.hp<king.limit,"직업 기술과 포효 차단"); // 공통 동작
            Check(id switch {0=>king.weak>0,1=>hp==47,2=>Evade>0.25f,3=>king.chill>0,4=>hp==44,_=>king.venom>0 && riposte},"고유 효과"); // 직업 효과
        }
        ResetRun(); mode="play"; Spawn(1,5); // 첫 웨이브 정예 검사
        var guard=mobs[0]; int baseArmor=guard.armor; Promote(guard); Promote(guard); // 중복 승격 시도
        Check(guard.plating && guard.armor==baseArmor+2,"정예 철갑 1회"); // 추가 방어
        guard.hp=guard.limit/2; Advance(0.01f); Advance(0.01f); // 절반 경계와 이후
        Check(!guard.plating && guard.armor==baseArmor,"철갑 원상 복구"); // 원래 방어 보존
        wave=1; Spawn(4,4); var wolf=mobs[1]; Promote(wolf); // 중거리 접근
        Check(Approximately(Pace(wolf),1.5f),"정예 중거리 돌진"); // 가속
        wolf.x=2; Check(Approximately(Pace(wolf),SpeciesPace(wolf)),"정예 돌진 해제"); // 종별 동작 보존
        ResetRun(); mode="play"; cleared=true; Descend(); EquipGift(0); // 광산
        Spawn(4,4); var bone=mobs[0]; int originalArmor=bone.armor; bone.hp=bone.limit/2; // 절반
        Advance(0.1f); Advance(0.1f); // 두 차례 판정
        Check(bone.cracked && bone.armor==Max(0,originalArmor-4),"갑옷 일회 파괴"); // 이중 파괴 방지
        Spawn(2,3); Advance(0.01f); Check(mobs[1].delay>1,"트롤 예고"); // 전조 시간
        wave=2; var troll=mobs[1]; Promote(troll); Advance(0.01f); // 광산 세 번째 웨이브
        Check(troll.delay>1.4f && OpeningForce(troll)==6,"정예 트롤 강타 예고"); // 종별 가산 포함
        troll.x=troll.reach; troll.delay=0; Advance(0.01f); // 첫 타격
        Check(!troll.first && OpeningForce(troll)==0,"정예 강타 일회 적용"); // 두 번째 타격은 일반 공격
        ResetRun(); mode="play"; BeginRole(2); wave=3; // 저장 전 전투 기록
        At(12).magic=63; At(12).mods=68; report.stardust=2; report.potions=8; // 옵션과 상점
        fired=4; RecordStrike(18,-10); RecordInjury(7,"고블린 왕"); report.taken=7; // 초과 피해 제외
        SaveRun(); ResumeRun(); // 같은 지역 복원
        Check(role==2 && At(12).magic==63 && At(12).mods==68 && report.stardust==2 && Limit(0)=="구매 완료","거래와 옵션 저장"); // 현재 지역 한도
        Check(report.strikes[4]==18 && report.injuries[0]==7 && report.finalBlow=="고블린 왕","피해 기록 복원"); // 집계
        Descend(); EquipGift(1); Check(At(12).mods==68 && (report.potions&PotionFlag)==0,"도전 유지와 구간별 구매 한도"); // 광산 입장
        Debug.Log("CHI_SAVE_OK"); // 자동 검증
        ResetRun(); mode="play"; difficulty=2; BeginRole(0); Spawn(7,4); // 시련
        Check(mobs[0].hp==625 && mobs[0].power==20 && LevelHealth(500,1)==425,"난이도 체력과 공격"); // 단계 비교
        SaveRun(); ResetRun(); ResumeRun(); // 설정이 다른 경우
        Check(difficulty==2 && ResumeLabel().Contains("시련"),"난이도 복구"); // 도전 중 변경 방지
        Debug.Log("CHI_LEVEL_OK"); // 비교 완료
        foreach(int job in new[]{0,2,4}) // 추가 지원과 기존 보상 비교
        {
            ResetRun(); mode="play"; BeginRole(job); var blade=At(12); // 기본 장비
            int gain=job==4?4:7; // 무가공 보정
            Check(PromotionNote(blade).Contains("가공 +"+gain) && blade.bonus==0,"승급 미리보기 원본"); // 선택 전 원본 보호
            blade.bonus=5; Check(PromotionGain(blade)==4,"가공 보존"); // 기본 상승은 항상 4
            blade.bonus=0; cleared=true; Descend(); EquipGift(3); // 실제 승급
            Check(blade.bonus==gain && blade.tier==2 && At(12)==blade,"기본 무기 승급 실적"); // 승급 수치
        }
        ResetRun(); difficulty=1; Check(RestGain()==MaxHp/3,"길잡이 회복"); // 보스 대비
        difficulty=2; Check(RestGain()==MaxHp/6,"시련 회복"); // 낮은 회복
        difficulty=0; Check(RestGain()==MaxHp/4,"일반 유지"); // 기존 플레이
        CheckMotion(); // 전투 거리와 복귀 검사
        CheckAutoRoll(); // 자동 뽑기 대기와 재개 검사
        Rng.InitState(211); // 재현 가능한 난수
        CheckRail(); // 레일
        Check(region.Count==87 && !new Region{title="시험",foes="Forest",waves=new[]{"0","1","7"},intervals=new[]{1f,1f,1f}}.Valid(),"지역 정의와 보스 섞임 방지"); // 레일 시험
        Check(pool.Count==10 && gear.Length==29,"초기 장비 표"); // 장비 수 확인
        Check(Damage(14,8)==10 && Damage(5,8)==1,"전투 공식"); // 기본 공격 대조
        Spawn(1,1.2f); // 공격 대상 준비
        Fight(0.01f); // 철검 공격 시작
        int snapshot = pending; // 공격 시점 기록
        BeginJob(At(12),0); // 착용한 철검 가공
        Check(Power==5 && At(12)==null && gold==92,"착용 효과 해제"); // 맨손과 비용 확인
        Fight(0.2f); // 준비한 공격 마무리
        Check(mobs[0].hp==30-snapshot,"교체 도중 공격"); // 원래 피해 검증
        Craft(3); // 가공 완료
        Check(At(18)!=null && At(18).remaining==0,"완료품 점유"); // 회수 대기
        ResetRun(); // 방어 검사 준비
        int dodge=0,drop=0,success=0,broken=0; // 관측값
        for (int i=0;i<10000;i++) // 반복 관측
        {
            invincible = 0; // 매번 새 피격
            hp = MaxHp; // 체력 초기화
            Hurt(8); // 피해 검사
            dodge += hp==MaxHp ? 1 : 0; // 회피 횟수
            stones = 1; // 재료 초기화
            Loot(5); // 코볼트 처치
            drop += stones-1; // 강화석 획득 횟수
            var it = Make(1,0,20); // 시험용 철검
            it.level = 4; // 마지막 강화 직전
            int before = stones; // 강화석 기록
            Finish(it,2); // 최종 강화 실행
            success += it.level==5 ? 1 : 0; // 성공 횟수
            if (!items.Remove(it)) // 파손 검사
            {
                Check(stones==before+1,"파손 환급"); // 한 개 반환
                broken++; // 파손 수량
            }
        }
        Debug.Log($"CHI_RATES dodge={dodge} drop={drop} success={success} broken={broken}"); // 확률 결과
        Check(Abs(dodge-500)<100 && Abs(drop-500)<100 && Abs(success-4000)<230 && Abs(broken-3000)<230,"확률 범위"); // 분포 비교
        ResetRun(); // 저장 확인 준비
        Roll(); // 대기열 채우기
        Transport(0.1f); // 첫 장비 이동
        hand = At(Belt); // 레일 장비 보호
        BeginJob(At(12),2); // 가공 중 상태
        Craft(0.5f); // 일부 경과
        int oldTokens = tokens; // 영구 재료 기록
        Victory(); // 지역 완료
        Victory(); // 중복 호출 시험
        Check(gold==185 && gems==7 && tokens==oldTokens+1,"보스 중복 보상"); // 단일 지급 확인
        ResumeRun(); // 저장 불러오기
        Check(cleared && At(20).remaining==3.5f && CountSlot(Belt)==1 && CountSlot(Queue)==3,"저장 복구"); // 중간 상태 비교
        mode = "dead"; // 사망 재현
        Controls(); // 기록 정리
        Check(!PlayerPrefs.HasKey(SaveKey) && tokens==oldTokens+1,"사망 초기화"); // 영구 재료 유지
        Debug.Log("CHI_CHECKS_OK"); // 검증 성공 기록
    }
}
