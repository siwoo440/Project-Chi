using System.Collections.Generic; // 레일 정렬 목록
using UnityEngine; // 좌표와 회전
using static UnityEngine.Mathf; // 거리 계산

public sealed partial class Chi : MonoBehaviour // 장비 운송
{
    const float RailUnit = 106f; // 레일 한 칸의 픽셀 수
    const float TreadWidth = 64f; // 철판 한 장의 너비
    const float Entrance = 10f; // 오른쪽 입구 위치
    readonly List<Item> beltOrder = new List<Item>(10); // 복귀 시 간격을 맞출 목록
    float feed; // 투입 대기 시간
    float treadOffset,rollerAngle; // 상판 이동량과 롤러 회전각
    float Pitch => Max(TreadWidth,Round(rules.feed*Speed*RailUnit))/RailUnit; // 철판 한 장 이상의 투입 간격

    Rect OnBelt(Item it) // 아이콘 위치
    {
        return page.Area("cargo"+CargoIndex(it)); // 레일 좌표 변환
    }

    void SpaceAround(Item reserved) // 복귀 자리와 다른 장비 사이의 간격 확보
    {
        beltOrder.Clear(); // 이전 정렬 결과 제거
        foreach (var it in items) // 레일 위 장비 검색
        {
            if (it.slot==Belt && it!=reserved && it!=hand) // 원래 위치를 지킬 장비 제외
            {
                beltOrder.Add(it); // 이동 중인 장비 등록
            }
        }
        beltOrder.Sort((a,b)=>a.pos.CompareTo(b.pos)); // 왼쪽 장비부터 정렬
        float pitch = Pitch; // 최소 중심 거리
        float right = -pitch; // 왼쪽 끝 기준
        foreach (var it in beltOrder) // 겹친 장비만 입구 쪽으로 조정
        {
            it.pos = Max(it.pos,right+pitch); // 앞 장비와 간격 유지
            if (reserved!=null && Abs(it.pos-reserved.pos)<pitch-0.0001f) // 복귀 장비와 충돌 확인
            {
                it.pos = reserved.pos+pitch; // 복귀 자리 바로 뒤에 배치
            }
            if (it.pos>Entrance+0.0001f) // 입구를 넘어선 장비 확인
            {
                it.slot = Queue; // 폐기 없이 다시 투입 대기
                continue; // 다음 장비 검사
            }
            right = it.pos = Min(it.pos,Entrance); // 다음 간격의 기준 위치
        }
        right = Max(right,reserved?.pos ?? 0f); // 복귀 장비까지 포함한 입구 확인
        feed = Max(feed,(right+pitch-Entrance)/Speed); // 다음 장비의 겹침 방지
        beltOrder.Clear(); // 임시 참조 정리
    }

    bool AutoScrap(Item it)=>it.tier<scrapRule && !it.locked && it.magic==0 && it.bonus==0 && it.level==0; // 안내와 실제 분해에 같은 판정 적용
    string ExitHint(Item it)=>AutoScrap(it)?"자동 분해 예정  ·  "+YieldText(it):it.tier>=2?"희귀 이상 장비 폐기 임박!":"장비 폐기 2초 전"; // 획득 수량 또는 손실 구분
    void NextScrapRule() // 경고가 보이는 동안 설정 변경
    {
        scrapRule=(scrapRule+1)%3; // 끄기와 일반 및 고급 이하 순환
        Item first=null; // 가장 먼저 닿는 물건
        foreach(var it in items) if(it.slot==Belt && it!=hand && it.warned && (first==null || it.pos<first.pos)) first=it; // 경고 대상 검색
        if(first!=null) Tell(ExitHint(first)); // 이전 문구를 즉시 갱신
    }
    void AdvanceRail(float dt) // 기존 장비 이동
    {
        Item resting = null; // 복귀 직후 보호 대상
        for (int i=items.Count-1;i>=0;i--) // 제거에 안전한 역순 순회
        {
            var it = items[i]; // 현재 장비
            if (it.slot!=Belt || it==hand) // 레일 밖이거나 손에 든 장비 확인
            {
                continue; // 현재 위치 보호
            }
            float pause = Min(it.rest,dt); // 돌아온 장비의 짧은 대기
            it.rest -= pause; // 남은 보호 시간 차감
            it.pos -= (dt-pause)*Speed; // 왼쪽으로 이동
            if (it.pos<=0) // 폐기구 도착
            {
                if(AutoScrap(it)) // 설정 이하 미가공품
                {
                    Salvage(it); // 해당 장비만 제거
                    continue; // 폐기 제외
                }
                Melt(it); // 자동 폐기 수량
                items.RemoveAt(i); // 반환 없이 소멸
                continue; // 이미 폐기된 장비 제외
            }
            if (pause>0) // 복귀 위치 보호 중
            {
                resting = it; // 뒤 장비 간격 확보 대상
            }
            if (!it.warned && it.pos<=Speed*2) // 폐기 2초 전
            {
                PlayCue(it.tier>=2?Cue.Alarm:Cue.Wood); // 등급별 경고
                it.warned = true; // 중복 경고 방지
                Tell(ExitHint(it)); // 손실 안내
            }
        }
        if (resting!=null) // 복귀한 장비와 충돌 가능성
        {
            SpaceAround(resting); // 뒤 장비 겹침 방지
        }
    }

    void Transport(float dt) // 컨베이어 이동
    {
        float pixels = dt*Speed*RailUnit; // 진행 거리
        treadOffset = Repeat(treadOffset+pixels,TreadWidth); // 상판 한 장 단위 반복
        rollerAngle = Repeat(rollerAngle+pixels/11.5f*Rad2Deg,360f); // 반지름에 맞춘 회전
        while (dt>0) // 프레임이 길어도 투입 간격 유지
        {
            var next = At(Queue); // 첫 대기 장비
            bool ready = next!=null && CountSlot(Belt)<10; // 입구 투입 가능 여부
            if (ready && feed<=0) // 다음 장비 출발
            {
                next.slot = Belt; // 레일로 이동
                next.pos = Entrance; // 오른쪽 입구 배치
                next.warned = false; // 새 운송 경고 준비
                next.rest = 0; // 복귀 보호 해제
                feed = Pitch/Speed; // 이동 속도에 맞춘 다음 투입 시각
            }
            float step = ready ? Min(dt,feed) : dt; // 다음 투입 시각까지의 시간
            feed = Max(0,feed-step); // 대기 시간 차감
            AdvanceRail(step); // 같은 시간만큼 이동
            dt -= step; // 이번 프레임의 남은 시간
        }
    }
}
