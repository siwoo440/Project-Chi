using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    int tokens,unlocks; // 해금 재료와 보유 기록
    bool Unlocked(int i) // 장비 해금 검사
    {
        return gear[i].initial || (unlocks & (1<<i))!=0; // 기본 지급 또는 직접 해금
    }
    void SaveMeta() // 영구 성장 저장
    {
        PlayerPrefs.SetInt(Key("chi.done"),achieved); // 달성
        PlayerPrefs.SetInt(Key("chi.paid"),claimed); // 수령
        PlayerPrefs.SetInt(Key("chi.tokens"),tokens); // 남은 재료
        PlayerPrefs.SetInt(Key("chi.unlocks"),unlocks); // 해금 목록
        PlayerPrefs.Save(); // 디스크 기록
    }
}
