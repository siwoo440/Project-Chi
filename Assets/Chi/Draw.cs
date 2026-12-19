using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    readonly List<int> pool = new List<int>(); // 뽑을 수 있는 무기
    void Pool() // 초기 무기 목록
    {
        pool.Clear(); // 이전 목록 비우기
        for (int i=0;i<20;i++) // 모든 무기 확인
        {
            if (Unlocked(i)) // 기본 제공 여부
            {
                pool.Add(i); // 추첨 허용
            }
        }
    }
    int Pick() // 종류 추첨
    {
        float p = Rng.value; // 종류 난수
        if (p < rules.weaponRate) // 무기 당첨
        {
            return pool[Rng.Range(0,pool.Count)]; // 목록에서 추첨
        }
        return p < rules.weaponRate+rules.armorRate ? Rng.Range(20,25) : Rng.Range(25,27); // 방어구와 장신구 선택
    }
    int Tier() // 등급 추첨
    {
        float p = Rng.value; // 독립 난수
        int t = 0; // 일반 등급
        while (t < rules.tiers.Length && p >= rules.tiers[t]-(Has(1) && t<2?0.08f:0)) // 누적 확률 비교
        {
            t++; // 다음 등급 검사
        }
        return t; // 희귀도
    }
    Color Rim(int t) // 등급별 테두리
    {
        return t==0 ? Color.gray : t==1 ? Color.green : t==2 ? Color.cyan : t==3 ? new Color(0.85f,0.4f,1) : new Color32(255,211,112,255); // 등급 색상
    }
}
