using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    int wave,sent,kills; // 구간과 소환 및 처치 수
    float spawnTime; // 다음 등장 대기
    readonly string[] groups = "00001133 111155544 111226664433".Split(' '); // 세 구간 등장 순서
    void Loot(int kind) // 처치 보상
    {
        var s = species[kind]; // 드롭 기준
        gold += s.coins; // 골드 지급
        iron += Rng.value<s.iron ? 1 : 0; // 철 조각 추첨
        dust += Rng.value<s.dust ? 1 : 0; // 마력 가루 추첨
        stones += Rng.value<s.stone ? 1 : 0; // 강화석 추첨
    }
    void Defeated() // 전투 종료 확인
    {
        if (king!=null && king.hp<=0) // 왕 처치 확인
        {
            Victory(); // 즉시 지역 종료
            return; // 부하 보상 제외
        }
        foreach (var m in mobs) // 쓰러진 적 확인
        {
            if (m.hp<=0 && wave<3) // 일반전 처치 확인
            {
                Loot(m.kind); // 개별 보상
                kills++; // 처치 누적
            }
        }
        mobs.RemoveAll(m=>m.hp<=0); // 처치된 적 정리
    }
    void Waves(float dt) // 고정 웨이브 순서
    {
        spawnTime -= dt; // 대기 시간 감소
        if (wave>=3) // 일반전 완료
        {
            Boss(dt); // 보스전 진행
            return; // 일반전 종료
        }
        string group = groups[wave]; // 현재 편성
        if (sent<group.Length && mobs.Count<6 && spawnTime<=0) // 수량과 시간 확인
        {
            Spawn(group[sent++]-'0',11.5f); // 오른쪽에 등장
            spawnTime = wave==0 ? 2.5f : wave==1 ? 2.2f : 1.8f; // 다음 소환 간격
        }
        if (sent==group.Length && mobs.Count==0) // 지정 수량 모두 처치
        {
            gold += 20; // 웨이브 골드
            gems++; // 보석 지급
            wave++; // 다음 구간
            sent = 0; // 소환 수 초기화
            spawnTime = wave==3 ? 15 : 2; // 정비 시간
            if (wave==3) // 보스 전 회복
            {
                hp = Min(MaxHp,hp+MaxHp/4); // 최대 체력의 사분의 일 회복
            }
            Tell("웨이브 완료 · 20 G와 보석 1개 획득"); // 진행 알림
        }
    }
    void WaveView() // 구간 표시
    {
        if (king!=null) // 보스 존재 확인
        {
            BossBar(); // 보스 체력 표시
            return; // 일반 안내 생략
        }
        Panel(new Rect(463,17,354,43),Gold); // 위쪽 진행창
        string title = wave<3 ? "왕국 외곽 숲    "+(wave+1)+" / 3     처치 "+kills+" / 29" : "고블린 왕 등장까지 "+CeilToInt(Max(0,spawnTime))+"초"; // 단계 안내
        Text(new Rect(463,17,354,43),cleared ? "왕국 외곽 숲   ·   자유 정비" : title,17,Cream); // 진행 표시
    }
}
