using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    int Worn(int type) // 특정 장비 착용 수
    {
        int sum = 0; // 개수 초기화
        foreach (var it in items) // 장비 목록 확인
        {
            if (it.slot>=13 && it.slot<=17 && it.type==type) // 착용 부위와 종류 비교
            {
                sum++; // 착용 수 추가
            }
        }
        return sum; // 착용 수
    }
    static int ArmorDefense(Item item) // 장비 한 개의 실제 방어력
    {
        int value = item.type==20 ? 2 : item.type==21 ? 3 : item.type==24 ? 4 : 0; // 기본 방어력
        return Max(0,value+item.bonus+item.tier); // 가공과 등급 반영
    }
    int ArmorValue() // 총 방어력
    {
        int total = 2-(weapon==10 ? 1 : 0)+(SetActive(0)?3:0); // 기본 방어와 양날 도끼 보정
        for (int i=13;i<=15;i++) // 방어구 순회
        {
            var it = At(i); // 착용 장비 확인
            if (it!=null) // 장비 존재 여부
            {
                total += ArmorDefense(it); // 방어력 누적
            }
        }
        return total; // 최종 수치
    }
}
