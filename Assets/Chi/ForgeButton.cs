using UnityEngine; // 하이라키에 저장된 이미지
using UnityEngine.UI; // 버튼과 표시 레이어
using UnityEngine.EventSystems; // 포인터 입력

[RequireComponent(typeof(Button))] // 기존 버튼의 입력 범위 유지
public sealed class ForgeButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler // 장식 전환
{
    public Image plate; // 중앙만 늘어나는 금속판
    public Sprite face,disabled,selected; // 기본 재질과 잠김 및 선택
    public Text caption; // 글자와 판을 함께 이동
    Button target; // 기존 입력
    bool hot,held,marked; // 포인터와 선택 상태
    int last=-1; // 상태 변화만 다시 그림
    Vector2 origin; // 기준 글자 위치
    void Awake() // 입력 대상 연결
    {
        target=GetComponent<Button>(); // 원래 버튼 유지
        origin=caption.rectTransform.anchoredPosition; // 눌리기 전 좌표
    }
    public void Mark(bool active) { marked=active; } // 도감 분류
    public void OnPointerEnter(PointerEventData e){hot=true;} // 마우스 진입
    public void OnPointerExit(PointerEventData e){hot=false;} // 범위 이탈
    public void OnPointerDown(PointerEventData e){held=e.button==PointerEventData.InputButton.Left && target.IsInteractable();} // 왼쪽만
    public void OnPointerUp(PointerEventData e){held=false;} // 누름 해제
    void OnDisable(){hot=held=false;last=-1;} // 창 복귀 때 상태 재계산
    void LateUpdate() // 외부에서 설정한 사용 가능 여부 반영
    {
        bool active=target.IsInteractable(); // 부모 그룹 포함
        int state=!active?0:(marked?4:1)+(hot?(held?2:1):0); // 재질과 포인터 구분
        if(last==state) return; // 정적 UI 갱신 생략
        last=state; // 상태 캐시
        bool pressed=active && held && hot; // 범위 안에서 누름
        plate.sprite=!active?disabled:marked?selected:face; // 금속 종류
        plate.color=!active?Color.white:pressed?new Color(.78f,.72f,.78f):hot?Color.white:new Color(.91f,.9f,.93f); // 밝기
        caption.color=!active?new Color32(192,192,201,255):hot?Color.white:new Color32(255,240,205,255); // 글자 대비
        Vector2 offset=pressed?Vector2.down*2:Vector2.zero; // 이동 폭
        plate.rectTransform.anchoredPosition=offset; // 그림
        caption.rectTransform.anchoredPosition=origin+offset; // 문구
    }
}
