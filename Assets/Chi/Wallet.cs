using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    [Serializable] // 재화 설정 저장 형식
    class Rules // 조정 가능한 밸런스
    {
        public int gold=100,gems=5,iron=3,dust=2,stones=2; // 시작 자원
        public float weaponRate=0.5f,armorRate=0.35f; // 장비 종류 비율
        public float[] tiers=null; // 등급 누적 경계
        public float[] chances=null; // 강화 성공률
        public float railSpeed=1,feed=0.5f; // 이동 속도와 투입 간격
    }
    Rules rules; // 기본 설정
    int gold,gems,iron,dust,stones; // 보유 재화
    void Wallet() // 시작 재화 지급
    {
        rules = JsonUtility.FromJson<Rules>(Resources.Load<TextAsset>("Balance").text); // 수치표 읽기
        stopRare=stopFull=showRules=false; // 선택 조건 초기화
        reserve=0; // 기본 소진 허용
        halt=""; // 이전 사유 삭제
        autoRoll = false; // 새 도전과 이어하기에서 자동 소모 방지
        Array.Clear(reels,0,3); // 이전 결과 초기화
        Pool(); // 기본 무기 목록 구성
        gold = rules.gold+growth[0]*15; // 시작 금액
        gems = rules.gems; // 보석 지급
        iron = rules.iron+growth[1]; // 철 지급
        dust = rules.dust+growth[2]; // 가루 지급
        stones = rules.stones; // 강화석 지급
    }
    bool autoRoll; // 현재 도전의 자동 뽑기 상태
    void TryAutoRoll() // 레일 입구가 비었을 때 한 묶음 뽑기
    {
        if(trading || choosing || setsOpen) // 안내 중 결제 금지
        {
            return; // 보석 유지
        }
        if(autoRoll && mode=="play" && stopFull && CountBag()>=12) // 보관함 우선 정지
        {
            StopRolling("보관함 가득 참"); // 결제 전 해제
        }
        if (!autoRoll || mode!="play" || gems<=reserve || feed>0) // 체크 상태와 보석 및 투입 시각 확인
        {
            return; // 알림 반복 없이 대기
        }
        if (At(Queue)==null && CountSlot(Belt)<10) // 남은 대기 장비와 레일 빈자리 확인
        {
            Roll(); // 수동과 같은 비용과 확률로 세 개 지급
        }
    }
    void Roll() // 장비 뽑기 요청
    {
        if (CountSlot(Belt)>=10) // 잡은 장비 포함 검사
        {
            Tell("레일이 가득 찼습니다"); // 포화 안내
            return; // 보석 차감 방지
        }
        if (gems < 1 || mode != "play") // 비용 검사
        {
            Tell("보석이 부족합니다"); // 비용 부족 안내
            return; // 결제 차단
        }
        PlayCue(Cue.Roll); // 뽑기 소리
        rolled = clock; // 회전 시작
        for (int i=0;i<3;i++) // 세 장비 독립 추첨
        {
            reels[i] = Imbue(Make(Pick(),Tier(),Queue)); // 대기 순서 유지
        }
        report.rolls++; // 실제 결제 수
        gems--; // 한 묶음 지불
        if(autoRoll && stopRare && Array.Exists(reels,a=>a.tier>=2)) // 이미 나온 장비 보존
        {
            StopRolling("희귀 이상 획득"); // 다음 결제만 중단
        } // 비용 지불
    }
}
