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
    int EnemyGoal => oldTempo?29:87; // 선택한 편성의 총수
    readonly string[] extended = "000011330103011330103131 111155544451315414551141514 111226664433231562443616231154226434".Split(' '); // 세 웨이브
    readonly string[] groups = "00001133 111155544 111226664433".Split(' '); // 세 구간 등장 순서
    void Loot(int kind) // 처치 보상
    {
        var s = species[kind]; // 드롭 기준
        PlayCue(Cue.Coin); // 보상음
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
            if (m.hp<=0) // 처치 처리 전 위치 기억
            {
                Vanish(m); // 처치 잔상과 골드
            }
            if (m.hp<=0 && wave<3) // 일반전 처치 확인
            {
                Loot(m.kind); // 개별 보상
                kills++; // 처치 누적
            }
        }
        mobs.RemoveAll(m=>m.hp<=0); // 처치된 적 정리
    }
    void Promote(Mob foe) // 정예 변형
    {
        foe.elite=true; // 구분
        foe.hp=foe.limit=foe.limit*3/2; // 체력 보정
        foe.power+=2; // 공격 보정
    }
    void Waves(float dt) // 고정 웨이브 순서
    {
        spawnTime -= dt; // 대기 시간 감소
        if (wave>=3) // 일반전 완료
        {
            Boss(dt); // 보스전 진행
            return; // 일반전 종료
        }
        string group = (oldTempo?groups:extended)[wave]; // 현재 편성
        if (sent<group.Length && mobs.Count<6 && spawnTime<=0) // 수량과 시간 확인
        {
            Spawn(group[sent++]-'0',11.5f); // 오른쪽에 등장
            if(sent==group.Length) Promote(mobs[mobs.Count-1]); // 마지막 한 마리
            spawnTime = SpawnGap; // 다음 소환 간격
        }
        if (sent==group.Length && mobs.Count==0) // 지정 수량 모두 처치
        {
            gold += 20; // 웨이브 골드
            gems++; // 보석 지급
            wave++; // 다음 웨이브
            if(wave<3) // 보스 직전은 제외
            {
                Offer(); // 다음 특성
            } // 다음 구간
            sent = 0; // 소환 수 초기화
            spawnTime = wave==3 ? 15 : 2; // 정비 시간
            if (wave==3) // 보스 전 회복
            {
                hp = Min(MaxHp,hp+MaxHp/4); // 최대 체력의 사분의 일 회복
            }
            Tell("웨이브 완료 · 20 G와 보석 1개 획득"); // 진행 알림
        }
    }
}
