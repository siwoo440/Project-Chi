using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    int weapon => At(12)?.type ?? -1; // 현재 무기 확인
    int Power => weapon < 0 ? 5 : FloorToInt((Rating(At(12))+Worn(22))*(1+0.05f*Worn(25))); // 기본 공격력
    float Reach => weapon < 0 ? 1.5f : gear[weapon].reach; // 공격 범위
    float Interval => weapon < 0 ? 1f : gear[weapon].gap/(1-0.05f*Worn(24)); // 공격 간격
    Rect Slot(int i) // 보관과 장착 위치
    {
        return i<12 ? new Rect(25+i%3*54,121+i/3*53,50,50) : new Rect(205+(i-12)%2*52,121+(i-12)/2*53,48,50); // 위치별 화면 좌표
    }
    bool Move(Item it,int dest) // 이동 사전 검사
    {
        if (it.slot==dest) // 제자리 복귀
        {
            return true; // 변경 생략
        }
        int type = it.type; // 분류 번호
        if (dest>=12) // 장착 검사
        {
            bool valid = type<20 ? dest==12 : type<25 ? dest>=13 && dest<=15 : dest>=16; // 장착 종류 확인
            if (!valid || (type>=20 && type<25 && items.Exists(a=>a!=it && a.slot!=dest && a.slot>=13 && a.slot<=15 && a.type==type))) // 방어구 중복 검사
            {
                Tell("장착 부위 또는 방어구 종류를 확인하세요"); // 장착 실패 안내
                return false; // 취소
            }
        }
        Item prev = At(dest); // 기존 장비 확인
        if (prev!=null) // 교체 시 빈칸 확인
        {
            int free = 0; // 첫 칸부터 시작
            while (free<12 && At(free)!=null && it.slot!=free) // 비어 있는 칸 검색
            {
                free++; // 다음 칸
            }
            if (free>=12 || dest<12) // 보관 불가 검사
            {
                Tell("빈 보관 칸이 필요합니다"); // 공간 안내
                return false; // 교체 중단
            }
            prev.slot = free; // 기존 장비 보관
        }
        it.slot = dest; // 새 장비 이동
        return true; // 이동 완료
    }
    void LoadoutView() // 인벤토리와 장비창
    {
        Panel(new Rect(16,89,176,249),Gold); // 보관함
        Text(new Rect(20,91,168,28),"보관함",16,Cream); // 보관함 제목
        Panel(new Rect(198,89,114,194),Gold); // 장착 영역
        Text(new Rect(199,91,111,28),"착용 중",16,Cream); // 장착 제목
        for (int i=0;i<18;i++) // 보관 칸과 장비 칸 순회
        {
            var r = Slot(i); // 칸 위치
            var it = At(i); // 장비 확인
            Panel(r,it==null ? Color.gray : Rim(it.tier)); // 등급 표시
            if (it!=null && it!=hand) // 실물 표시 여부
            {
                Pic("gear"+it.type,r); // 장비 아이콘
            }
            else if (i>=12) // 빈 장착 칸
            {
                Text(r,i==12 ? "무기" : i<16 ? "방어" : "장신",13,Cream); // 장착 부위
            }
        }
        Text(new Rect(197,289,117,34),"공 "+Power+"  방 "+Guard,16,Cream); // 현재 공격력
    }
}
