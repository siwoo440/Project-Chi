using UnityEngine; // 마우스 좌표와 선택 범위
using UnityEngine.InputSystem; // 드래그 입력

public sealed partial class Chi : MonoBehaviour // 장비 끌기와 놓기
{
    Item hand; // 손에 든 장비

    Rect Bounds(Item it) // 선택 영역
    {
        return it.slot>=18 ? Station(it.slot-18) : it.slot==Belt ? OnBelt(it) : Slot(it.slot); // 장비가 있는 위치
    }

    void ToggleLock(Item it) // 장비 보호
    {
        if(it==null || it.remaining>0) return; // 처리 중 제외
        if(it.slot==Belt) // 떨어지기 전에 보관
        {
            int free=0; // 빈칸 탐색
            while(free<12 && At(free)!=null) free++; // 사용 중인 칸 제외
            if(free==12) // 공간 확인
            {
                Tell("잠그려면 보관함 한 칸을 비워 주세요"); // 보호 실패 안내
                return; // 위치 유지
            }
            it.slot=free; // 레일에서 이동
        }
        it.locked=!it.locked; // 보호 전환
        Tell(it.locked?"장비 잠금  ·  L로 해제":"잠금 해제"); // 상태 안내
    }
    void Release(Item it,Vector2 p) // 입력한 목적지에만 이동
    {
        if(lesson>0) // 실습 중 직접 놓기
        {
            if(lesson!=2 && lesson!=5 && lesson!=6 && lesson!=7) return; // 잠금 및 기술 단계 제외
            bool valid=it==practice && page.Area(focusKeys[lesson]).Contains(p); // 장비와 목적지 확인
            CountPlacement(valid,it!=practice); // 시도 단위 기록
            if(!valid) return; // 취소와 동일한 위치 복귀
        }
        if(it.locked && (Bin.Contains(p) || page.Area("salvage").Contains(p))) // 파괴 제한
        {
            Tell("잠긴 장비입니다  ·  L로 해제"); // 안내
            return; // 원래 위치
        }
        if(page.Area("salvage").Contains(p)) // 분해대에 직접 놓기
        {
            Salvage(it); // 재료 회수
            return; // 다른 영역 제외
        }
        for (int i=0;i<3;i++) // 제작 시설 검사
        {
            if (Station(i).Contains(p)) // 투입 위치 확인
            {
                BeginJob(it,i); // 가공 조건 검사와 투입
                return; // 드롭 종료
            }
        }
        if (Bin.Contains(p)) // 폐기구 안에 직접 놓은 경우
        {
            items.Remove(it); // 영구 삭제
            report.manual++; // 직접 폐기 구분
            Melt(it); // 폐기 수량 증가
            bool salvage=Has(4) && Random.value<0.35f; // 직접 폐기만 재활용
            iron+=salvage?1:0; // 철 회수
            Tell(salvage?"재활용 · 철 +1":"직접 폐기 · 반환 없음"); // 선택 결과 표시
            return; // 처리 완료
        }
        for (int i=0;i<18;i++) // 보관과 장착 영역 검색
        {
            if (Slot(i).Contains(p)) // 놓은 칸 검사
            {
                Move(it,i); // 허용된 경우에만 이동
                return; // 실패 시 기존 소유 위치 유지
            }
        }
    }

    void EndDrag(Vector2? destination = null) // 놓기와 취소 공통 처리
    {
        var it = hand; // 잡았던 장비
        hand = hovered = null; // 드래그와 도움말 정리
        if (it==null) // 선택 장비 확인
        {
            return; // 빈손 입력 무시
        }
        if (destination.HasValue) // 직접 놓은 경우
        {
            Release(it,destination.Value); // 유효한 대상에만 이동
        }
        if (it.slot==Belt && items.Contains(it)) // 취소하거나 이동에 실패한 레일 장비
        {
            bool rescue=it.pos<=Speed && !it.rescued; // 최초 한 번만 연장
            it.rescued|=rescue; // 단순 취소는 재투입이 아님
            it.rest=rescue?0.85f:0.2f; // 끝부분에서 다시 잡을 시간 확보
            SpaceAround(it); // 처음 집은 위치에 겹치지 않게 복귀
        }
    }

    void CancelPlacement() // 마우스와 키보드 취소
    {
        if(measuring && hand!=null) cancels++; // 실제로 잡은 장비만
        EndDrag(); // 놓기와 분리
    }
    void OnApplicationFocus(bool focused) // 창 전환 시 입력 정리
    {
        if (!focused && hand!=null) // 드래그 도중 포커스 이탈
        {
            EndDrag(); // 놓기 판정 없이 복귀
        }
    }

    void DragView() // 마우스 드래그
    {
        var mouse = Mouse.current; // 현재 마우스
        hovered = null; // 이전 설명 제거
        if(mouse!=null && mouse.rightButton.wasPressedThisFrame) // 오른쪽 취소
        {
            CancelPlacement(); return; // 누락과 구분
        }
        if (mouse==null) // 마우스 연결 해제 또는 우클릭
        {
            EndDrag(); // 선택 취소
            return; // 같은 프레임의 놓기 무시
        }
        RectTransformUtility.ScreenPointToLocalPointInRectangle(page.surface,mouse.position.ReadValue(),null,out var point); // 실제 화면 좌표 변환
        pointer = new Vector2(point.x,-point.y); // 왼쪽 위 기준 위치
        if (hand==null) // 새 장비 선택 가능
        {
            float best = float.MaxValue; // 가장 가까운 장비 거리
            foreach (var it in items) // 장비 선택 후보
            {
                if (it.slot==Queue || it.remaining>0) // 대기 또는 가공 중
                {
                    continue; // 선택 제외
                }
                Rect area = Bounds(it); // 실제 표시 영역
                float distance = it.slot==21?0:(area.center-pointer).sqrMagnitude; // 중심과의 거리
                if (area.Contains(pointer) && distance<best) // 가장 가까운 장비 확인
                {
                    hovered = it; // 마우스 아래 장비
                    best = distance; // 선택 거리 갱신
                }
            }
            if(lesson==0 && Keyboard.current?.fKey.wasPressedThisFrame==true && hovered!=null) Fuse(hovered); // 직접 합성
            if((lesson==0 || (lesson==3 || lesson==4) && hovered==practice) && Keyboard.current?.lKey.wasPressedThisFrame==true) ToggleLock(hovered); // 가리키는 장비만 보호
            if (mouse.leftButton.wasPressedThisFrame && hovered!=null) // 왼쪽 클릭
            {
                hand = hovered; // 원래 위치를 바꾸지 않고 선택
                hovered = null; // 도움말 숨기기
            }
        }
        if (hand!=null && mouse.leftButton.wasReleasedThisFrame) // 왼쪽 버튼 놓기
        {
            EndDrag(pointer); // 놓은 위치 판정
        }
        else if (hand!=null && !mouse.leftButton.isPressed) // 버튼 해제 신호 누락
        {
            EndDrag(); // 입력이 끊긴 경우 복귀
        }
    }
}
