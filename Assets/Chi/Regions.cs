using UnityEngine; // 지역 자료

public sealed partial class Chi : MonoBehaviour // 지역 선택과 데이터 검증
{
    [System.Serializable] // JSON 목록
    class RegionTable // 진행 지역과 검증 편성
    {
        public Region[] areas=null; // 순서별 편성
    }
    [System.Serializable] // 지역 명세
    class Region // 데이터 계약
    {
        public string title="",foes=""; // 지역명과 몬스터 자료 이름
        public string[] waves=null; // 각 구간의 종 번호
        public float[] intervals=null; // 생성 간격
        public float rest=15; // 보스 대기
        public int Count => waves[0].Length+waves[1].Length+waves[2].Length; // 일반전 전체
        public bool Valid() // 실행 전 구조 확인
        {
            if(string.IsNullOrEmpty(title) || string.IsNullOrEmpty(foes) || rest<0 || waves?.Length!=3 || intervals?.Length!=3) return false; // 필수 항목
            for(int i=0;i<3;i++) // 구간 확인
            {
                if(string.IsNullOrEmpty(waves[i]) || !(intervals[i]>0)) return false; // 진행 가능한 편성
                foreach(char c in waves[i]) if(c<'0' || c>'6') return false; // 일반 적만 배치
            }
            return true; // 구조 정상
        }
    }
    RegionTable mapData; // 최초 로드 후 재사용
    Region region; // 현재 편성
    int EnemyGoal => region.Count; // 표시와 검증 공통
    float SpawnGap => region.intervals[wave]; // 출현 간격
    void LoadRegion() // 실제 전투와 자동 검증 공통
    {
        mapData??=JsonUtility.FromJson<RegionTable>(Resources.Load<TextAsset>("Regions").text); // 자료 로드
        int index=underground?1:0; // 진행 상태로 숲과 광산 선택
        var next=mapData.areas[index]; // 지정 지역
        if(!next.Valid()) throw new System.FormatException("지역 설정 오류 "+index); // 잘못된 진행 방지
        if(region?.foes!=next.foes) species=JsonUtility.FromJson<Bestiary>(Resources.Load<TextAsset>(next.foes).text).entries; // 변경 시 적 목록 교체
        if(species.Length!=8) throw new System.FormatException("종 정보 누락"); // 보스 번호 확인
        region=next; // 검증 후 적용
    }
}
