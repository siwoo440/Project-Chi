using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    const float WindupTime = 0.14f, ReturnTime = 0.20f; // 타격 준비와 복귀 시간
    const float SwingTime = WindupTime+ReturnTime; // 공격 한 동작의 길이
    float swing,stepDistance,travel; // 공격 남은 시간과 전진 폭 및 이동 시간
    bool Engaged => swing>0 || target!=null || Nearest(Reach)!=null; // 사거리 진입부터 복귀까지 대치 상태
    float HeroStep // 타격 순간에 최대가 되는 전진 거리
    {
        get // 현재 자세 계산
        {
            if (swing<=0) // 복귀 완료 확인
            {
                return 0; // 기본 위치
            }
            float t = swing>ReturnTime ? (SwingTime-swing)/WindupTime : swing/ReturnTime; // 전진과 복귀 구간 구분
            return SmoothStep(0,stepDistance,t); // 가속과 감속 적용
        }
    }
    void Travel(float dt) // 배경과 지면의 이동 시간 갱신
    {
        if (!cleared && !Engaged) // 앞을 막는 적과 공격 동작 확인
        {
            travel += dt; // 실제 달린 시간만 추가
        }
    }
}
