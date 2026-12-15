using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    static bool Testing => Array.IndexOf(Environment.GetCommandLineArgs(),"-chiTest")>=0 || Array.IndexOf(Environment.GetCommandLineArgs(),"-chiCapture")>=0; // 시험 실행 구분
    static string Key(string key) // 저장 경로 분리
    {
        return Testing ? "test."+key : key; // 실제 기록 보호
    }
    void Verify() // 통합 검증
    {
        Rng.InitState(211); // 재현 가능한 난수
        CheckRail(); // 레일 시험
        Check(pool.Count==10 && gear.Length==27,"초기 장비 표"); // 장비 수 확인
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
