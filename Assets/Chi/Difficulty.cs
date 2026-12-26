using UnityEngine; // 난이도 보정
public sealed partial class Chi // 다음 도전 설정과 진행 중인 난이도 구분
{
    static readonly string[] levels={"일반","길잡이","시련"}; // 이전 저장은 0으로 복구
    int difficulty,nextDifficulty; // 현재 도전과 새 도전
    bool pickingLevel; // 메뉴의 선택창
    static int LevelHealth(int raw,int level)=>level==1?Mathf.Max(1,raw*85/100):level==2?(raw*115+99)/100:raw; // 소수점은 유리한 방향으로
    static int LevelPower(int raw,int level)=>Mathf.Max(1,raw+(level==1?-1:level==2?1:0)); // 적 기본 공격
    bool LevelAction(string key) // 메뉴 전용 입력
    {
        if(mode!="title") return false; // 게임 중 변경 불가
        if(!pickingLevel && key=="tierMenu"){pickingLevel=true;return true;} // 선택창 열기
        if(!pickingLevel) return false; // 기존 명령 처리
        if(key=="closeLevel") pickingLevel=false; // 변경 취소
        if(key.StartsWith("levelPick") && int.TryParse(key.Substring(9),out int id) && id>=0 && id<3) // 세 단계
        {
            nextDifficulty=id; pickingLevel=false; // 다음 새 게임 전용
            if(!Testing){PlayerPrefs.SetInt("chi.difficulty",id); PlayerPrefs.Save();} // 테스트에서는 사용자 값 보호
        }
        return true; // 배경 클릭 차단
    }
    void LevelView() // 메뉴에 현재 선택 표시
    {
        page.Label("tierMenuText","새 도전 난이도     "+levels[nextDifficulty]+"   〉"); // 현재 선택
        page.Show("levelPanel",pickingLevel); // 선택창
        if(!pickingLevel) return; // 보이지 않을 때 갱신 중지
        for(int i=0;i<3;i++) // 선택 강조
        {
            bool chosen=i==nextDifficulty; // 선택 중
            page.Label("choiceState"+i,chosen?"선택 중":"선택하기"); // 색과 글자
            page["levelPick"+i].image.color=chosen?new Color32(255,214,113,255):new Color32(133,103,94,255); // 금색 테두리
        }
    }
}
