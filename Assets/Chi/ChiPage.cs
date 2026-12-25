using System; // 직렬화 기능
using System.Collections.Generic; // 연결 목록
using UnityEngine; // 유니티 기본 기능
using UnityEngine.UI; // 화면 구성 요소

public sealed class ChiPage : MonoBehaviour // 씬마다 저장된 화면 연결
{
    [Serializable] // 인스펙터 표시
    public sealed class Element // 화면 요소와 표시 정보
    {
        public string key; // 요소 식별자
        public RectTransform rect; // 편집한 위치와 크기
        public RawImage image; // 투명 그림
        public Text text; // 한글 문구
        public Button button; // 클릭 영역
        internal Vector2 origin; // 원래 위치
        internal float width; // 최초 너비
    }
    public Texture deepBg,deepTrack; // 광산 결과 배경
    public Texture mineEnemies; // 광산 몬스터 그림판
    public bool mine; // 광산 씬 표시
    public string screen; // 화면 종류
    public RectTransform surface; // 기준 화면
    public Element[] links; // 하이라키 요소 목록
    public Texture sword,stances; // 원본과 추가 공격 동작
    public Texture2D[] equipment,creatures; // 장비와 몬스터 원본
    public AudioSource music; // 전투 전용 반복 음악
    public Slider songLevel; // 별도 음악 음량
    public void SetMusicLevel(float value) // 인스펙터에서 음악만 조정
    {
        Chi.Session.MusicLevel(value); // 전역 음량 반영
    }
    public Slider volume; // 음량 조절 막대
    public Toggle autoRoll; // 전투 씬의 자동 뽑기 체크박스
    readonly Dictionary<string,Element> map = new Dictionary<string,Element>(); // 이름별 요소 연결
    public Element this[string key] => map[key]; // 연결된 요소 찾기
    bool layoutCaptured; // 스크립트 재로드 전 기준 위치 보관 여부
    public void Bind() // 이 화면의 요소와 위치 등록
    {
        map.Clear(); // 기존 연결 정리
        foreach (var part in links) // 저장된 요소 순회
        {
            map.Add(part.key,part); // 이름 등록
            if (!layoutCaptured) // 최초 연결 시에만 기준값 저장
            {
                part.origin = part.rect.anchoredPosition; // 시작 위치 보관
                part.width = part.rect.rect.width; // 체력 막대 원래 길이 보관
            }
        }
        layoutCaptured = true; // 움직인 배경과 줄어든 막대의 기준값 유지
    }
    public void Click(string command) // 인스펙터 버튼 연결
    {
        Chi.Session.SelectAction(command); // 선택한 버튼 처리
    }
    public void ShowAutoRoll(bool active) // 자동 뽑기 표시
    {
        if (autoRoll==null) // 체크박스가 없는 화면
        {
            return; // 표시 생략
        }
        autoRoll.SetIsOnWithoutNotify(active); // 클릭 재호출 없이 상태 복원
        autoRoll.targetGraphic.color = active ? new Color32(255,210,97,255) : new Color32(23,16,34,255); // 선택한 칸만 금색으로 강조
    }
    public void SetVolume(float value) // 인스펙터 슬라이더 연결
    {
        Chi.Session.SetSound(value); // 효과음 변경
    }
    public void Show(string key,bool visible) // 표시 상태 변경
    {
        var obj = map[key].rect.gameObject; // 기존 요소 선택
        if (obj.activeSelf!=visible) // 바뀐 경우만 처리
        {
            obj.SetActive(visible); // 표시 전환
        }
    }
    public void Label(string key,string value) // 문구 변경
    {
        var label=map[key].text; // 변경할 요소
        if(label.text!=value) label.text=value; // 한글과 수치 표시
    }
    public void Shift(string key,float x,float y=0) // 기준 위치에서 이동
    {
        var a = map[key]; // 기존 요소
        a.rect.anchoredPosition = a.origin+new Vector2(x,-y); // 좌표 차이 반영
    }
    public void Fill(string key,float amount) // 체력 막대 너비 변경
    {
        var a = map[key]; // 막대 선택
        a.rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,a.width*Mathf.Clamp01(amount)); // 남은 비율 적용
    }
    public Rect Area(string key) // 실제 편집 위치를 드래그 좌표로 변환
    {
        var t = map[key].rect; // 선택 영역
        var p = surface.InverseTransformPoint(t.TransformPoint(t.rect.min)); // 왼쪽 아래
        var q = surface.InverseTransformPoint(t.TransformPoint(t.rect.max)); // 오른쪽 위
        return Rect.MinMaxRect(p.x,-q.y,q.x,-p.y); // 왼쪽 위 기준 범위
    }
}
