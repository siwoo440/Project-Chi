using UnityEngine; // 게임 화면과 수치 계산
using static UnityEngine.Mathf; // 범위와 반올림 처리

public sealed partial class Chi : MonoBehaviour // 전투 세션 공유
{
    struct Number // 짧게 남는 전투 숫자
    {
        public float x,y,until; // 좌표와 만료 시각
        public string value; // 표시 문자열
        public int style; // 일반·치명·피격·회피
    }
    readonly Number[] numbers=new Number[16]; // 씬의 숫자 객체 재사용
    int cursor; // 오래된 순서로 덮어쓰기
    bool critical; // 공격 준비 때의 판정 유지
    static readonly Color[] hues={Color.white,new Color32(255,222,50,255),new Color32(255,104,93,255),Color.cyan}; // 전투 유형별 색
    void Pop(float x,string value,int style) // 같은 위치의 연속 타격 분리
    {
        float y=166; // 머리 위
        x=Clamp(x,330,1200); // 좌우 잘림 방지
        for (int row=0;row<3;row++) // 겹치면 위로 이동
        {
            bool busy=false; // 현재 줄 사용 여부
            foreach (var a in numbers) // 활성 숫자 검사
            {
                busy|=a.until>clock && Abs(a.x-x)<76 && Abs(a.y-y)<29; // 가까운 타격 구분
            }
            if (!busy) // 빈 줄 선택
            {
                break; // 일치하는 위치에서 탐색 중단
            }
            y-=34; // 다음 표시 위치
        }
        numbers[cursor]=new Number{x=x,y=y,until=clock+0.76f,value=value,style=style}; // 게임 시간만 사용
        cursor=(cursor+1)%numbers.Length; // 순환
    }
    void ShowNumbers() // 이동과 소멸
    {
        for(int i=0;i<numbers.Length;i++) // 고정된 표시 슬롯
        {
            var a=numbers[i]; // 한 건
            string key="hit"+i; // 장면 연결
            float left=a.until-clock; // 남은 시간
            page.Show(key,left>0); // 만료 숨김
            if(left<=0) // 빈 슬롯
            {
                continue; // 표시할 수 없는 항목 건너뛰기
            }
            var t=page[key].text; // 글꼴과 색
            t.text=a.value; // 실제 피해
            t.resizeTextMaxSize=a.style==1?34:24; // 치명 강조
            Color color=hues[a.style]; // 기본 색
            color.a=Clamp01(left*4); // 서서히 소멸
            t.color=color; // 화면 반영
            page.Shift(key,a.x-52,a.y-48*(0.76f-left)); // 위로 부상
        }
    }
}
