using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    string back = "title"; // 이전 화면
    float musicVolume; // 전투 음악 음량
    bool vibration; // 화면 흔들림 설정
    public void MusicLevel(float gain) // 음악 설정
    {
        musicVolume=Clamp01(gain); // 안전한 범위
        PlayerPrefs.SetFloat(Key("chi.music"),musicVolume); // 사용자 설정
    }
    float volume; // 소리 크기
    AudioSource speaker; // 소리 출력
    AudioClip bell; // 방울 소리
    bool motion; // 메뉴 움직임
    void Setup() // 환경설정 불러오기
    {
        mode = "title"; // 첫 화면
        motion = PlayerPrefs.GetInt("chi.motion",1)==1; // 배경 움직임 설정
        volume = PlayerPrefs.GetFloat("chi.volume",0.55f); // 소리 크기 복원
        musicVolume=Testing?0.55f:PlayerPrefs.GetFloat("chi.music",volume); // 이전 통합 음량 호환
        vibration=Testing || PlayerPrefs.GetInt("chi.shake",1)==1; // 기존 해제 유지
        speaker = GetComponent<AudioSource>(); // 기존 효과음 채널
        Compose(); // 재생 장치
        bell = AudioClip.Create("모루",7938,1,44100,false); // 짧은 효과음 생성
        float[] samples = new float[7938]; // 소리 파형
        for (int i=0;i<samples.Length;i++) // 파형 구성
        {
            float t = i/44100f; // 재생 위치
            samples[i] = (Sin(t*4147)+0.35f*Sin(t*8310))*Exp(-29*t)*0.4f; // 서서히 사라지는 금속음
        }
        bell.SetData(samples,0); // 효과음 저장
    }
    void Ping(float pitch) // 효과음 재생
    {
        speaker.pitch = pitch; // 음높이 조절
        speaker.PlayOneShot(bell,volume); // 저장 음량 적용
    }
    void NewRun() // 새 런 시작
    {
        PlayerPrefs.DeleteKey(SaveKey); // 이전 런 무효화
        PlayerPrefs.Save(); // 변경 기록
        ResetRun(); // 새 도전
        difficulty=nextDifficulty; // 새로 시작할 때만 반영
        BeginRole(nextRole); // 직업과 주무기
        Offer(); // 시작 장비와 재화 지급
        mode = "play"; // 전투 시작
    }
    void Controls() // 메뉴와 패배 전환
    {
        if (mode=="dead" && PlayerPrefs.HasKey(SaveKey)) // 사망 시 이전 기록 확인
        {
            PlayerPrefs.DeleteKey(SaveKey); // 진행 기록만 무효화
            PlayerPrefs.Save(); // 디스크 반영
        }
        if (Keyboard.current?.escapeKey.wasPressedThisFrame==true) // 메뉴 단축키
        {
            if(studyOpen){CloseStudy(); return;} // 결과 폐기
            if(pickingLevel){pickingLevel=false; return;} // 선택 취소
            if(ratingOpen){ratingOpen=false;return;} // 응답 취소
            if(detailsOpen){detailsOpen=false; return;} // 상세 기록 닫기
            if(mode=="town") // 마을에서 나가기
            {
                if(room!="") room=""; // 시설 먼저 닫기
                else mode=back="title"; // 이전 메뉴
                return; // 이동
            }
            if (mode=="play" && hand!=null) // 드래그 취소 우선
            {
                EndDrag(); // 원래 자리로 복귀
                return; // 일시정지 전환 방지
            }
            if (mode=="play" || mode=="pause") // 플레이와 정지 전환
            {
                hand = null; // 잡은 장비 원위치
                mode = mode=="play" ? "pause" : "play"; // 전체 진행 정지 또는 재개
            }
            else if (mode=="options" || mode=="help" || mode=="collection" || mode=="credits" || mode=="confirm") // 보조 화면 확인
            {
                mode = back; // 이전 화면 복귀
            }
        }
    }
    void Open(string screen) // 화면 이동
    {
        if(screen=="title" && mode=="pause") SaveRest(); // 자유 정비 중 메뉴로 나갈 때 자동 저장
        back = mode; // 이전 화면 기억
        mode = screen; // 화면 전환
        notice = 0; // 전투 알림 숨김
    }
}
