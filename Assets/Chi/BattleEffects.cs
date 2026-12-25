using UnityEngine; // 게임 화면과 수치 계산
using static UnityEngine.Mathf; // 범위와 반올림 처리

public sealed partial class Chi : MonoBehaviour // 전투 세션 공유
{
    struct DefeatFx // 처치 지점과 보상
    {
        public int kind,coins; // 대상과 실제 골드
        public float x,until; // 최초 위치와 만료
    }
    readonly DefeatFx[] drops=new DefeatFx[7]; // 동시 처치 수용
    int lastDrop; // 재사용 위치
    float tremor; // 강타 잔여 시간
    float Shake => vibration && clock<tremor ? Sin((tremor-clock)*115)*(tremor-clock)*23 : 0; // 배경만 진동
    void Vanish(Mob m) // 소환수에게는 보상 없음
    {
        drops[lastDrop]=new DefeatFx{kind=m.kind,x=m.X,until=clock+0.84f,coins=wave<3?species[m.kind].coins:0}; // 퇴장 잔상
        lastDrop=(lastDrop+1)%drops.Length; // 다음 자리
    }
    void BattleEffects() // 충격과 보상
    {
        for(int i=0;i<drops.Length;i++) // 독립된 처치 효과
        {
            var d=drops[i]; // 한 건
            float t=1-(d.until-clock)/0.84f; // 경과율
            string ghost="ghost"+i,coin="coin"+i; // 재사용 대상
            page.Show(ghost,t<0.45f); // 처치 잔상
            page.Show(coin,t<1 && d.coins>0); // 실제 골드만
            if(t>=1) // 만료
            {
                continue; // 표시할 수 없는 항목 건너뛰기
            }
            CreatureArt(page[ghost].image,d.kind); // 몬스터 외형
            page[ghost].image.color=new Color(1,0.73f,0.6f,Clamp01(1-t/0.45f)); // 소멸
            page.Shift(ghost,d.x-66+125*t,229+(underground?12:FootOffsets[d.kind])-Sin(t*7)*24); // 반동
            page.Label(coin,"+"+d.coins+" G"); // 지급액
            page.Shift(coin,Lerp(d.x-42,1036,t*t),Lerp(218,14,t)-74*Sin(PI*t)); // 골드 칸으로 포물선 이동
        }
        float flash=Clamp01((invincible-0.17f)/0.18f); // 피격 직후
        page["hero"].image.color=Color.Lerp(Color.white,new Color(1,0.42f,0.48f),flash); // 순간 홍조
        var actor=page["hero"].image; // 실제 전투 캐릭터
        bool hitting=swing>0; // 공격 중 장비 교체 보호
        int row=hitting || Engaged || cleared ? Stance(hitting?fired:weapon) : -1; // 교전 자세
        int span=row==0?124:row==1?218:row==2?158:row==3?166:148; // 프레임별 발 높이 보정
        actor.texture=row<0?page.sword:page.stances; // 걷기와 교전 분리
        actor.rectTransform.sizeDelta=new Vector2(span,span); // 실제 키 맞춤
        if(row>=0) // 추가 무기 계열
        {
            int pose=hitting?Clamp((int)((SwingTime-swing)*5/SwingTime),0,4):0; // 준비부터 복귀까지
            actor.uvRect=new Rect(pose/5f,(3-row)/4f,0.2f,0.25f); // 160픽셀 셀 좌표
        }
        page.Shift("hero",Round(HeroStep-12*flash+(148-span)*0.5f),148-span); // 짧은 반동
        bool casting=glow>0; // 스킬 시전
        float u=casting?1-glow/0.4f:1-swing/SwingTime; // 궤적의 진행률
        bool heavy=fired==2 || fired==8 || fired==10 || fired==11 || fired==12; // 중량 무기
        for(int i=0;i<12;i++) // 연속된 불꽃
        {
            string k="trail"+i; // 잔광
            float v=u-i*0.024f; // 뒤따르는 조각
            bool show=v>=0 && v<=1 && (casting || swing>0 && firedRange<4); // 원거리는 기존 투사체
            page.Show(k,show); // 가시성
            if(!show) // 범위 밖
            {
                continue; // 표시할 수 없는 항목 건너뛰기
            }
            float angle=casting?v*PI*2+i*0.19f:(v-0.5f)*2.8f; // 회전 또는 반원
            float radius=casting?52+v*35:heavy?84:62; // 무기별 반경
            float x=casting?center:370+HeroStep; // 효과 중심
            float y=casting && lastSkill==1?244+v*76:294+Sin(angle)*radius; // 빙결은 나선
            page.Shift(k,x+Cos(angle)*radius,y); // 전투 공간만 사용
            var art=page[k].image; // 잔광 조각
            art.color=casting && lastSkill>0 ? new Color(0.32f,0.92f,1,1-i/14f):new Color(1,0.88f-i*0.04f,0.4f,1-i/14f); // 냉기와 참격
            art.rectTransform.localRotation=Quaternion.Euler(0,0,-angle*Rad2Deg); // 궤적 정렬
            art.rectTransform.localScale=Vector3.one*(heavy && !casting?1.5f:1); // 중량감
        }
    }
}
