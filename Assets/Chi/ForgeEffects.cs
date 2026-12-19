using UnityEngine; // 게임 화면과 수치 계산
using static UnityEngine.Mathf; // 범위와 반올림 처리

public sealed partial class Chi : MonoBehaviour // 전투 세션 공유
{
    float fallingUntil; // 폐기 연출 종료
    int fallingType; // 마지막 폐기 장비
    readonly float[] readyUntil=new float[3]; // 완료 강조
    float Duration(int i) => (i==0?2.5f:i==1?3:4)*(Has(0)?0.7f:1); // 작업과 진행 막대 공통 시간
    void Melt(Item it) // 폐기 카운트와 연출을 한 번만 처리
    {
        PlayCue(Cue.Fall); // 용광로
        lost++; // 손실 기록
        fallingType=it.type; // 그림 보관
        fallingUntil=clock+0.55f; // 낙하와 불티
    }
    void ForgeEffects() // 씬의 작업 상태 갱신
    {
        for(int i=0;i<3;i++) // 시설별 진행
        {
            var job=At(18+i); // 현재 작업
            bool busy=job!=null && job.remaining>0; // 가공 중
            page.Show("meter"+i,job!=null); // 비어 있으면 감춤
            page.Fill("meter"+i,job==null?0:1-job.remaining/(job.duration>0?job.duration:Duration(i))); // 실제 진행률
            if(readyUntil[i]>clock && job!=null) // 완료 강조
            {
                page["shop"+i].image.color=Color.Lerp(Color.green,Color.white,Abs(Sin(clock*10))); // 잠깐 점멸
            }
            float phase=clock*8; // 가공 효과 기준
            if(i==0) // 모루 위 망치
            {
                page.Show("hammer",busy); // 작업 중 표시
                page["hammer"].image.texture=page.equipment[11]; // 전투 망치 그림 재사용
                page["hammer"].rect.localRotation=Quaternion.Euler(0,0,35+40*Sin(phase)); // 내려치기
                page.Shift("hammer",0,-14*Abs(Cos(phase))); // 수직 이동
            }
            for(int j=0;j<6;j++) // 불티와 광점
            {
                string key="mote"+i+j; // 효과 슬롯
                page.Show(key,busy); // 완료 후 숨김
                float p=Repeat(clock*2+j/6f,1); // 엇갈린 주기
                float angle=phase+j*PI/3; // 공전 각도
                float x=i==0?(j-2.5f)*17*p:Cos(angle)*46; // 불티 확산 또는 회전
                float y=i==0?18-60*p+30*p*p:i==1?Sin(angle)*36:38-80*p; // 상승 기류
                page.Shift(key,x,y); // 위치 적용
            }
        }
        float t=1-(fallingUntil-clock)/0.55f; // 폐기 진행
        page.Show("molten",t<1); // 남은 연출
        if(t<1) // 장비가 안쪽으로 작아짐
        {
            page["molten"].image.texture=page.equipment[fallingType]; // 실물 대신 잔상
            page["molten"].rect.localScale=Vector3.one*(1-t); // 깊이
            page.Shift("molten",22*t,42*t); // 입구에서 용암으로
        }
        for(int j=0;j<8;j++) // 용암 불티
        {
            string key="ember"+j; // 불꽃
            page.Show(key,t<1); // 가시성
            page.Shift(key,(j-3.5f)*13*t,-Sin(PI*t)*(40+12*(j%3))); // 포물선
        }
    }
}
