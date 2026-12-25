using UnityEngine; // 특수 옵션 처리
public sealed partial class Chi // 일반 옵션과 가공 분리
{
    static readonly string[] runes={"공격 +2","방어 +1","체력 +6","회피 +2%p","치명 +3%p","관통 +2","공속 +4%","기술 +6%"}; // 중복 없는 특수 옵션
    System.Random runeBag; // 전투 난수에 간섭하지 않는 독립 추첨
    int Buff(int bit) // 장착한 옵션 합산
    {
        int count=0; // 합계
        foreach(var it in items) if(it.slot>=12 && it.slot<=17 && (it.mods&(1<<bit))!=0) count++; // 착용 중인 장비만
        return count; // 겹치는 장비 반영
    }
    Item Imbue(Item it) // 등급별 특수 옵션 지급
    {
        int amount=it.tier==4?runeBag.Next(2,4):it.tier==3?2:it.tier==2?runeBag.Next(1,3):it.tier; // 등급별 개수
        int n=0; for(int i=0;i<runes.Length;i++) if((it.mods&(1<<i))!=0) n++; // 기존 옵션 보존
        while(n<amount) // 빈 자리 채우기
        {
            int flag=1<<runeBag.Next(runes.Length); // 후보
            if((it.mods&flag)!=0) continue; // 중복 제외
            it.mods|=flag; n++; // 부여
        }
        return it; // 결과
    }
    static string ModLine(Item it) // 옵션 줄
    {
        string line=""; // 항목 모음
        for(int i=0;i<runes.Length;i++) if((it.mods&(1<<i))!=0) line+=(line==""?"":"   ")+runes[i]; // 순서 고정
        return line==""?"":"\n<color=#93E5F2>"+line+"</color>"; // 본문과 구분
    }
}
