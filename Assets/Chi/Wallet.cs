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
        Array.Clear(reels,0,3); // 이전 결과 초기화
        Pool(); // 기본 무기 목록 구성
        gold = rules.gold; // 시작 금액
        gems = rules.gems; // 보석 지급
        iron = rules.iron; // 철 지급
        dust = rules.dust; // 가루 지급
        stones = rules.stones; // 강화석 지급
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
        Ping(0.85f); // 뽑기 소리
        rolled = clock; // 회전 시작
        for (int i=0;i<3;i++) // 세 장비 독립 추첨
        {
            reels[i] = Make(Pick(),Tier(),Queue); // 대기 순서 유지
        }
        gems--; // 비용 지불
    }
    void WalletView() // 자원 표시
    {
        Panel(new Rect(1016,14,248,179),Gold); // 슬롯머신 외곽
        Text(new Rect(1020,20,240,33),gold+" G       보석 "+gems,20,Gold); // 현재 금액
        Reels(); // 세 칸 표시
        if (Button(new Rect(1033,141,214,40),"장비 뽑기  ·  보석 1")) // 뽑기 버튼
        {
            Roll(); // 비용 지불
        }
    }
}
