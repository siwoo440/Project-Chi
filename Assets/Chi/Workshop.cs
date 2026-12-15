using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    int selected; // 선택된 시설
    Rect Station(int i) // 작업장 범위
    {
        return new Rect(36+i*409,393,387,149); // 세 시설 간격
    }
    string Shop(int i) // 시설 이름
    {
        return i==0 ? "대장간" : i==1 ? "마법부여" : "강화 장치"; // 시설 번호 변환
    }
    void BeginJob(Item it,int i) // 제작 시작
    {
        int cost = i==0 ? 8 : i==1 ? 12 : 15; // 작업 비용
        int material = i==0 ? iron : i==1 ? dust : stones; // 필요 재료
        if (At(18+i)!=null || it.remaining>0 || gold<cost || material<1) // 시설과 재화 검사
        {
            Tell("시설 점유 중 또는 재료 부족"); // 불가 사유 알림
            return; // 차감 취소
        }
        if ((i==0 && it.type>=25) || (i==2 && (it.type>=20 || it.level>=5))) // 가공 종류 제한
        {
            Tell("이 장비는 가공할 수 없습니다"); // 대상 안내
            return; // 투입 차단
        }
        if (i==1 && it.magic==7) // 모든 효과 보유 검사
        {
            Tell("추가할 수 있는 효과가 없습니다"); // 중복 안내
            return; // 결제 차단
        }
        gold -= cost; // 가공비 차감
        iron -= i==0 ? 1 : 0; // 철 차감
        dust -= i==1 ? 1 : 0; // 가루 차감
        stones -= i==2 ? 1 : 0; // 강화석 차감
        it.slot = 18+i; // 착용 해제와 시설 점유
        it.remaining = i==0 ? 2.5f : i==1 ? 3 : 4; // 대기 시간
        selected = i; // 작업장 선택
    }
    void Craft(float dt) // 가공 진행
    {
        var k = Keyboard.current; // 번호키 입력
        if (k!=null && (k.digit1Key.wasPressedThisFrame || k.digit2Key.wasPressedThisFrame || k.digit3Key.wasPressedThisFrame)) // 시설 선택 검사
        {
            selected = k.digit1Key.wasPressedThisFrame ? 0 : k.digit2Key.wasPressedThisFrame ? 1 : 2; // 시설 지정
            Tell(Shop(selected)+" 선택 · 장비를 끌어 넣으세요"); // 투입 안내
        }
        for (int i=0;i<3;i++) // 시설 순회
        {
            var it = At(18+i); // 작업물 확인
            if (it==null || it.remaining<=0) // 빈칸 또는 완료품
            {
                continue; // 시간 차감 제외
            }
            it.remaining = Max(0,it.remaining-dt); // 남은 시간
            if (it.remaining<=0) // 완료 시점
            {
                Finish(it,i); // 결과 한 번 적용
            }
        }
    }
    void Finish(Item it,int i) // 시설 결과 처리
    {
        if (i==1) // 마법부여
        {
            int total = ((it.magic&1)==0 ? 65 : 0)+((it.magic&2)==0 ? 25 : 0)+((it.magic&4)==0 ? 10 : 0); // 남은 가중치
            int roll = Rng.Range(0,total); // 가중 추첨
            int good = (it.magic&1)==0 ? 65 : 0; // 화염 가중치
            int effect = roll<good ? 1 : roll<good+((it.magic&2)==0 ? 25 : 0) ? 2 : 4; // 중복 없는 효과
            it.magic |= effect; // 효과 저장
            Tell(effect==1 ? "화염 피해 +4" : effect==2 ? "피의 계약 · 공격 +20% · 타격 시 체력 -1" : "둔화 저주 · 공속 -15%"); // 효과 안내
            return; // 부여 완료
        }
        if (i==0) // 기본 가공
        {
            int delta = Rng.value < 0.85f ? (it.type<20 ? 2 : 1) : -1; // 성공과 실패 수치
            it.bonus += delta; // 영구 가공 보너스
            Tell("대장간  "+(delta>0 ? "성공 +" : "실패 ")+delta); // 결과 안내
            return; // 처리 완료
        }
        if (Rng.value < rules.chances[it.level]) // 단계별 성공 검사
        {
            it.level++; // 강화 성공
            Tell("강화 성공  +"+it.level); // 성공 안내
        }
        else if (it.level==4 && Rng.value<0.5f) // 최종 단계 실패 후 파손
        {
            items.Remove(it); // 장비 삭제
            stones++; // 강화석 한 개 반환
            Tell("완전 파손 · 강화석 1개 반환"); // 결과 안내
        }
        else // 파손 없는 실패
        {
            if (it.level==4 || Rng.value<0.5f) // 임시 하락 확률
            {
                it.level = Max(0,it.level-1); // 한 단계 하락
            }
            Tell("강화 실패 · 현재 +"+it.level); // 유지 또는 하락 안내
        }
    }
    void ShopsView() // 작업장 화면
    {
        for (int i=0;i<3;i++) // 시설 세 곳 표시
        {
            var r = Station(i); // 위치 확인
            var it = At(18+i); // 점유 확인
            Panel(r,i==selected ? Gold : new Color32(147,105,82,255)); // 시설 표시
            Pic("Shops",new Rect(r.x+5,r.y+4,140,140),i/3f,0,1f/3,1); // 시설 그림
            Text(new Rect(r.x+142,r.y+10,235,32),(i+1)+"   "+Shop(i),21,Gold); // 시설명
            string price = i==0 ? "8 G   ·   철 "+iron : i==1 ? "12 G   ·   가루 "+dust : "15 G   ·   강화석 "+stones; // 비용과 보유 재료
            Text(new Rect(r.x+142,r.y+44,235,26),price,16,Cream); // 재화 표시
            Text(new Rect(r.x+142,r.y+86,235,36),it==null ? "장비 넣기" : it.remaining>0 ? it.remaining.ToString("0.0")+"초" : "완료 · 끌어서 회수",17,Cream); // 상태 안내
            if (it!=null && it.remaining<=0 && it!=hand) // 완료품 확인
            {
                Panel(new Rect(r.x+42,r.y+50,66,66),Gold); // 결과물 받침
                Pic("gear"+it.type,new Rect(r.x+46,r.y+54,58,58)); // 회수 장비 표시
            }
        }
    }
}
