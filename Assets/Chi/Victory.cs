using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    void Defeat() // 체력이 소진되면 즉시 진행 저장을 무효화
    {
        if(mode=="dead") return; // 같은 틱 중복 패배 제외
        RecordGoals(); ArchiveRun(); // 패배 비교 기록
        mode="dead"; // 패배 화면
        if(!PlayerPrefs.HasKey(SaveKey)) return; // 지울 기록이 없는 경우
        PlayerPrefs.DeleteKey(SaveKey); // 영구 재화는 보존
        PlayerPrefs.Save(); // 장면 전환 전 반영
    }
    bool cleared; // 지역 완료 여부
    void Victory() // 보스 처치 처리
    {
        if(hp<=0){Defeat();return;} // 사망과 보상 동시 발생 방지
        if (cleared) // 중복 지급 검사
        {
            return; // 보상 중복 차단
        }
        RecordGoals(true); // 승리 시점 장비
        cleared = true; // 완료 상태 저장
        Array.Clear(cooldown,0,3); // 스킬 재사용 상태 종료
        glow = shield = poison = trap = swing = 0; // 남은 전투 효과 종료
        mobs.Clear(); // 잔여 소환수 제거
        king = target = null; // 대상 정리
        Loot(7); // 왕의 골드와 재료 한 번 지급
        gems += 3; // 보석 보상
        Imbue(Make(Pick(),Max(2,Tier()),Queue)); // 희귀 이상 장비
        tokens++; // 해금 재료
        SaveMeta(); // 영구 성장 기록
        ArchiveRun(); // 직전 지역 기록
        SaveRun(); // 지역 완료 기록
        mode = "win"; // 지역 완료 화면
    }
}
