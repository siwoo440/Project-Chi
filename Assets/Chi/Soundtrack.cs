using UnityEngine; // 게임 화면과 수치 계산
using static UnityEngine.Mathf; // 범위와 반올림 처리

public sealed partial class Chi : MonoBehaviour // 전투 세션 공유
{
    enum Cue { Blade,Wood,Arcane,Hit,Dodge,Coin,Roll,Hammer,Win,Shatter,Fall,Alarm } // 사건별 효과음
    const int Rate=22050; // 단일 채널 표본 주파수
    readonly AudioClip[] cues=new AudioClip[12]; // 짧은 소리 캐시
    AudioClip woods,throne; // 숲과 왕 테마
    static AudioClip Clip(string name,float[] data) // 합성 결과를 한 번 업로드
    {
        var clip=AudioClip.Create(name,data.Length,1,Rate,false); // 모노 파형
        clip.SetData(data,0); // 샘플 적용
        return clip; // 재사용
    }
    static AudioClip Theme(bool boss) // 여덟 마디 반복곡
    {
        int beat=boss?4410:5512; // 8분음표 길이
        int[] roots=boss?new[]{38,38,34,33,38,41,36,33}:new[]{50,45,47,43,50,47,43,45}; // 저음 진행
        int[] tune=boss?new[]{0,7,12,3,7,0,3,7,12,10,7,3,0,3,7,10}:new[]{12,7,4,7,14,12,7,4,7,12,16,14,12,7,4,7}; // 선율
        float[] data=new float[beat*64]; // 여덟 마디
        var noise=new System.Random(47); // 전투 난수 독립
        for(int n=0;n<64;n++) // 음표 단위 합성
        {
            int root=roots[n/8]; // 기준음
            float bass=440*Pow(2,(root-69)/12f); // 주파수
            int note=tune[(n+(n>=32?4:0))%16]; // 후반 변주
            if(!boss && (root==47 || root==45) && (note==4 || note==16)) // 단화음
            {
                note--; // 3음 조정
            }
            float lead=bass*Pow(2,(note+12)/12f); // 상성부
            for(int j=0;j<beat;j++) // 샘플별 악기 혼합
            {
                float t=j/(float)Rate,r=2*PI*t; // 경과 시간
                float envelope=Min(1,t*180)*Min(1,(beat-j)/240f); // 양 끝 클릭 방지
                float pluck=(Sin(r*lead)+0.23f*Sin(2*r*lead))*Exp(-12*t); // 현악
                float low=Sin(r*bass)*Exp(-5*t)*(n%2==0?1:0.4f); // 저음
                float drum=n%(boss?2:4)==0?Sin(r*(91-145*t))*Exp(-20*t):0; // 북
                float hat=n%4==2?((float)noise.NextDouble()-0.5f)*Exp(-36*t):0; // 잔 타악기
                data[n*beat+j]=envelope*(0.20f*pluck+0.25f*low+(boss?0.43f:0.2f)*drum+0.19f*hat); // 여유 음량 확보
            }
        }
        return Clip(boss?"왕의 진군":"숲길의 아침",data); // 반복 구간
    }
    void Compose() // 로딩 중 한 번만 준비
    {
        woods=Theme(false); // 숲
        throne=Theme(true); // 보스
        int[] pitch={725,196,920,102,550,1320,390,240,660,370,170,840}; // 사건별 음역
        var noise=new System.Random(7); // 효과 전용
        for(int k=0;k<cues.Length;k++) // 효과별 음색
        {
            var data=new float[Rate/4]; // 0.25초
            for(int j=0;j<data.Length;j++) // 짧은 감쇠
            {
                float t=j/(float)Rate; // 시간
                float r=2*PI*pitch[k]*t*(1+(k%2==0?1:-1)*t); // 위아래로 음이 변화
                float grain=((float)noise.NextDouble()-0.5f)*(k==9 || k==3 || k==0?1:0.12f); // 파편 질감
                data[j]=(Sin(r)+0.33f*Sin(1.5f*r)+grain)*Min(1,t*550)*Exp(-22*t)*0.32f; // 짧은 타격음
            }
            cues[k]=Clip(((Cue)k).ToString(),data); // 캐시
        }
    }
    void PlayCue(Cue cue) // 개별 효과 재생
    {
        if(!Testing && volume>0) // 무음 시험에서 소리 제외
        {
            speaker.pitch=1; // 기본 피치
            speaker.PlayOneShot(cues[(int)cue],volume); // 설정 연동
        }
    }
    void Music() // 전투 씬 전용 재생 채널
    {
        var track=page.music; // 장면에 저장한 소스
        var next=king==null?woods:throne; // 보스 등장 시 전환
        track.volume=musicVolume*0.46f; // 효과음보다 낮게
        if(track.clip!=next) // 반복 재시작 방지
        {
            track.clip=next; // 교체
            track.mute=Testing; // 촬영 검사는 출력만 차단
            if(!Testing || capture) // 촬영에서도 실제 재생 상태 확인
            {
                track.Play(); // 반복
            }
        }
    }
}
