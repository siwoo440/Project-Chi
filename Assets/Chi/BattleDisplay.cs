using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    Vector2 pointer; // 현재 마우스 기준점
    Item hovered; // 설명 대상
    int CargoIndex(Item it) // 레일에서 표시할 순서
    {
        int order = 0; // 첫 표시 칸
        foreach (var next in items) // 레일 장비 확인
        {
            if (next==it) // 대상 발견
            {
                return order; // 현재 번호
            }
            if (next.slot==Belt) // 레일 장비 검사
            {
                order++; // 다음 번호
            }
        }
        return 0; // 초기 위치
    }
    void Icon(string key,Item it) // 하이라키 장비 그림 변경
    {
        bool show = it!=null && it!=hand; // 끌고 있는 장비 제외
        page.Show(key,show); // 표시 상태
        if (show) // 실제 장비 확인
        {
            page[key].image.texture = page.equipment[it.type]; // 연결한 그림 선택
        }
    }
    static readonly int[] FootOffsets = { 24,20,22,36,40,31,39,2 }; // 몬스터 그림마다 다른 아래쪽 여백 보정
    static readonly Rect[] cells=new[]{new Rect(0,0.52f,0.333f,0.48f),new Rect(0.334f,0.52f,0.314f,0.48f),new Rect(0.648f,0.52f,0.352f,0.48f),new Rect(0,0,0.305f,0.51f),new Rect(0.309f,0,0.301f,0.51f),new Rect(0.61f,0,0.39f,0.52f)}; // 광산의 여섯 칸
    void CreatureArt(UnityEngine.UI.RawImage art,int kind,bool? mine=null) // 지역별 이미지
    {
        if(mine??underground) // 광산 시트
        {
            int index=kind==7?5:kind%5; // 위 세 칸과 아래 세 칸
            art.texture=page.mineEnemies; // 원본
            art.uvRect=cells[index]; // 투명 여백에 맞춤
        }
        else // 숲
        {
            art.texture=page.creatures[kind]; // 개별 그림
            art.uvRect=new Rect(0,0,1,1); // 전체 표시
        }
    }
    void BattleView() // 전투판의 수치와 그림 갱신
    {
        MatchView(); // 가까운 적과 상성
        BattleEffects(); // 전투 효과 갱신
        SetView(); // 세트 현황
        TraitView(); // 특성과 보조 작업 표시
        AutoView(); // 조건과 대기 사유 표시
        ShowNumbers(); // 전투 숫자 반영
        page.Fill("life",hp/(float)MaxHp); // 남은 체력
        page.Label("hp",hp+" / "+MaxHp+(shield>0 ? "   방벽" : "")); // 체력 표시
        int portrait=Max(0,role); // 실습은 기사
        page["portrait"].image.uvRect=new Rect(portrait%3/3f,portrait<3?0.5f:0,1f/3,0.5f); // 직업 표시
        page.Label("avoid",(role<0?region.title:roles[role])+"   ·   회피 "+RoundToInt(Evade*100)+"%"); // 회피율
        page.Label("stats","공 "+Power+"   방 "+Guard); // 착용 능력치
        page.Label("gold",gold.ToString("N0")+" G"); // 소지 골드
        page.Label("gems","보석 "+gems); // 보석 수
        page.Label("lineState",$"레일 {CountSlot(Belt)}/10  ·  대기 {CountSlot(Queue)}\n분해 {report.salvaged}  ·  별가루 {report.stardust}"); // 분리 집계
        bool recycling=hand!=null && page.Area("salvage").Contains(pointer); // 회수 예정
        page["salvage"].image.color=recycling?new Color32(25,119,99,255):new Color32(104,60,39,255); // 놓을 위치 표시
        bool overFurnace = hand!=null && Bin.Contains(pointer); // 실제 폐기 범위에 든 장비 확인
        page.Show("alert",overFurnace || notice>0); // 폐기 전 안내와 전투 알림
        page.Label("note",overFurnace ? "용광로에 놓으면 장비가 사라집니다  ·  우클릭으로 취소" : note); // 놓기 전 경고
        page.Show("wave",!overFurnace && notice<=0 && king==null); // 알림이 없을 때 구간 표시
        string title = wave<3 ? region.title+"    "+(wave+1)+" / 3     처치 "+kills+" / "+EnemyGoal : species[7].name+" 등장까지 "+CeilToInt(Max(0,spawnTime))+"초"; // 구간 제목
        page.Label("stage",cleared ? region.title+"   ·   자유 정비" : title); // 완료 안내
        page.Show("roar",king!=null && roar<=2.5f); // 공격 전조
        page.Label("roarText",$"포효  {Max(0,roar):0.0}초   ·   W 차단"); // 대응 수단
        page.Show("boss",king!=null); // 보스 체력 표시
        page.Show("danger",phaseTwo && king!=null && slam<=1.8f); // 강타 예고
        if (king!=null) // 보스 생존 검사
        {
            page.Fill("kingHp",king.hp/(float)king.limit); // 보스 체력 막대
            page.Label("kingName",species[7].name+"   ·   "+(phaseTwo ? "2단계" : "1단계")+"   "+king.hp+" / "+king.limit); // 단계 안내
        }
        for (int i=0;i<7;i++) // 보스와 최대 여섯 적
        {
            page.Show("enemy"+i,i<mobs.Count); // 사용 중인 적만 표시
            if (i>=mobs.Count) // 빈 자리 확인
            {
                continue; // 다음 적
            }
            var m = mobs[i]; // 전투 중인 적
            bool boss = m.kind==7; // 왕 구분
            float bob = (m.x>m.reach ? Abs(Sin(clock*9+m.x))*5 : 0)+(underground ? 0 : m.kind==3 ? 30+Sin(clock*6)*12 : m.kind==4 && m.x>1.2f && m.x<3 ? 26 : 0); // 공중 이동
            page.Shift("enemy"+i,Round(m.X-370),-Round(bob)); // 계속 접근
            page.Show("warning"+i,m.delay<=WarningTime(m) && m.x<=m.reach && m.stun<=0); // 기절 중 제외
            page.Label("warning"+i,underground && m.kind==2?"분쇄!":"!"); // 적 공격 예고
            page.Show("strip"+i,!boss); // 일반 적 체력
            page.Fill("blood"+i,m.hp/(float)m.limit); // 남은 체력
            var art = page["mob"+i].image; // 저장된 그림 요소
            CreatureArt(art,m.kind); // 적 종류별 이미지
            art.rectTransform.sizeDelta = boss ? (underground?new Vector2(247,211):new Vector2(286,286)) : new Vector2(132,132); // 보스 크기 구분
            page.Shift("mob"+i,Round(m.flash*68),underground?(boss?-26:12):FootOffsets[m.kind]); // 잔디 위에 발 위치 정렬
            art.rectTransform.localScale=m.elite?new Vector3(1.14f,1.14f,1):Vector3.one; // 정예 확대
            art.color = m.flash>0 ? new Color(1,0.5f,0.5f) : m.stun>0 ? Color.cyan : m.elite?new Color(1,0.69f,0.33f):Color.white; // 피격 또는 빙결 표시
        }
        page.Show("bolt",target!=null && firedRange>=4); // 투사체 표시
        if (target!=null && firedRange>=4) // 원거리 공격 중
        {
            page.Shift("bolt",Lerp(0,target.X-409,1-windup/WindupTime)); // 투사체 이동
        }
        for (int i=0;i<18;i++) // 보관함과 착용칸
        {
            var it = At(i); // 현재 장비
            page.Show("pad"+i,it!=hand && it!=null && it.locked); // 잠그면 표시
            Icon("item"+i,it); // 장비 그림
            page["slot"+i].image.color = it==null ? new Color32(125,102,105,255) : Rim(it.tier); // 등급 테두리
            if (i>=12) // 착용 칸 여부
            {
                if (hand!=null && Fits(hand,i)) // 유효한 장착 칸 표시
                {
                    page["slot"+i].image.color=new Color32(80,255,172,255); // 민트색 테두리
                }
                page.Show("empty"+i,false); // 실루엣으로 대체
                page.Show("shade"+i,it==null || it==hand); // 위치 설명
            }
        }
        for (int i=0;i<3;i++) // 슬롯과 가공 시설 및 기술
        {
            var reel = reels[i]; // 뽑기 결과
            bool spin = reel!=null && clock-rolled<0.15f+i*0.1f; // 회전 중 확인
            int icon = spin ? ((int)(clock*30)+i)%27 : reel?.type ?? (i==0 ? 1 : i==1 ? 24 : 25); // 표시 장비
            page["reel"+i].image.texture = page.equipment[icon]; // 뽑기 그림
            page["rim"+i].image.color = reel==null ? new Color32(252,190,88,255) : Rim(reel.tier); // 뽑기 등급
            float age=clock-rolled-0.15f-i*0.1f; // 각 릴의 정지 이후
            float pulse=!spin && reel!=null && reel.tier>=2?Clamp01(1-age/0.52f):0; // 희귀 이상 빛
            page["reel"+i].rect.localScale=Vector3.one*(1-0.18f*pulse*Abs(Sin(age*14))); // 아이콘 반짝임
            page["rim"+i].image.color=Color.Lerp(page["rim"+i].image.color,Color.white,pulse*0.8f); // 등급 테두리
            var job = At(18+i); // 가공품 상태
            page["shop"+i].image.color = i==selected ? new Color32(255,204,95,255) : new Color32(136,95,73,255); // 시설 선택 표시
            int supply=i==0?iron:i==1?dust:stones; // 보유량
            int fee=i==0?8:i==1?12:15; // 시설 비용
            page.Label("price"+i,(gold<fee?"<color=#FF947A>":"<color=#FFDC89>")+fee+" G</color>   "+(i==0?"철":i==1?"가루":"강화석")+" 1"); // 필요량
            page.Label("owned"+i,"보유 "+supply); // 재고
            page["owned"+i].text.color=supply<1?new Color32(255,140,117,255):new Color32(136,230,214,255); // 부족 표시
            page.Label("job"+i,job==null ? "장비 넣기" : job.remaining>0 ? job.remaining.ToString("0.0")+"초" : "완료 · 끌어서 회수"); // 남은 시간
            Icon("product"+i,job!=null && job.remaining<=0 ? job : null); // 완료 장비
            page.Fill("recast"+i,1-cooldown[i]/Max(0.01f,recast[i])); // 시전 시점의 대기 시간
            page["skill"+i].image.uvRect=new Rect(portrait/6f,(2-i)/3f,1f/6,1f/3); // 분리된 테두리는 유지
            page["skill"+i].image.color = cooldown[i]>0 ? Color.gray : Color.white; // 그림만 어둡게 표시
            string label = "QWE"[i]+"  "+ArtName(i); // 스킬 구분
            page.Label("qwe"[i]+"Text",label); // 기술명 고정
            page.Label("wait"+i,cooldown[i]>0 ? cooldown[i].ToString("0.0")+"초" : "준비"); // 대기 시간 전용 줄
            page["wait"+i].text.color=cooldown[i]>0?new Color32(255,191,113,255):new Color32(123,218,186,255); // 상태 구분
        }
        ForgeEffects(); // 가공과 폐기 상태
        page.Show("cast",glow>0); // 기술 연출 표시
        page.Shift("cast",Clamp(center,475,859)-370,motion?glow*86:0); // 전투 영역 안에 표시
        if(glow>0) // 짧은 기술 표식
        {
            var sign=page["sigil"].image; // 별도 시전 아이콘
            sign.uvRect=page["skill"+lastSkill].image.uvRect; // 시전 기술에 대응
            sign.color=new Color(1,1,1,Clamp01(glow*12)); // 마지막 구간에서 사라짐
            page.Shift("sigil",0,motion?-8*Sin(glow*8):0); // 작은 상승
        } // 기술 대상 위치
        page.Label("effect",ArtName(lastSkill)+"!"); // 발동 기술
        page.Shift("treads",-Round(treadOffset)); // 왼쪽으로 흐르는 금속 상판
        var turn = Quaternion.Euler(0,0,rollerAngle); // 상판과 맞물리는 회전
        for (int i=0;i<11;i++) // 하단 롤러
        {
            page["roller"+i].rect.localRotation = turn; // 축 중심으로 회전
        }
        int j = 0; // 운송 중 장비 번호
        foreach (var it in items) // 보유 장비 순회
        {
            if (it.slot!=Belt) // 레일 밖 확인
            {
                continue; // 해당 장비 제외
            }
            page.Show("cargo"+j,it!=hand); // 드래그 중 원본 숨김
            page.Shift("cargo"+j,Round(it.pos*RailUnit)); // 레일 진행 거리
            page["cargo"+j].image.color = it.warned ? Color.red : Rim(it.tier); // 폐기 경고 색상
            Icon("load"+j,it); // 현재 화물
            j++; // 다음 화물
        }
        for (;j<10;j++) // 비어 있는 레일
        {
            page.Show("cargo"+j,false); // 빈 칸 숨김
        }
        var pair=hand==null?Partner(hovered):null; // 소모 예정 재료
        for(int i=0;i<12;i++) page.Show("pair"+i,pair!=null && pair.slot==i); // 표시 갱신
        var item = capture && example=="detail" ? At(0) : hand ?? hovered; // 설명 대상 선택
        page.Show("tip",item!=null && !overFurnace); // 도움말 표시
        if (item!=null) // 대상 확인
        {
            bool upgrade=hand!=null && Station(2).Contains(pointer); // 강화 투입 직전
            page.Label("description",recycling && item.locked?"잠금 해제 필요  ·  L":recycling?"분해 시 소모  ·  "+gear[item.type].name+"\n획득  "+YieldText(item)+"\n우클릭으로 취소":upgrade?PreviewUpgrade(item):(king==null?Description(item)+"\n":"")+CompareGear(item)); // 실제 장비 능력
            if(pair!=null && king==null) page.Label("description",Description(item)+"\n<color=#FFDA73>F  합성  ·  "+(pair.slot+1)+"번 칸 소모  →  "+Grades[item.tier+1]+"</color>\n"+CompareGear(item)); // 소모 전 안내
            int lines=page["description"].text.text.Split('\n').Length; // 옵션별 가변 높이
            float height=Clamp(30+lines*24,104,310); // 접힌 비교와 상세 구분
            page.Shift("tip",king!=null || hand!=null || capture ? 355 : Clamp(pointer.x+22,12,692),king!=null ? 148 : hand!=null ? 62 : capture ? 120 : Clamp(pointer.y-height-12,12,700-height)); // 화면 밖으로 벗어나지 않게 처리
            page["tip"].rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height); // 외곽
            page["description"].rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height-18); // 화면 범위 안에 배치
        }
        page.Show("hand",hand!=null); // 드래그 그림
        if (hand!=null) // 잡은 장비 유무
        {
            page["hand"].image.color = overFurnace ? Color.red : Rim(hand.tier); // 용광로 위에서만 빨간 테두리 표시
            page["handIcon"].image.texture = page.equipment[hand.type]; // 원본 장비 그림
            page["handIcon"].image.color = Color.white; // 그림의 본래 색과 밝기 유지
            page.Shift("hand",pointer.x-30,pointer.y-30); // 마우스 따라가기
        }
    }
}
