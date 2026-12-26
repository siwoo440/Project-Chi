using UnityEngine; // 게임 화면과 수치 계산
using static UnityEngine.Mathf; // 범위와 반올림 처리

public sealed partial class Chi : MonoBehaviour // 전투 세션 공유
{
    bool Fits(Item it,int slot) // 교체될 물건의 보관 공간까지 확인
    {
        if (slot<12 || slot>17 || slot==it.slot || !Compatible(it,slot)) // 현재 위치와 다른 장착 칸만 허용
        {
            return false; // 잘못된 목적지
        }
        return At(slot)==null || it.slot>=0 && it.slot<12 || CountBag()<12; // 원래 보관 칸 재사용
    }
    int CountBag() // 드래그 중 별도 목록을 만들지 않고 계산
    {
        int count=0; // 보관 수량
        foreach(var a in items) // 보관 슬롯만 검사
        {
            count+=a.slot>=0 && a.slot<12?1:0; // 수량 증가
        }
        return count; // 보관 수량 반환
    }
     // 실제 보관 수량
    bool Compatible(Item it,int slot) // 이동과 안내에 같은 장착 조건 사용
    {
        int type=it.type; // 분류 기준
        if (type<20 || type>=25) // 무기와 장신구
        {
            return Weapon(type) ? slot==12 : slot>=16 && slot<=17; // 전용 부위
        }
        return slot>=13 && slot<=15 && !items.Exists(a=>a!=it && a.slot!=slot && a.slot>=13 && a.slot<=15 && a.type==type); // 같은 방어구 중복 방지
    }
    string Delta(float from,float to,bool inverse=false) // 낮을수록 유리한 간격도 반영
    {
        if(Approximately(from,to)) return from.ToString("0.##"); // 같은 수치
        string color=(to>from)!=inverse?"#76FFBC":"#FF887D"; // 변동 방향
        return $"{from:0.##} → <color={color}>{to:0.##}</color>"; // 수치와 색상
    }
    int ActiveMask() // 현재 발동 조건
    {
        int bits=0; // 세트별 비트
        for(int i=0;i<5;i++) if(SetActive(i)) bits|=1<<i; // 완성 여부
        return bits; // 결과
    }
    string CompareGear(Item it) // 착용 결과를 계산한 뒤 원상 복구
    {
        if (it.slot>=12 && it.slot<=17) // 이미 효력이 있는 물건
        {
            return "현재 착용 중"; // 중복 계산 방지
        }
        int dest=-1; // 교체 대상
        for (int i=12;i<18;i++) // 장착 가능 칸 탐색
        {
            if (!Fits(it,i)) // 부위와 보관 여유 검사
            {
                continue; // 표시할 수 없는 항목 건너뛰기
            }
            if (Slot(i).Contains(pointer)) // 가리키는 칸 우선
            {
                dest=i; // 교체 대상 확정
                break; // 일치하는 위치에서 탐색 중단
            }
            if (dest<0 || At(i)==null) // 빈칸 우선
            {
                dest=i; // 기본 위치
            }
        }
        if (dest<0) // 여유 공간 없음
        {
            return "교체하려면 보관함을 비워 주세요"; // 실패 원인
        }
        var old=At(dest); // 기존 장비
        int origin=it.slot; // 원위치
        int active=ActiveMask(); // 기존 세트
        float dps=BaseDps; // 원본 위치
        int power=Power,guard=Guard,life=MaxHp; // 기존 능력
        float gap=Interval/(Magic(4)?0.85f:1),reach=Reach,dodge=Evade; // 저주를 포함한 간격
        try // 장착 계산식을 그대로 사용
        {
            if (old!=null) // 기존 효력 잠시 제외
            {
                old.slot=Queue; // 장착 범위 밖으로 분리
            }
            it.slot=dest; // 새 효과 적용
            string swap="<color=#FFD78E>"+(old==null?"빈칸에 장착":"교체   /   "+gear[old.type].name)+"</color>"; // 사라지는 효과
            string changes=""; // 세트 변동
            int after=ActiveMask(); // 교체한 세트
            for(int i=0;i<5;i++) // 종류별 비교
            {
                if(((active^after)&(1<<i))==0) continue; // 효과가 바뀌는 세트만 표시
                bool gain=SetActive(i); // 장착 후 완성 여부
                changes+=(gain?"\n<color=#79F7C2>완성   ":"\n<color=#FFA18D>해제   ")+setNames[i]+"   ·   "+benefits[i]+(gain?" 획득":" 소멸")+"</color>"; // 기존 효과 손실과 신규 효과 분리 // 변동만 추가
            }
            string core=$"공격 {Delta(power,Power)}    방어 {Delta(guard,Guard)}    체력 {Delta(life,MaxHp)}"; // 생존과 화력
            string rate=$"기본 초당 피해 {Delta(dps,BaseDps)}"+changes; // 장비 조합
            if(king!=null) return gear[it.type].name+"  ·  "+(old==null?"빈칸":gear[old.type].name+" 교체")+"\n"+core+"\n"+rate; // 보스용 요약
            return $"{swap}\n{core}\n간격 {Delta(gap,Interval/(Magic(4)?0.85f:1),true)}초    사거리 {Delta(reach,Reach)}    회피 {Delta(dodge*100,Evade*100)}%\n{rate}"; // 일반 비교
        }
        finally // 미리보기는 이동이나 자원 소모 없이 종료
        {
            it.slot=origin; // 집은 위치 유지
            if (old!=null) // 원래 장착품 복원
            {
                old.slot=dest; // 기존 효과 보존
            }
        }
    }
}
