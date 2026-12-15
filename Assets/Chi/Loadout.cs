using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    int weapon = 1; // 현재 무기 번호
    int Power => weapon < 0 ? 5 : 14; // 무기 공격력
    float Reach => weapon < 0 ? 1.5f : 1.6f; // 공격 범위
    float Interval => weapon < 0 ? 1f : 0.7f; // 공격 간격
    void LoadoutView() // 기본 장착 전환
    {
        if (Button(new Rect(20,95,155,39),weapon < 0 ? "맨손 · 5" : "철검 · 14")) // 장비 선택
        {
            weapon = weapon < 0 ? 1 : -1; // 착용 여부 변경
        }
    }
}
