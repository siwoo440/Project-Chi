using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    Mob king; // 보스 객체
    bool phaseTwo; // 두 번째 단계
    void Boss(float dt) // 보스전 진행
    {
        if (king==null && spawnTime<=0) // 정비 종료
        {
            Spawn(7,10); // 보스 단독 등장
            king = mobs[0]; // 보스 기록
            Tell("고블린 왕이 나타났습니다!"); // 등장 안내
        }
        if (king==null || king.hp<=0) // 전투 가능 확인
        {
            return; // 대기
        }
        if (!phaseTwo && king.hp<=king.limit/2) // 한 번만 전환
        {
            phaseTwo = true; // 강화 단계 진입
            Tell("고블린 왕이 분노합니다!"); // 위험 안내
        }
    }
    void BossBar() // 보스 체력
    {
        Bar(new Rect(408,66,464,34),king.hp/(float)king.limit,new Color32(195,44,58,255)); // 체력 막대
        Text(new Rect(408,66,464,34),"고블린 왕   ·   "+(phaseTwo ? "2단계" : "1단계")+"   "+king.hp+" / "+king.limit,18,Cream); // 단계와 체력 표시
    }
}
