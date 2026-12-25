using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    [Serializable] // 몬스터 데이터
    class Bestiary // 숲 도감
    {
        public Species[] entries=null; // 개별 종 목록
    }
    [Serializable] // 적 능력치 변환
    class Species // 기준 수치
    {
        public string name=""; // 이름
        public int hp=0,power=0,armor=0,coins=0; // 전투와 처치 보상
        public float speed=0,period=0,iron=0,dust=0,stone=0; // 이동과 공격 주기 및 재료 확률
    }
    Species[] species; // 숲 몬스터 전체
    float poison,trap; // 독과 덫 시간
    void Ailment(float dt) // 지속 효과 처리
    {
        trap -= dt; // 덫 시간 감소
        float left = Max(0,poison-dt); // 중독 남은 시간
        int tick=Min(hp,2*(CeilToInt(poison)-CeilToInt(left))); // 실제 중독 피해
        if(tick>0) // 틱마다 표시
        {
            report.taken+=tick; RecordInjury(tick,"거미 독"); // 중독 합산
            Pop(370,"-"+tick,2); // 숫자
            hp-=tick; // 체력 감소
        } // 초당 중독 피해
        poison = left; // 남은 시간 저장
        if (hp<=0) // 독으로 쓰러진 경우
        {
            Defeat(); // 패배
        }
    }
}
