using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    static string SaveKey => Key("chi.run.v1"); // 현재 런 저장 이름
    [Serializable] // 이어하기 자료 형식
    class Snapshot // 지역 완료 상태
    {
        public int hp,gold,gems,iron,dust,stones,serial,lost; // 체력과 재화 및 번호
        public RunReport report; // 도전 내역
        public bool mine; // 완료 지역
        public long savedAt; // 기존 기록에는 0으로 읽히는 저장 시각
        public int challenge; // 난이도
        public int jobIndex; // 구버전 0은 직업 없음
        public int traits; // 이번 도전 선택
        public float feed,clock,travel; // 진행 시간
        public List<Item> items; // 장비와 가공 상태
        public List<int> pool; // 시작 시점의 무기 목록
    }
    void SaveRest() // 정비를 떠날 때만 기존 완료 지점을 갱신
    {
        if(!cleared || hp<=0 || touring || lesson!=0 || !PlayerPrefs.HasKey(SaveKey)) return; // 사망과 실습 도전은 제외
        EndDrag(); // 들고 있던 레일 장비를 돌려놓은 후 저장
        SaveRun(); // 보상은 다시 지급하지 않음
    }
    void OnApplicationQuit() // 정상 종료 시 정비 보존
    {
        if(Session==this && !Testing && mode!="title" && mode!="town") SaveRest(); // 임시 씬 관리자와 검증 도전 제외
    }
    void SaveRun() // 지역 완료 시 저장
    {
        if(hp<=0) return; // 사망 상태는 저장하지 않음
        var save = new Snapshot(); // 저장 대상 생성
        save.report=report; // 누적 저장
        save.mine=underground; // 지역 저장
        save.challenge=difficulty; // 이어하기용
        save.jobIndex=role+1; // 이전 저장 호환
        save.traits=traits; // 선택 결과
        save.hp = hp; // 현재 체력
        save.gold = gold; // 남은 골드
        save.gems = gems; // 보석 수량
        save.iron = iron; // 철 조각
        save.dust = dust; // 마력 가루
        save.stones = stones; // 강화석
        save.serial = serial; // 고유 번호 기준
        save.lost = lost; // 폐기 개수
        save.savedAt=DateTime.UtcNow.Ticks; // 시간대 변경 시에도 실제 저장 시각 유지
        save.feed = feed; // 다음 투입 시간
        save.travel = travel; // 전투 중 멈춘 배경 위치 보관
        save.clock = clock; // 누적 시간
        save.items = items; // 단일 소유 목록
        save.pool = pool; // 현재 해금 범위
        EndDrag(); // 집은 장비를 안전하게 원위치로 보내고 남은 유예도 저장
        PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(save)); // 진행 기록
        PlayerPrefs.Save(); // 저장 완료
    }
    bool GoodSave(Snapshot save) // 복원 전 검사
    {
        if(save==null || save.items==null || save.pool==null || save.hp<=0) return false; // 사망 저장 거부
        if(save.challenge<0 || save.challenge>2 || save.jobIndex<0 || save.jobIndex>6 || save.traits<0 || save.traits>=(1<<names.Length) || save.gold<0 || save.gems<0 || save.iron<0 || save.dust<0 || save.stones<0 || save.lost<0) return false; // 범위 검사
        if(float.IsNaN(save.clock) || float.IsInfinity(save.clock) || save.clock<0 || !(save.feed>=0 && save.feed<1000) || !(save.travel>=0 && save.travel<1000000)) return false; // 시간 검사
        int selectedCount=0; // 보유 특성 수
        for(int i=0;i<names.Length;i++) if((save.traits&(1<<i))!=0) selectedCount++; // 특성 비트
        if(selectedCount>(save.mine?6:3)) return false; // 다음 선택 후보 수 보장
        int held=0; // 레일 수
        var seen=new HashSet<int>(); // 무기 중복
        foreach(int id in save.pool) if(id<0 || id>=gear.Length || !Weapon(id) || !seen.Add(id) || id>=27 && !save.mine) return false; // 목록 확인
        if(save.mine && (!seen.Contains(27) || !seen.Contains(28))) return false; // 광산 전용 무기
        foreach(var it in save.items) // 개별 항목
        {
            if(it==null || !(it.rest>=0 && it.rest<=0.85f) || it.mods<0 || it.mods>255 || it.id<1 || it.id>save.serial || it.tier<0 || it.tier>4 || it.level<0 || it.level>5 || it.magic<0 || it.magic>63 || !(it.remaining>=0 && it.remaining<1000)) return false; // 상태 범위
            if(it.slot==Belt && (++held>10 || it.locked || !(it.pos>=0 && it.pos<100))) return false; // 적재 한도
            if(it.slot==12 && !Weapon(it.type) || it.slot>=13 && it.slot<=15 && (it.type<20 || it.type>=25) || it.slot>=16 && it.slot<=17 && it.type!=25 && it.type!=26) return false; // 착용 부위
        }
        return true; // 구조 정상
    }
    string savedText; // 같은 파일을 매 프레임 해석하지 않도록 보관
    string savedRegion; // 이어하기 목적지
    string SaveStatus()=>PlayerPrefs.HasKey(SaveKey)?"기록 손상":"저장 없음"; // 불러올 수 없는 경우만 상태 분류
    static string SavedTime(long ticks)=>ticks>0 && ticks<=DateTime.MaxValue.Ticks?" · "+new DateTime(ticks,DateTimeKind.Utc).ToLocalTime().ToString("MM/dd HH:mm"):""; // 예전 저장 호환
    string ResumeLabel() // 유효한 저장만 표시
    {
        var source=PlayerPrefs.GetString(SaveKey,""); // 현재 자료
        if(source==savedText) return savedRegion; // 바뀌지 않은 자료
        savedText=source; savedRegion=null; // 실패 기본값
        if(source.Length==0) return null; // 기록 없음
        try // 구버전과 잘못된 자료도 검사
        {
            var file=JsonUtility.FromJson<Snapshot>(source); // 원본 읽기
            if(GoodSave(file) && file.pool.Count>=10 && UniqueSlots(file)) savedRegion=(file.mine?"수정 광산":"왕국 외곽 숲")+" · "+levels[file.challenge]+SavedTime(file.savedAt); // 진행 위치
        }
        catch(ArgumentException){return null;} // 손상 파일 거부
        return savedRegion; // 버튼 설명
    }
    static bool UniqueSlots(Snapshot save) // 중복 소유 검사
    {
        var ids=new HashSet<int>(); var occupied=new HashSet<int>(); // 식별자와 소유 칸
        foreach(var it in save.items) // 모든 장비 순회
        {
            if(!ids.Add(it.id) || it.type<0 || it.type>=29 || it.slot<Queue || it.slot>21 || it.slot==21 && (save.traits&64)==0 || it.slot>=0 && !occupied.Add(it.slot)) return false; // 중복 및 위치 확인
        }
        return true; // 정상
    }
    void ResumeRun() // 완료 지역 복구
    {
        try // 저장 내용 확인
        {
            var save = JsonUtility.FromJson<Snapshot>(PlayerPrefs.GetString(SaveKey)); // 저장 자료 읽기
            if (save==null || save.items==null || save.pool==null || save.hp<=0 || save.pool.Count<10 || !GoodSave(save)) // 자료 유효성
            {
                throw new FormatException(); // 잘못된 자료 차단
            }
            if(!UniqueSlots(save)) throw new FormatException(); // 표시와 복구 기준 통일
            ResetRun(); // 임시 상태 초기화
            items.Clear(); // 시작 장비 제거
            underground=save.mine; // 구버전은 숲
            if(underground) LoadRegion(); // 광산 복원
            items.AddRange(save.items); // 장비 복원
            pool.Clear(); // 해금 갱신 보류
            pool.AddRange(save.pool); // 이전 목록 복원
            report=save.report??new RunReport(); // 이전 저장 호환
            if(report.strikes?.Length!=29) report.strikes=new int[29]; // 기존 기록 호환
            if(report.injuries?.Length!=24 || report.sources?.Length!=24){report.injuries=new int[24]; report.sources=new string[24];} // 손상된 세부 항목만 초기화
            difficulty=save.challenge; // 메뉴 설정과 별개
            role=Clamp(save.jobIndex-1,-1,5); // 도전 직업 복원
            traits=save.traits; // 범위 검사한 선택 내역을 보상 재지급 없이 복원
            hp = save.hp; // 체력 복원
            gold = save.gold; // 골드 복원
            gems = save.gems; // 보석 복원
            iron = save.iron; // 철 복원
            dust = save.dust; // 가루 복원
            stones = save.stones; // 강화석 복원
            serial = save.serial; // 번호 복원
            lost = save.lost; // 폐기 개수 복원
            travel = save.travel; // 달린 거리 복구
            clock = save.clock; // 시간 복원
            feed = Max(0,save.feed); // 투입 대기 복원
            SpaceAround(null); // 기존 저장의 좁은 간격 보정
            wave = 3; // 지역 완료 단계
            kills = EnemyGoal; // 일반전 완료
            cleared = true; // 재보상 방지
            mode = "play"; // 정비 시작
            Tell(region.title+" 완료 · 자유 정비"); // 복귀 알림
        }
        catch (Exception error) // 손상된 저장 처리
        {
            Debug.LogWarning(error.Message); // 문제 기록
            Tell("이어하기 자료를 확인할 수 없습니다"); // 복구 오류 안내
        }
    }
}
