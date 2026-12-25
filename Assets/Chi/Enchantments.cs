using UnityEngine; // 무작위 효과
public sealed partial class Chi // 가공 효과
{
    static readonly int[] weights={35,15,5,30,10,5}; // 첫 부여는 이로운 효과 65, 양면 25, 저주 10
    static readonly string[] magicNames={"화염 +4","혈약 공격 +20% · 체력 -1","둔화 공속 -15%","흡혈 4타마다 체력 +2","탐욕 공격 +12% · 1G","취약 방어 -2"}; // 장비 정보와 완료 알림
    const int curses=4|32; // 정화 대상
    int siphon; // 흡혈 누적 횟수
    float MagicScale => (Magic(2)?1.2f:1)*(Magic(16) && gold>0?1.12f:1); // 비용을 낼 때만 적용
    void Enchant(Item it) // 이미 보유한 효과 제외
    {
        int total=0; // 남은 가중치
        for(int i=0;i<weights.Length;i++) if((it.magic&(1<<i))==0) total+=weights[i]; // 후보 합계
        if(total==0) return; // 모든 효과 보유
        int roll=Random.Range(0,total); // 정수 추첨
        for(int i=0;i<weights.Length;i++) // 순차 구간
        {
            if((it.magic&(1<<i))!=0) continue; // 중복 제외
            roll-=weights[i]; // 이번 후보 범위
            if(roll>=0) continue; // 다음 구간
            it.magic|=1<<i; Tell(magicNames[i]); return; // 선택한 하나만 추가
        }
    }
    static string Spells(Item it) // 긴 설명 나누기
    {
        string line=""; int n=0; // 한 줄 최대 두 효과
        for(int i=0;i<weights.Length;i++) if((it.magic&(1<<i))!=0) line+=(n++%2==0?"\n":"   ")+magicNames[i]; // 효과 추가
        return line; // 표시 문구
    }
}
