using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    [Serializable] // 아이템 저장 허용
    class Item // 장비 개별 정보
    {
        public int id,type,tier,slot,level,bonus,magic,mods; // 번호와 성능 및 소유 위치
        public float duration; // 투입 당시 소요 시간
        public float pos,remaining; // 레일 위치와 남은 작업 시간
        public bool rescued; // 이번 운송 중 긴 유예를 사용했는지 기록
        public float rest; // 드래그 복귀 직후 보호 시간
        public bool locked; // 폐기 방지
        public bool warned; // 경고 재생 여부
    }
    const int Queue = -2, Belt = -1; // 대기열과 레일 구분
    readonly List<Item> items = new List<Item>(); // 생존 아이템 목록
    int serial; // 마지막 발급 번호
    Item Make(int type,int tier,int slot) // 새 아이템 생성
    {
        Item it = new Item(); // 개별 객체 생성
        it.id = ++serial; // 중복 없는 번호
        it.type = type; // 종류 지정
        it.tier = tier; // 등급 지정
        it.slot = slot; // 위치 지정
        items.Add(it); // 단일 목록에 등록
        return it; // 생성 결과
    }
    Item At(int slot) // 지정 칸의 장비 검색
    {
        foreach(var item in items) // 매 프레임 검색할 때 클로저 할당 방지
        {
            if(item.slot==slot) // 해당 칸 탐색
            {
                return item; // 첫 항목
            }
        }
        return null; // 해당 장비 반환
    }
}
