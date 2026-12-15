using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    int CountSlot(int slot) // 지정 위치 수량
    {
        int count = 0; // 수량 초기화
        foreach (var item in items) // 전체 소유 목록 순회
        {
            if (item.slot==slot) // 위치 비교
            {
                count++; // 하나 추가
            }
        }
        return count; // 현재 개수
    }
}
