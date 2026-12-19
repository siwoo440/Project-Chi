using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    [Serializable] // 장비 표 변환 허용
    class GearTable // 전체 장비 정의
    {
        public Gear[] entries = null; // 장비 목록
    }
    [Serializable] // 개별 장비 변환 허용
    class Gear // 장비 기준값
    {
        public string name="",effect=""; // 이름과 효과
        public int power=0; // 기본 공격력
        public float gap=0,reach=0; // 공격 주기와 사거리
        public bool initial=false; // 초기 제공 여부
    }
    Gear[] gear; // 장비 데이터
    static bool Weapon(int index) => index<20 || index>=27; // 기존 방어구와 장신구 번호 보존
    int Rating(Item it) => RatingAt(it,it.level); // 현재 공격력
    int RatingAt(Item it,int level) // 무기 실제 공격력
    {
        int raw = Max(1,gear[it.type].power+it.bonus); // 기초 가공 적용
        return FloorToInt(raw*(1+level*0.1f+it.tier*0.08f)); // 강화와 등급 적용
    }
}
