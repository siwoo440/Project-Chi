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
        PlayerPrefs.SetInt(Key("chi.tokens"),tokens); // 남은 재료
        PlayerPrefs.SetInt(Key("chi.unlocks"),unlocks); // 해금 목록
        PlayerPrefs.Save(); // 디스크 기록
    }
    void Collection() // 무기 도감 화면
    {
        Panel(new Rect(90,45,1100,630),Gold); // 도감 배경
        Text(new Rect(115,62,1050,49),"무기 도감    ·    왕관 조각 "+tokens+"개",28,Gold); // 보유 재료
        Text(new Rect(100,115,1080,30),"잠긴 무기를 선택하면 왕관 조각 1개로 해금합니다. 다음 도전부터 등장합니다.",17,Cream); // 사용 안내
        for (int i=0;i<20;i++) // 전체 무기 표시
        {
            Rect r = new Rect(121+i%4*261,165+i/4*83,250,75); // 목록 배치
            bool active = Unlocked(i); // 해금 확인
            if (Button(r,"       "+gear[i].name+"\n       "+(active ? "공격 "+gear[i].power : "잠김 · 1개"),16) && !active && tokens>0) // 미해금 선택
            {
                tokens--; // 재료 사용
                unlocks |= 1<<i; // 보유로 변경
                SaveMeta(); // 변경 저장
            }
            Pic("gear"+i,new Rect(r.x+8,r.y+9,54,54)); // 아이콘 표시
        }
        if (Button(new Rect(500,595,280,52),"돌아가기")) // 도감 닫기
        {
            mode = back; // 기존 화면 복귀
        }
    }
}
