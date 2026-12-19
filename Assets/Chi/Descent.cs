using UnityEngine; // 지역 전환과 표시

public sealed partial class Chi : MonoBehaviour // 숲에서 광산으로
{
    float collapse; // 낙석까지 남은 시간
    void Descend() // 보상과 장비를 보존하는 전환
    {
        if(!cleared || underground || (mode!="win" && mode!="play")) return; // 중복 입장 금지
        EndDrag(); // 손에 든 장비 복귀
        underground=true; // 광산
        LoadRegion(2); // 몬스터와 편성
        pool.Add(27); // 망치
        pool.Add(28); // 창
        Make(27,2,Queue); // 지역 장비 한 개
        hp=MaxHp; // 입장 시 회복
        wave=kills=sent=0; // 지역별 진행
        spawnTime=travel=nextHit=invincible=0; // 이동 정리
        previous=target=king=null; // 이전 표적 해제
        phaseTwo=cleared=autoRoll=setsOpen=false; // 상태 정리
        hits=0; // 누적 타수
        collapse=10; // 첫 낙석
        mobs.Clear(); // 소환물 정리
        mode="play"; // 전투
        Offer(); // 네 번째 특성
    }
    void CaveAttack(float dt) // 족장의 별도 공격
    {
        collapse-=dt; // 예고 시간
        if(collapse>0) return; // 대기
        Hurt(shield>0?8:25); // 방벽 대응
        if(shield<=0) trap=3; // 방벽이 없으면 추가 지연
        collapse=phaseTwo?9:13; // 후반 가속
        tremor=clock+0.24f; // 충격
    }
}
