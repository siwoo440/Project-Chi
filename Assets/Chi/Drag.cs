using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    Item hand; // 잡은 장비
    Rect Bounds(Item it) // 선택 영역
    {
        return it.slot>=18 ? Station(it.slot-18) : it.slot==Belt ? OnBelt(it) : Slot(it.slot); // 레일 위치
    }
    void Release(Item it,Vector2 p) // 드롭 처리
    {
        for (int i=0;i<3;i++) // 제작 시설 검사
        {
            if (Station(i).Contains(p)) // 투입 위치 확인
            {
                BeginJob(it,i); // 가공 시작
                return; // 드롭 종료
            }
        }
        if (Bin.Contains(p)) // 폐기구 확인
        {
            items.Remove(it); // 영구 삭제
            lost++; // 폐기 수량 증가
            Tell("직접 폐기 · 반환 없음"); // 선택 결과 표시
            return; // 처리 완료
        }
        for (int i=0;i<18;i++) // 보관과 장착 영역 검색
        {
            if (Slot(i).Contains(p) && Move(it,i)) // 올바른 위치로 이동
            {
                return; // 처리 완료
            }
        }
        if (it.slot==Belt) // 레일 출신 여부
        {
            it.pos = Clamp((p.x-146)/106,0.45f,10); // 수직 복귀와 안전 거리
        }
    }
    void DragView() // 마우스 드래그
    {
        var e = Event.current; // 입력 정보
        Vector2 p = e.mousePosition; // 기준 화면 좌표
        if (mode!="play") // 조작 범위 확인
        {
            return; // 메뉴 입력 제외
        }
        Item hover = null; // 선택 후보
        float best = float.MaxValue; // 가장 짧은 거리
        foreach (var it in items) // 선택 가능한 장비 검색
        {
            if (it.slot==Queue || it.remaining>0) // 작업 중 장비 제외
            {
                continue; // 다음 장비
            }
            Rect r = Bounds(it); // 영역 확인
            float distance = (r.center-p).sqrMagnitude; // 중심과의 거리 비교
            if (r.Contains(p) && (distance<best || (distance==best && it.pos<hover.pos))) // 동점이면 왼쪽 우선
            {
                hover = it; // 대상 선택
                best = distance; // 거리 갱신
            }
        }
        if (e.type==EventType.MouseDown && e.button==0 && hover!=null) // 왼쪽 클릭
        {
            hand = hover; // 현재 소유 위치에서 보호
            e.Use(); // 중복 입력 방지
        }
        if (hand!=null && e.type==EventType.MouseUp && e.button==0) // 마우스 놓기
        {
            Release(hand,p); // 이동 판정
            hand = null; // 보호 종료
            e.Use(); // 드롭 입력 완료
        }
        if (hover!=null && hand==null) // 장비 정보 확인
        {
            Tooltip(hover,p); // 가공 결과 안내
        }
        if (hand!=null) // 드래그 중 확인
        {
            Pic("gear"+hand.type,new Rect(p.x-30,p.y-30,60,60)); // 커서에 표시
        }
    }
}
