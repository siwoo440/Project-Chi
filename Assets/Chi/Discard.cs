using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    Rect Bin => new Rect(14,554,95,83); // 폐기구 위치
    int lost; // 폐기 횟수
    void BinView() // 폐기구 안내
    {
        Panel(Bin,Color.red); // 위험 표시
        Text(Bin,"↓\n폐기",20,Cream); // 폐기 방향
    }
}
