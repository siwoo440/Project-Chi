using UnityEngine; // 업적 저장

public sealed partial class Chi : MonoBehaviour // 영구 도전 기록
{
    int achieved,claimed; // 달성과 보상 수령 비트
    static readonly string[] goals={"알뜰한 승리 · 폐기 없이 승리","명장의 손길 · +5 무기 보유","저주받은 자 · 저주 세트 완성","기사단 · 기사단 세트로 승리","황금빛 · 전설 장비 획득","맨손 승부 · 무기 없이 승리","장인의 첫걸음 · 강화 1회 시도","재활용 · 한 도전에서 3개 분해","합성 입문 · 장비 합성 1회"}; // 6업적 3의뢰
    void RecordGoals(bool won=false) // 한 판 안에서 조건 확인
    {
        if(lesson!=0 || role<0) return; // 실습과 무직 시험 제외
        int before=achieved; // 변경 시에만 저장
        if(won && lost==0) achieved|=1; // 폐기 없음
        if(SetActive(4)) achieved|=4; // 저주
        if(won && SetActive(0)) achieved|=8; // 기사단
        if(won && weapon<0) achieved|=32; // 비무장
        if(report.attempts>0) achieved|=64; // 강화
        if(report.salvaged>=3) achieved|=128; // 분해
        if(report.fusions>0) achieved|=256; // 합성
        foreach(var it in items) // 보유 기록
        {
            if(it.level==5) achieved|=2; // 최고 강화
            if(it.tier==4) achieved|=16; // 전설
        }
        report.earned|=achieved&~before; // 이번 도전의 새 달성
        if(achieved!=before) SaveMeta(); // 새 조건 기록
    }
    void Claim(int index) // 한 번만 지급
    {
        int bit=1<<index; // 대상
        if((achieved&bit)==0 || (claimed&bit)!=0) return; // 조건과 중복
        tokens++; // 조각 1개
        claimed|=bit; // 수령 상태
        SaveMeta(); // 재화 동시 저장
    }
    void DeedView() // 기록과 게시판
    {
        bool task=room=="quests"; // 의뢰 구분
        page.Label("facilityTitle",(task?"의뢰 게시판":"명예의 전당")+"   ·   왕관 조각 "+tokens); // 보유 수량
        page.Label("facilityHint","달성한 항목을 누르면 최초 한 번 왕관 조각 1개를 받습니다"); // 규칙
        for(int i=0;i<6;i++) // 행
        {
            page.Show("entry"+i,!task || i<3); // 항목 수
            if(task && i>=3) continue; // 여백
            int index=task?6+i:i,bit=1<<index; // 기록 식별
            bool done=(achieved&bit)!=0,paid=(claimed&bit)!=0; // 수령 자격
            page["entry"+i].button.interactable=done && !paid; // 중복 방지
            page["medal"+i].image.texture=page.equipment[new[]{25,11,18,24,6,22,2,12,7}[index]]; // 표식
            page.Label("entry"+i+"Text",goals[index]+"\n"+(paid?"수령 완료":done?"보상 받기":"미달성")); // 상태
        }
    }
}
