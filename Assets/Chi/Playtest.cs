using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    System.Collections.IEnumerator CheckDescent() // 숲 완료 화면에서 이어서 검증
    {
        int savedTokens=tokens; // 왕관 조각
        int originalTraits=traits; // 누적 특성
        var weaponRef=At(12); // 이전 장비
        Press("descend","play"); // 광산 입장
        yield return Shot("gifts"); // 승급 수치 공개
        Check(page["gift3Text"].text.text.Contains("공격") && page["gift3Text"].text.text.Contains("→"),"무기 승급 비교"); // 광산의 보상
        Check(page["giftPower2"].text.text.Contains("공격 "+Rating(new Item{type=MineGift(2),tier=2,bonus=GiftBonus(2)})) && page["giftPower0"].text.text.Contains("칸"),"광산 공격력과 사거리"); // 보상 표시 검사
        int countBefore=items.Count; // 추가 지급 방지
        Press("gift0","play"); EquipGift(1); // 중복 요청
        Check(!choosingWeapon && items.Count==countBefore+1,"광산 보상 한 번"); // 지급 확인
        yield return Shot("descent"); // 네 번째 특성
        Check(page.mine && choosing && pool.Contains(27) && pool.Contains(28) && At(12)==weaponRef && traits==originalTraits,"광산 입장 보존"); // 상태 확인
        bool bossSeen=false,fallSeen=false; // 장면 기록
        for(int i=0;i<60*480 && mode=="play";i++) // 실제 전투
        {
            if(choosing) NeutralPick(); // 특성 선택
            var hammer=items.Find(x=>x.type==27 && x.slot==Belt); // 입장 보상
            if(hammer!=null) Move(hammer,12); // 장착
            if(Nearest(3)!=null) // 자동 대응
            {
                if(cooldown[0]<=0) Cast(0); // 공격
                if(cooldown[1]<=0 && (king==null || roar<2.3f)) Cast(1); // 포효 대응
                if(cooldown[2]<=0 && (king==null || collapse<2 || slam<1.5f && phaseTwo)) Cast(2); // 방벽
            }
            Step(1f/60); // 전투 진행
            if(king!=null && !bossSeen && king.x<5) // 첫 조우
            {
                bossSeen=true; // 중복 방지
                yield return Shot("chieftain"); // 촬영
            }
            if(king!=null && !fallSeen && collapse<2.3f) // 낙석
            {
                fallSeen=true; // 중복 방지
                yield return Shot("collapse"); // 실제 낙석
                Check(page["hazard2"].rect.gameObject.activeInHierarchy && page["landing"].rect.gameObject.activeInHierarchy,"낙석 전조"); // 촬영
                bool oldPhase=phaseTwo; float oldSlam=slam,oldShield=shield,oldFall=collapse,oldSlow=king.slow; // 진행 중인 보스 상태 보존
                phaseTwo=true; slam=0.8f; collapse=1.6f; shield=1.1f; king.slow=0; // 첫 강타만 막히는 시간
                yield return Shot("double-warning"); // 두 예고 순서와 안전 범위
                Check(page["hazard1Text"].text.text.Contains("① 강타") && page["hazard1Text"].text.text.Contains("유지") && page["hazard2Text"].text.text.Contains("② 낙석") && page["hazard2Text"].text.text.Contains("만료") && page["landing"].image.color.r>0.8f,"첫 공격만 방어 시 위험"); // 마지막 공격 기준
                collapse=0.4f; Threats(); // 낙석이 먼저 도착하고 두 공격이 모두 막히는 조건
                Check(page["hazard2Text"].text.text.Contains("① 낙석") && page["hazard1Text"].text.text.Contains("② 강타") && page["landing"].image.color.r<0.3f,"예고 역순과 완전 방어"); // 시간 순서 재평가
                phaseTwo=oldPhase; slam=oldSlam; shield=oldShield; collapse=oldFall; king.slow=oldSlow; Threats(); // 자동 전투에서 원래 상태 유지
            }
        }
        Debug.Log($"CHI_MINE {mode} hp={hp} kills={kills} time={clock:F2}"); // 통합 기록
        Check(mode=="win" && bossSeen && fallSeen && tokens==savedTokens+1 && kills==EnemyGoal,"광산 완주"); // 승리 검증
        yield return Shot("mine-win"); // 결과
        Press("title","title"); // 저장 확인
        yield return Ready(); // 화면
        Check(ResumeLabel().Contains("광산"),"광산 이어하기 표시"); // 복원 지역 검사
        Press("resume","play"); // 광산 복원
        yield return Ready(); // 광산 화면 연결 후 위치 확인
        Check(page.Area("mint").xMax<=page.Area("gold").xMin+0.1f && page.Area("jewel").xMax<=page.Area("gems").xMin+0.1f,"재화 그림과 값 분리"); // 실제 UI 영역
        yield return Shot("mine-rest"); // 정비
        Check(page.mine && underground && cleared && weapon==27 && tokens==savedTokens+1,"광산 저장 복원"); // 지역과 보상
        tokens=savedTokens; // 시험 격리
        PlayerPrefs.DeleteKey(SaveKey); // 시험 저장 정리
        ResetRun(); // 숲 준비
    }
    void RoleSamples() // 같은 다섯 조건으로 한 차례씩
    {
        for(int j=0;j<roles.Length;j++) // 여섯 직업
        {
            int wins=0; // 승리 수
            for(int seed=291;seed<296;seed++) // 재현 가능한 다섯 번
            {
                Walkthrough(false,true,seed,true,false,j); // 실제 장비 수급
                Check(role==j && (mode=="dead" || mode=="win"),"직업별 종료"); // 정상 종료
                if(cleared) wins++; // 승수 합산
            }
            Debug.Log($"CHI_ROLE {roles[j]} wins={wins}/5"); // 시험 결과
        }
        Debug.Log("CHI_ROLES_OK"); // 전체 확인
    }
    void Walkthrough(bool equipped,bool useDrops=false,int seed=291,bool batch=false,bool unarmedBoss=false,int job=-1,int level=0,bool vary=false,bool reactive=false) // 숲 전투 자동 진행
    {
        Rng.InitState(seed); // 재현용 난수
        mode = "play"; // 진행 시작
        ResetRun(); // 초기화
        difficulty=level; // 새 게임 난이도 적용
        if(vary) // 고정 난수에 편향되지 않도록 독립 추첨
        {
            runeBag=new System.Random(seed*31+11); // 룬
            draft=new System.Random(seed*47+3); // 특성
        }
        if(job>=0) BeginRole(job); // 직업별 검증
        if (equipped) // 성장 후 생존 검사
        {
            At(12).level = 4; // 강화 철검
            Make(20,1,13); // 투구 착용
            Make(21,1,14); // 갑옷 착용
            Make(24,1,15); // 방패 착용
            Make(25,0,16); // 공격 장신구 착용
            Make(26,0,17); // 체력 장신구 착용
        }
        Offer(); // 첫 웨이브
        int observed = -1; // 직전 구간
        bool sawSecond = false; // 단계 전환 관측
        for (int i=0;i<60*620 && mode=="play";i++) // 최대 팔 분 검사
        {
            if(choosing) // 대조군의 자동 선택
            {
                NeutralPick(); // 전투력 유지
            }
            if(useDrops) // 공급된 장비 자동 분류
            {
                ManageSample(i); // 수급 대조군
            }
            if (wave!=observed && !batch) // 구간 변경 기록
            {
                observed = wave; // 현재 구간
                Debug.Log($"CHI_WAVE {wave} time={clock:F2} hp={hp} kills={kills}"); // 시점과 생존 체력
            }
            if(unarmedBoss && king!=null && At(12)!=null) Move(At(12),10); // 패배 화면은 보스 앞에서 맨손 전환
            if ((!unarmedBoss || king==null) && Nearest(2.5f)!=null) // 적의 근접 확인
            {
                if (cooldown[0]==0) // 광역 공격 준비
                {
                    Cast(0); // 회전 베기
                }
                if (cooldown[1]==0 && (!reactive || king==null || roar<=2.2f)) // 비교군은 포효 차단을 우선
                {
                    Cast(1); // 빙결 사슬
                }
                bool incoming=mobs.Exists(m=>m.x<=m.reach+0.1f && m.delay>0 && m.delay<=0.45f) || phaseTwo && slam<0.75f; // 피격 직전 방벽 사용 조건
                if (cooldown[2]==0 && (reactive?incoming:wave<3 || king!=null && king.delay<1)) // 방어 시점
                {
                    Cast(2); // 방벽 사용
                }
            }
            Step(1f/60); // 실제 전투 한 프레임
            sawSecond |= phaseTwo; // 두 번째 단계 검사
            Check(mobs.Count-(king!=null ? 1 : 0)<=6,"동시 출현 제한"); // 수량 확인
        }
        if(batch) // 반복군은 집계 로그만 기록
        {
            return; // 고정 샘플 전용 검사 제외
        }
        Debug.Log($"CHI_END mode={mode} hp={hp} time={clock:F2} kills={kills} phase={sawSecond}"); // 최종 결과
        if (equipped) // 강화 장비 시험 결과
        {
            Check(cleared && mode=="win" && sawSecond,"보스 처치"); // 전투 완료 검사
        }
        Check(mode=="dead" || cleared && kills==EnemyGoal && observed==3,"승리 조건 또는 실제 패배"); // 세 구간 완료 조건
    }
    bool capture; // 캡처용 진행 중단
    string example; // 예시 장면
    System.Collections.IEnumerator Ready() // 씬 전환 대기
    {
        yield return null; // 다음 프레임
        while (loading || page==null || mode!=page.screen) // 화면 준비 검사
        {
            yield return null; // 씬 로드 대기
        }
        yield return null; // 입력 준비 대기
    }
    void Press(string command,string next) // 씬 버튼 실제 연결 시험
    {
        var element = page[command]; // 저장된 버튼
        Check(element.button.interactable && element.button.onClick.GetPersistentEventCount()==1,command); // 입력 상태와 연결 수
        Canvas.ForceUpdateCanvases(); // 실제 화면 좌표 갱신
        var events = UnityEngine.EventSystems.EventSystem.current; // 현재 입력 처리기
        var hit = new UnityEngine.EventSystems.PointerEventData(events); // 시험용 클릭
        hit.position = RectTransformUtility.WorldToScreenPoint(null,element.rect.TransformPoint(element.rect.rect.center)); // 버튼 중심 좌표
        var targets = new List<UnityEngine.EventSystems.RaycastResult>(); // 클릭 후보
        events.RaycastAll(hit,targets); // 실제 입력 대상 검사
        Check(targets.Count>0 && targets[0].gameObject==element.button.gameObject,"클릭 위치 "+command+" / "+(targets.Count>0 ? targets[0].gameObject.name : "대상 없음")); // 다른 개체의 입력 방해 확인
        UnityEngine.EventSystems.ExecuteEvents.Execute(targets[0].gameObject,hit,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler); // 실제 클릭 전달
        Check(mode==next,command); // 목적지 확인
        if (mode=="collection" && page.screen==mode) // 도감 연속 조작
        {
            BookView(); // 다음 버튼 위치 갱신
        }
        Debug.Log("CHI_BUTTON "+command); // 성공 기록
    }
    System.Collections.IEnumerator Shot(string title) // 실제 화면 저장
    {
        example = title; // 장면 기록
        if (title!="warning" && title!="auto-salvage") // 폐기 경고 예외
        {
            notice = 0; // 기존 안내 정리
        }
        yield return null; // 화면 전환 대기
        while (loading || page==null || mode!=page.screen) // 새 씬 로드 확인
        {
            yield return null; // 연결 대기
        }
        yield return null; // 표시 갱신 대기
        yield return new WaitForEndOfFrame(); // 그리기 완료 대기
        foreach(var skin in page.surface.GetComponentsInChildren<ForgeButton>()) // 화면별 버튼 장식 연결
        {
            Check(skin.plate.sprite!=null && skin.disabled!=null && !skin.plate.raycastTarget,"버튼 입력과 그림 분리 "+skin.name); // 클릭 통과
            Check(skin.caption.transform.GetSiblingIndex()>skin.plate.transform.GetSiblingIndex(),"버튼 글자 가림 "+skin.name); // 하이라키 순서
        }
        Debug.Log("SCENE "+page.screen+" "+page.links.Length+" "+Screen.width+" "+Screen.height); // 실제 렌더링 확인
        yield return SaveScreen(page.GetComponentInParent<Canvas>(),title); // 현재 게임 화면 저장
    }
    System.Collections.IEnumerator ExitProbe() // 전투와 화면 촬영 없이 종료 경고 검사
    {
        yield return new WaitForSecondsRealtime(1f); // 메뉴 표시까지 대기
        Check(mode=="title" && page.screen=="title","메인 메뉴 도착"); // 첫 화면
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-chiStudy")>=0) Check(studyOpen && !measuring && page["studyShade"].rect.gameObject.activeInHierarchy,"동의 전 자동 실행 방지"); // 바로 가기
        Debug.Log("CHI_EXIT_OK pipeline="+(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name??"BuiltIn")); // 실제 렌더링 방식
        Application.Quit(0); // 정상 종료
    }
    internal static System.Collections.IEnumerator SaveScreen(Canvas canvas,string title) // 로고와 게임 공용 촬영
    {
        var captureFolder = System.IO.Path.Combine(Application.dataPath,"..","Screens"); // 빌드 전용 폴더
        System.IO.Directory.CreateDirectory(captureFolder); // 보관 위치 생성
        var lens = Camera.main; // 씬에 배치한 카메라
        var buffer = RenderTexture.GetTemporary(Width,Height,24,RenderTextureFormat.ARGB32); // 숨긴 창에서도 그릴 대상
        var previousBuffer = RenderTexture.active; // 기존 출력 보관
        var oldTarget=lens.targetTexture; var oldMode=canvas.renderMode; // 기존 출력과 렌더 방식
        var oldCamera=canvas.worldCamera; float oldDistance=canvas.planeDistance; // 카메라 설정
        Texture2D photo=null; // 생성된 경우만 반환
        try // 도중에 실패해도 임시 자원 반환
        {
            lens.targetTexture = buffer; // 카메라 출력 지정
            canvas.renderMode = RenderMode.ScreenSpaceCamera; // 캡처 중 카메라로 출력
            canvas.worldCamera = lens; // 현재 카메라 연결
            canvas.planeDistance = 10; // 카메라와 화면 거리
            yield return null; // 배치 준비
            Canvas.ForceUpdateCanvases(); // 글자와 위치 갱신
            lens.Render(); // 게임 카메라 촬영
            RenderTexture.active = buffer; // 읽기 대상 선택
            photo = new Texture2D(Width,Height,TextureFormat.RGB24,false); // 캡처용 임시 그림
            photo.ReadPixels(new Rect(0,0,Width,Height),0,0); // 실제 화면 읽기
            photo.Apply(); // 사진 반영
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(captureFolder,title+".png"),photo.EncodeToPNG()); // 촬영 완료
        }
        finally // 게임 카메라와 캔버스 원상 복구
        {
            if(lens!=null) lens.targetTexture=oldTarget; // 연결 복원
            if(canvas!=null) // 화면이 남아 있는 경우
            {
                canvas.worldCamera=oldCamera; canvas.planeDistance=oldDistance; // 원래 시점
                canvas.renderMode=oldMode; // 화면 모드
            }
            RenderTexture.active=previousBuffer; RenderTexture.ReleaseTemporary(buffer); // 출력 메모리 반환
            if(photo!=null) Destroy(photo); // 그림 해제
        }
        Debug.Log("SHOT "+title); // 완료 기록
    }
    System.Collections.IEnumerator CheckBook() // 도감 필터와 수치 검사
    {
        int originalCount = items.Count; // 보유 장비 수
        int originalSerial = serial; // 신규 발급 확인
        int originalGold = gold; // 골드 보관
        int originalGems = gems; // 보석 보관
        for (int i=0;i<gear.Length;i++) // 모든 장비 선택
        {
            Press("gear"+i,"collection"); // 실제 카드 클릭
            Check(bookItem==i && page["preview"].image.texture==page.equipment[i] && page["itemName"].text.text==gear[i].name,"장비 정보"); // 그림과 이름 연결
        }
        Press("tab1","collection"); // 무기 분류
        yield return Ready(); // 무기 카드 입력 준비
        Press("gear27","collection"); // 전용 무기
        yield return Shot("ore"); // 상세
        Check(page["quantity"].text.text.Contains("22종") && !page["gear20"].rect.gameObject.activeSelf,"무기 분류"); // 무기만 표시
        Press("gear1","collection"); // 철검 선택
        Press("combineUp","collection"); // 고급 등급
        Press("combineUp","collection"); // 희귀 등급
        for (int level=0;level<3;level++) // 세 단계 강화
        {
            Press("enhanceUp","collection"); // 예상 강화 증가
        }
        Check(page["numbers"].text.text.Contains("(+6)") && page["change"].text.text.Contains("강화 +4"),"철검 14에서 20"); // 실제 공식 대조
        yield return Shot("weapons"); // 무기 수치 비교
        Press("combineDown","collection"); // 합성 단계 감소
        Press("enhanceDown","collection"); // 강화 단계 감소
        Check(bookTier==1 && bookLevel==2,"미리보기 감소"); // 단계 확인
        Press("gear7","collection"); // 잠긴 무기 선택
        Check(tokens==0 && !Unlocked(7) && !page["unlock"].button.interactable,"조각 부족"); // 임의 해금 차단
        yield return Shot("locked"); // 잠금 안내
        Press("tab2","collection"); // 장비 분류
        yield return Ready(); // 켜진 장비 카드의 화면 배치 대기
        Press("gear24","collection"); // 나무 방패
        for (int step=0;step<4;step++) // 등급 끝까지 이동
        {
            Press("combineUp","collection"); // 한 등급 상승
        }
        Check(page["quantity"].text.text.Contains("5종") && !page["combineUp"].button.interactable && !page["enhanceUp"].button.interactable && page["numbers"].text.text.Contains("(+4)"),"장비 합성"); // 방패 수치 검사
        yield return Shot("armor"); // 방어구 미리보기
        Press("tab3","collection"); // 장신구 분류
        yield return Ready(); // 장신구 카드 입력 준비
        Press("gear26","collection"); // 목걸이 선택
        Press("combineUp","collection"); // 등급 변경
        Check(page["quantity"].text.text.Contains("2종") && page["numbers"].text.text.Contains("+10") && !page["enhanceUp"].button.interactable,"장신구 고정 효과"); // 장신구 비교
        yield return Shot("jewelry"); // 장신구 정보
        Press("tab0","collection"); // 전체 목록 복구
        yield return Ready(); // 전체 카드 입력 준비
        Press("gear1","collection"); // 기본 철검 선택
        Check(items.Count==originalCount && serial==originalSerial && gold==originalGold && gems==originalGems && At(12).level==0 && At(12).tier==0,"도감 자원 보존"); // 실제 상태 확인
        Debug.Log("CHI_BOOK_OK"); // 결과 기록
    }
    void PressAutoRoll(bool box) // 체크박스와 이름의 클릭 범위 검사
    {
        var toggle = page.autoRoll; // 씬의 자동 뽑기 요소
        var boxRect = (RectTransform)toggle.targetGraphic.transform; // 정사각형 테두리
        Check(Mathf.Approximately(boxRect.rect.width,boxRect.rect.height) && boxRect.rect.width>0,"자동 체크박스 크기"); // 정사각형 확인
        var targetRect = box ? boxRect : toggle.GetComponentInChildren<UnityEngine.UI.Text>().rectTransform; // 누를 위치
        Canvas.ForceUpdateCanvases(); // 화면 위치 갱신
        var events = UnityEngine.EventSystems.EventSystem.current; // 실제 입력 처리기
        var hit = new UnityEngine.EventSystems.PointerEventData(events); // 왼쪽 클릭
        hit.position = RectTransformUtility.WorldToScreenPoint(null,targetRect.TransformPoint(targetRect.rect.center)); // 화면 좌표
        var targets = new List<UnityEngine.EventSystems.RaycastResult>(); // 클릭 대상 목록
        events.RaycastAll(hit,targets); // 가려진 요소 확인
        Check(targets.Count>0 && targets[0].gameObject==toggle.gameObject,"자동 뽑기 클릭 범위"); // 수동 버튼과 분리
        UnityEngine.EventSystems.ExecuteEvents.Execute(toggle.gameObject,hit,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler); // 연결된 체크박스 누르기
    }

    System.Collections.IEnumerator CheckAutoToggle() // 전투 씬의 자동 뽑기 검사
    {
        var random = Rng.state; // 다음 촬영의 난수 보존
        int start = gems; // 시작 보석
        Check(!page.autoRoll.isOn && !autoRoll,"자동 뽑기 시작 상태"); // 체크 해제 확인
        PressAutoRoll(true); // 사각형 누르기
        yield return Ready(); // 실제 자동 뽑기 대기
        Check(autoRoll && page.autoRoll.isOn && gems==start-1 && CountSlot(Queue)==3,"자동 뽑기 첫 묶음"); // 첫 비용 확인
        Transport(3*Pitch/rules.railSpeed+0.001f); // 세 장비 투입 완료
        yield return Ready(); // 다음 자동 결제
        Check(gems==start-2 && CountSlot(Belt)==3 && CountSlot(Queue)==3,"자동 뽑기 반복"); // 두 번째 비용 확인
        Transport(1.4f); // 두 번째 묶음 표시
        clock = travel = 3.2f; // 룰렛 결과가 보이는 시각
        Spawn(0,4.8f); // 이동 중인 슬라임
        Spawn(3,7.2f); // 뒤따르는 박쥐
        yield return Shot("auto-roll"); // 자동 뽑기 화면
        Press("pause","pause"); // 전투 정지
        yield return Ready(); // 정지 화면 대기
        Press("play","play"); // 전투 화면 복귀
        yield return Ready(); // 체크 상태 복원 대기
        Check(page.autoRoll.isOn && autoRoll && gems==start-2,"자동 뽑기 상태 복원"); // 재진입 중 보석 보존
        Check(page.autoRoll.targetGraphic.color.g>0.7f && page.autoRoll.graphic.canvasRenderer.GetAlpha()>0.9f,"금색 체크 표시"); // 메뉴에서 복귀한 모양 확인
        PressAutoRoll(false); // 자동 글자로 해제
        Transport(2); // 다음 뽑기 시각 경과
        yield return Ready(); // 해제 반영 확인
        Check(!autoRoll && !page.autoRoll.isOn && gems==start-2 && At(Queue)==null,"자동 뽑기 중지"); // 추가 소모 방지
        ResetRun(); // 수동 뽑기 검사 준비
        Rng.state = random; // 기존 촬영 순서 복원
        Debug.Log("CHI_AUTO_UI_OK"); // 체크박스 검사 성공
    }

    System.Collections.IEnumerator Capture() // 화면 문서화
    {
        capture = true; // 자동 진행 정지
        Application.runInBackground = true; // 비활성 창 촬영
        PlayerPrefs.DeleteKey(SaveKey); // 캡처용 저장 초기화
        Rng.InitState(714); // 재현 가능한 임시 장비
        tokens = 0; // 예시 시작 재료
        unlocks = 0; // 초기 목록
        yield return new WaitForSecondsRealtime(1f); // 글꼴 준비
        var originalCastle = page["castle0"].origin; // 움직이기 전 배경 위치
        page.Shift("castle0",-32); // 재연결 직전 배경 이동
        page.Bind(); // 같은 씬의 요소 다시 연결
        Check(page["castle0"].origin==originalCastle,"배경 기준 위치 보존"); // 이동 거리 누적 검사
        Refresh(); // 현재 시간에 맞게 배경 복원
        yield return Shot("title"); // 기본 버튼과 비활성
        var skin=page["start"].button.GetComponent<ForgeButton>(); // 하이라키 재질
        var off=page["resume"].button.GetComponent<ForgeButton>(); // 저장 없는 상태
        Check(skin.plate.sprite==skin.face && skin.face.border.x==16 && off.plate.sprite==off.disabled,"버튼 재질과 모서리"); // 스프라이트
        var buttonInput=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current); // 마우스
        skin.OnPointerEnter(buttonInput); skin.OnPointerDown(buttonInput); yield return Ready(); // 누름
        Check(skin.plate.rectTransform.anchoredPosition.y==-2,"눌림 표시"); // 좌표
        yield return Shot("pressed"); // 누름 상태
        skin.OnPointerUp(buttonInput); skin.OnPointerExit(buttonInput); yield return Ready(); // 놓기
        Check(skin.plate.rectTransform.anchoredPosition==Vector2.zero,"버튼 복원"); // 복구 // 최초 메뉴
        Press("tierMenu","title"); yield return Shot("difficulty"); // 세 단계
        Press("levelPick2","title"); yield return Ready(); // 시련
        Check(nextDifficulty==2 && difficulty==0,"메뉴 선택과 현재 도전 분리"); // 적용 범위
        Press("tierMenu","title"); yield return Ready(); Press("levelPick0","title"); yield return Ready(); // 시작 화면
        Check(page.surface.Find("개발사")==null,"이전 하단 문구 삭제"); // 시작 화면 서명 확인
        Check(page["start"].rect.parent.GetComponent<UnityEngine.UI.RawImage>()==null,"메뉴 바탕 삭제"); // 큰 패널 제거 검사
        foreach (string key in "collection help credits".Split(' ')) // 상단 바로가기
        {
            var icon = page[key].rect; // 버튼 위치
            var region = page.Area(key); // 기준 해상도 영역
            Check(region.x>Width*0.7f && region.y<60 && Mathf.Approximately(region.width,region.height),key); // 우측 상단 정사각형 검사
            var tip = page[key+"Text"].text; // 이름 표시
            var pointerEvent = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current); // 마우스 이벤트
            UnityEngine.EventSystems.ExecuteEvents.Execute(icon.gameObject,pointerEvent,UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler); // 커서 진입
            Check(tip.gameObject.activeInHierarchy,"이름 표시 "+key); // 안내창 확인
            if (key=="help") // 도움말 예시 선택
            {
                yield return Shot("shortcut"); // 아이콘 안내 촬영
            }
            UnityEngine.EventSystems.ExecuteEvents.Execute(icon.gameObject,pointerEvent,UnityEngine.EventSystems.ExecuteEvents.pointerExitHandler); // 커서 이탈
            Check(!tip.gameObject.activeInHierarchy,"이름 닫기 "+key); // 안내 종료 확인
        }
        Debug.Log("CHI_MENU_OK"); // 메뉴 동작 확인
        foreach (string destination in "options help credits collection".Split(' ')) // 메뉴별 촬영
        {
            Press(destination,destination); // 메뉴 버튼 누르기
            yield return Shot(destination); // 메뉴 저장
            if(destination=="help") // 안내 화면 검수
            {
                Check(page.Area("back").yMax<page.Area("manual").yMax,"안내 버튼 범위"); // 배치
                foreach(RectTransform child in page["back"].rect) if(child.gameObject.activeSelf) Check(child.anchoredPosition.y-child.rect.height>=-59,"되돌아가기 장식 범위"); // 돌출 방지
            }
            if(destination=="options") // 두 조절막대 연결
            {
                var prior=volume; float oldMusic=musicVolume; // 이전 값
                page.songLevel.value=0.33f; // 독립 변경
                Check(Approximately(volume,prior) && Approximately(musicVolume,0.33f),"음악만 조절"); // 효과음 유지
                page.volume.value=0.81f; // 다른 방향 확인
                Check(Approximately(volume,0.81f) && Approximately(musicVolume,0.33f),"효과음만 조절"); // 음악 유지
                Press("shakeMode","options"); Check(!vibration,"화면 흔들림 해제"); // 진동만 변경
                yield return Shot("mixer"); // 분리한 설정
                Press("shakeMode","options"); page.songLevel.value=oldMusic; page.volume.value=prior; // 시험 설정 복귀
            }
            if (destination=="collection") // 도감 진입
            {
                yield return CheckBook(); // 모든 카드와 탭 확인
            }
            Press("back","title"); // 뒤로 가기
            yield return Ready(); // 씬 전환 확인
        }
        Press("town","town"); // 마을
        yield return Shot("town"); // 거점
        Press("tour","play"); // 미리보기
        Travel(1.2f); // 이동
        yield return Shot("mine"); // 지형
        At(12).type=27; // 전용 망치
        Make(28,2,0); // 전용 창
        for(int i=0;i<5;i++) Spawn(i,1.7f+i*2.05f); // 광산 종
        yield return Shot("deep-foes"); // 화면
        Check(Compatible(At(0),12) && page["mob0"].image.texture==page.mineEnemies && Stance(27)==2 && Stance(28)==3,"광산 무기와 적"); // 확인
        mobs.Clear(); // 정리
        float walked=travel; // 이동 시점
        Spawn(0,1); // 교전
        Travel(1); // 정지 확인
        Check(page.mine && walked>0 && travel==walked && page["ground0"].image.texture.name=="MineTrack","광산 궤도와 교전"); // 그림 검사
        Press("tourExit","town"); // 귀환
        yield return Ready(); // 전체 건물
        tokens=1; // 실습 재화
        Press("house0","town"); // 영구 성장
        yield return Ready(); // 창 표시
        Press("entry0","town"); // 강화
        yield return Shot("growth"); // 결과
        growth[0]=0; // 메모리 초기화
        LoadGrowth(); // 복원
        ResetRun(); // 새 도전 반영
        Check(tokens==0 && gold==115 && growth[0]==1,"마을 성장 저장"); // 수치 확인
        PlayerPrefs.DeleteKey(Key("chi.rank0")); // 시험값 제거
        growth[0]=0; // 복원
        Press("leaveRoom","town"); // 나가기
        yield return Ready(); // 화면 전환
        Press("house1","town"); // 직업 선택
        yield return Ready(); // 명단
        for(int k=5;k>=0;k--) // 기본 직업으로 복귀
        {
            Press("entry"+k,"town"); // 직업 설정
            ResetRun(); // 신규 세션
            BeginRole(nextRole); // 적용
            Check(role==k && weapon==starters[k],"직업별 무기"); // 검증
        }
        yield return Shot("roles"); // 명단
        BeginRole(2); // 현재 사냥꾼
        SaveRun(); // 도전 저장
        PickRole(1); // 다음 광전사
        ResumeRun(); // 도전 복구
        Check(role==2 && nextRole==1,"직업 저장 분리"); // 현재 유지
        mode="town"; // 테스트 화면 복원
        PlayerPrefs.DeleteKey(SaveKey); // 테스트 키 정리
        PickRole(0); // 기본 기사
        ResetRun(); // 직업 안내
        Press("leaveRoom","town"); // 복귀
        yield return Ready(); // 거점
        BeginRole(0); // 도전 조건
        Make(1,4,2); // 전설 획득
        BeginJob(At(12),2); // 강화 접수
        RecordGoals(); // 업적 평가
        Press("house3","town"); // 업적
        yield return Shot("honors"); // 조건 목록
        Press("entry4","town"); // 수령
        Claim(4); // 중복 요청
        Check(tokens==1 && PlayerPrefs.GetInt(Key("chi.paid"))==16,"업적 단일 수령"); // 저장 검사
        Press("leaveRoom","town"); // 닫기
        yield return Ready(); // 대기
        Press("house4","town"); // 의뢰
        yield return Shot("quests"); // 의뢰 안내
        Press("leaveRoom","town"); // 닫기
        tokens=achieved=claimed=0; // 시험값 초기화
        SaveMeta(); // 격리된 기록
        ResetRun(); // 전투 복원
        yield return Ready(); // 마을
        Press("house2","town"); // 서고 입장
        yield return Shot("creatures"); // 첫 쪽
        Press("turn","town"); // 마지막 쪽
        yield return Ready(); // 정보 갱신
        Check(page["entry1Text"].text.text.Contains("고블린 왕"),"보스 정보"); // 원본 확인
        Press("oreBook","town"); // 광산 도감
        yield return Shot("ore-book"); // 여섯 종
        Check(page["entry5Text"].text.text.Contains("오크 족장"),"광산 도감"); // 보스
        Press("perk","town"); // 특성
        yield return Shot("perks"); // 목록
        Press("turn","town"); // 특성 두 번째 쪽
        yield return Shot("perks-more"); // 신규 특성과 짝
        Check(page["entry5Text"].text.text.Contains(names[11]),"신규 특성 서고"); // 마지막 항목 표시
        Press("family","town"); // 세트
        yield return Shot("families"); // 목록
        Press("armory","collection"); // 장비
        yield return Ready(); // 도감 로드
        Press("back","town"); // 원래 거점
        yield return Ready(); // 화면 대기
        Press("townExit","title"); // 복귀
        yield return Ready(); // 메뉴
        var oldRandom=Rng.state; // 기존 조건 보존
        Check(page["emblem"].image.texture.name=="SmithLogo","게임 로고"); // 메인 화면 그림
        PlayerPrefs.DeleteKey(StudyKey); // 실습 검사 환경 초기화
        Press("study","title"); yield return Shot("study"); // 동의 화면
        Press("studyGo","play"); // 실습 진입
        yield return Ready(); // 전투 로드
        Press("roll","play"); // 뽑기
        PracticeTick(1); // 이동
        hand=practice; CancelPlacement(); // 명시적 취소
        hand=practice; OnApplicationFocus(false); // 창 전환
        hand=practice; EndDrag(Slot(1).center); // 잘못 놓기
        Check(misses==1 && attempts==1 && cancels==1 && practice.slot==Belt,"목표 밖과 포커스 복귀 구별"); // 실제 대상
        Release(reels[1],Slot(0).center); // 출발 장비가 다른 경우
        Check(wrongPick==1 && misses==2 && At(0)==null,"출발과 도착 오류 분리"); // 잘못된 장비를 옮기지 않음
        yield return Shot("practice"); // 보관 안내
        Release(practice,Slot(0).center); // 보관
        PracticeTick(0); // 잠금
        ToggleLock(practice); // 잠그기
        PracticeTick(0); // 해제 단계
        ToggleLock(practice); // 잠금 해제
        PracticeTick(0); // 대장간
        Release(practice,Station(0).center); // 가공
        PracticeTick(4); // 완료
        Release(practice,Slot(0).center); // 회수
        PracticeTick(0); // 착용 단계
        Release(practice,Slot(12).center); // 장착
        PracticeTick(0); // 전투
        yield return Shot("lesson"); // 기술 실습
        foreach(char key in "qwe") // 실제 버튼
        {
            Press(key.ToString(),"play"); // 시전
            PracticeTick(0); // 검사
        }
        Check(lesson==0 && mode=="title" && gems==5,"실습 수료"); // 완료
        yield return Ready(); // 메뉴 복귀
        Check(attempts==6 && misses==2 && cancels==1 && pendingStudy.Contains("위치 오류 1회") && Approximately(waited,2.5f),"실습 네 번과 두 오류 및 대기 시간 분리"); // 분모 확인
        Check(studyOpen && !PlayerPrefs.HasKey(StudyKey),"동의 전 기록 없음"); // 자동 저장 방지
        yield return Shot("study-result"); // 저장 안내
        Press("studyGo","title"); yield return Ready(); // 명시적 저장
        Check(PlayerPrefs.GetString(StudyKey).Contains("10단계"),"실습 최근 기록"); // 실습 확인
        yield return Shot("study-saved"); // 기록 관리
        Press("studyDelete","title"); yield return Ready(); // 삭제
        Check(!PlayerPrefs.HasKey(StudyKey),"실습 삭제"); // 삭제 확인
        Press("studyGo","play"); yield return Ready(); Press("skip","title"); yield return Ready(); // 중단
        Check(!measuring && !studyOpen && !PlayerPrefs.HasKey(StudyKey),"실습 중단"); // 임시 기록 없음
        Press("options","options"); // 재진입
        yield return Ready(); // 설정
        Press("practice","play"); // 반복
        yield return Ready(); // 안내
        Check(!measuring && !page["trialCounter"].rect.gameObject.activeInHierarchy,"기본 실습 측정 끔"); // 실습 종류
        yield return Shot("practice-basic"); // 일반 실습
        Press("skip","title"); // 건너뛰기
        Check(lesson==0 && !PlayerPrefs.HasKey(SaveKey),"실습 종료와 본편 분리"); // 일반 도전과 분리
        yield return Ready(); // 복귀
        Rng.state=oldRandom; // 난수 복원
        Press("start","play"); // 실제 새 게임 버튼
        yield return Ready(); // 전투 준비
        Check(choosing && offers[0]!=offers[1] && offers[1]!=offers[2] && offers[0]!=offers[2],"첫 선택과 중복 방지"); // 후보
        yield return Shot("traits"); // 선택 화면
        autoRoll=true; // 결제 차단 확인
        Step(1); // 정지
        TryAutoRoll(); // 결제 요청
        Check(clock==0 && gems==5 && feed==0,"선택 중 정지"); // 자원과 시간
        autoRoll=false; // 자동 해제
        Press("pick0","play"); // 실제 클릭
        Check(Has(offers[0]) && !choosing,"특성 획득"); // 반영
        traits=1; wave=1; Offer(); // 첫 카드가 숙련된 대장장이인 두 번째 선택
        offers[0]=8; offers[1]=9; offers[2]=11; // 신규 보상 비교
        yield return Shot("trait-combo"); // 획득 가능한 조합 표시
        Check(!page["sets"].rect.gameObject.activeInHierarchy && page["traitInfo0"].text.text.Contains("조합 완성"),"특성 조합 미리보기"); // 추가 철 획득 표시
        ResetRun(); // 다른 검사 격리
        yield return Ready(); // 화면 갱신
        yield return CheckAutoToggle(); // 자동 조건 확인
        var scrap=hand=Make(3,4,0); // 전설 재료
        pointer=page.Area("salvage").center; // 수동 분해
        yield return Shot("salvage"); // 분해 전 보상
        EndDrag(pointer); // 실제 드롭
        Salvage(scrap); // 중복 방지
        for(int grade=0;grade<4;grade++) Salvage(Make(2,grade,0)); // 나머지 보상
        Check(iron==6 && dust==3 && stones==4 && report.stardust==1 && report.salvaged==5 && lost==0,"등급별 분해와 중복 방지"); // 재료 검사
        ResetRun(); // 자동 뽑기
        Press("rule","play"); // 조건 펼치기
        yield return Ready(); // 레이아웃 반영
        Press("reserve","play"); // 1개 보유
        Press("rare","play"); // 희귀 이상 중지
        Press("full","play"); // 보관함 정지
        yield return Shot("conditions"); // 조건 화면
        Check(reserve==1 && stopRare && stopFull,"자동 조건 버튼"); // 연결 확인
        gems=1; // 보유선
        autoRoll=true; // 자동 재개 대기
        TryAutoRoll(); // 보유선 검사
        Check(gems==1 && CountSlot(Queue)==0,"예약 보석 보존"); // 결제 방지
        gems=5; // 재화 복구
        var rngBefore=Rng.state; // 화면 검사 난수 분리
        rules.tiers[0]=rules.tiers[1]=0; // 희귀 이상 확정 조건
        TryAutoRoll(); // 1회 결제
        Check(!autoRoll && gems==4 && CountSlot(Queue)==3,"희귀 정지"); // 다음 결제 차단
        Transport(2); // 남은 장비 투입
        Check(CountSlot(Belt)==3,"기결제 장비 투입"); // 투입 보존
        for(int i=0;i<12;i++) // 보관함 채우기
        {
            Make(1,0,i); // 검사 장비
        }
        autoRoll=true; // 다시 요청
        TryAutoRoll(); // 만칸 확인
        Check(!autoRoll && gems==4,"보관함 정지"); // 차감 없음
        Rng.state=rngBefore; // 이전 난수 복원
        ResetRun(); // 규칙과 자원 복원
        var baseItem=hovered=Make(1,2,0); // 남길 장비
        baseItem.level=2; // 유지할 강화 단계
        var other=Make(1,2,1); // 소모품
        other.locked=true; // 잠금
        Check(Partner(baseItem)==null,"잠금 재료 제외"); // 보호
        other.mods=1|4; // 재료의 공격 및 체력 옵션
        other.locked=false; // 해제
        pointer=Slot(0).center; // 칸 선택
        yield return Shot("fusion"); // 안내 기록
        Check(page["description"].text.text.Contains("사라질 옵션") && page["description"].text.text.Contains("체력 +6"),"합성 재료 옵션 노출"); // 합성 전 안내 확인
        Fuse(baseItem); // 실제 합성
        Check(baseItem.tier==3 && baseItem.level==2 && At(1)==null && report.fusions==1,"합성과 가공 보존"); // 결과
        hovered=null; // 선택 해제
        ResetRun(); // 상태 정리
        At(12).type=11; // 망치
        Spawn(2,2.1f); // 방패병
        yield return Shot("weakness"); // 일반 개체
        Check(EffectiveHit(10,11,2)==12 && EffectiveHit(10,11,1)==10 && page["matchText"].text.text.Contains("+20%"),"약점 보정"); // 비교
        ResetRun(); At(12).type=3; Spawn(1,2); Promote(mobs[0]); // 철갑 고블린과 창
        yield return Shot("elite"); // 첫 정예의 방어 보정
        Check(page["matchText"].text.text.Contains("방어 +2"),"철갑 상태"); // 방어 표시
        ResetRun(); wave=1; Spawn(4,4); Promote(mobs[0]); // 두 번째 웨이브 늑대
        yield return Shot("elite-rush"); // 돌진 구간
        Check(page["matchText"].text.text.Contains("돌진 중"),"돌진 상태"); // 현재 거리 반영
        ResetRun(); wave=2; Spawn(4,1); Promote(mobs[0]); mobs[0].delay=1.3f; // 첫 공격 준비
        yield return Shot("elite-hit"); // 세 번째 웨이브 늑대
        Check(page["matchText"].text.text.Contains("첫 강타"),"강타 상태"); // 공격 예고
        ResetRun(); // 복구
        Debug.Log("CHI_OPTIONS_OK"); // 기존 조건
        Press("rule","play"); // 조건 열기
        yield return Ready(); // 표시 대기
        Press("scrapRule","play"); // 일반
        Press("scrapRule","play"); // 고급 포함
        var keep=Make(1,1,Belt); // 잠금 후보
        ToggleLock(keep); // 보관 이동
        Release(keep,Bin.center); // 폐기 방지
        Release(keep,page.Area("salvage").center); // 분해 방지
        BeginJob(keep,2); // 파손 방지
        var recycle=Make(4,1,Belt); recycle.pos=1.85f; // 분해 경계
        Transport(0.1f); // 2초 전 경고
        Check(note.Contains("자동 분해 예정") && note.Contains("철 2"),"자동 회수량 안내"); // 표기 검사
        NextScrapRule(); Check(note.Contains("폐기"),"분해 해제 즉시 경고 갱신"); // 설정 변경
        NextScrapRule(); NextScrapRule(); // 고급 포함으로 복원
        yield return Shot("auto-salvage"); // 청록 표시
        Check(page["alert"].rect.gameObject.activeInHierarchy && page["note"].text.text.Contains("철 2"),"분해 예고 화면 반영"); // 화면 표시 확인
        recycle.pos=0.01f; // 자동 분해 대상
        hand=Make(1,0,Belt); // 집은 장비 보호
        Transport(0.1f); // 회수 진행
        Check(At(0)==keep && report.salvaged==1 && iron==5 && items.Contains(hand),"잠금과 선택 보호"); // 검증
        EndDrag(); // 취소
        yield return Shot("protection"); // 조건과 잠금
        ToggleLock(keep); // 잠금 해제
        Check(!keep.locked,"해제 확인"); // 상태 확인
        ResetRun(); // 자동 조건 확인
        Make(20,0,13); // 투구
        Make(24,0,14); // 방패
        yield return Ready(); // 버튼 표시
        Press("sets","play"); // 현황 열기
        yield return Shot("sets"); // 기사단 효과
        Check(page["benefit0"].text.text.Contains("적용 중") && setsOpen,"세트 현황"); // 표시 확인
        Press("closeSets","play"); // 복귀
        var swapAxe=hand=Make(2,1,0); pointer=Slot(12).center; // 세트 일부를 교체할 때 미리보기
        yield return Shot("set-loss"); // 기사단 방어력 손실 안내
        Check(page["description"].text.text.Contains("해제   기사단") && SetActive(0),"교체 전 효과 손실 표시"); // 비교 중 장비 유지
        EndDrag(); items.Remove(swapAxe); // 임시 도끼 회수
        At(12).magic=37; report.stardust=1; // 두 저주와 화염
        yield return Ready(); // 이전 세트 패널 닫기
        Press("merchant","play"); // 상점 열기
        float frozen=clock; int paid=gold,ore=stones; Step(1); // 거래 중 시간 정지
        yield return Shot("purify"); // 정화 이전
        Press("cleanse","play"); Press("refine","play"); // 교환 수행
        StoreAction("cleanse"); StoreAction("refine"); // 연속 입력
        Check(clock==frozen && At(12).magic==1 && gold==paid-20 && stones==ore+2 && report.stardust==0,"정화 및 중복 차감"); // 효과 확인
        hp=MaxHp-1; // 체력이 거의 가득 찬 상태
        yield return Shot("small-heal"); // 실제 회복량 촬영
        Check(page["buy0Text"].text.text.Contains("체력 +1  ·  1회") && HealGain==1,"초과 회복 사전 안내"); // 결제 전 확인
        hp=MaxHp-33; int had=iron; // 물약 여유
        yield return Shot("merchant"); // 물품 정보
        Press("buy0","play"); Press("buy1","play"); StoreAction("buy0"); // 같은 구간 추가 구매 시도
        Check(hp==MaxHp-8 && iron==had+3 && gold==paid-67,"상인 회복 한도와 재료 구매"); // 결제 검사
        TraderView(); // 구매 반영
        Check(page["buy0Text"].text.text.Contains("0회") && !page["buy0"].button.interactable,"구간당 한 번만 회복"); // 수량 확인
        Press("closeTrade","play"); // 닫기
        ResetRun(); // 원래 장비
        yield return Ready(); // 갱신 // 화면 검사
        var sword=At(12); // 철검
        int cash=gold,rock=stones; // 소모 전 수치
        Check(PreviewUpgrade(sword).Contains("유지 10%"),"첫 강화 유지"); // 최저 단계
        sword.level=4; // 위험 단계
        hand=sword; // 선택
        pointer=Station(2).center; // 강화 장치
        yield return Shot("upgrade"); // 위험 표시
        var upgradeTip=page["description"].text.text; // 표시 확인
        Check(upgradeTip.Contains("하락 30%") && upgradeTip.Contains("파손 30%") && upgradeTip.Contains("19 → 21"),"강화 기대치"); // 성공과 위험
        EndDrag(); // 취소
        Check(At(12)==sword && gold==cash && stones==rock,"강화 예측 보존"); // 자원 유지
        sword.level=5; // 최고 단계
        Check(PreviewUpgrade(sword).Contains("최대") && PreviewUpgrade(new Item{type=25}).Contains("무기만"),"강화 제외"); // 상한과 종류
        sword.level=0; // 기본 복원
        Debug.Log("CHI_UPGRADE_OK"); // 검사 완료 // 자동 뽑기와 해제 확인
        Press("roll","play"); // 실제 뽑기 버튼
        Check(gems==4,"뽑기 버튼"); // 비용 확인
        Roll(); // 두 번째 뽑기
        Roll(); // 세 번째 뽑기
        for (int i=0;i<9;i++) // 모두 레일 투입
        {
            Transport(0.6f); // 시간 경과
        }
        clock = travel = 6.25f; // 동작과 배경 시각
        Spawn(1,4.1f); // 칼잡이 적
        Spawn(0,6.6f); // 슬라임 적
        Spawn(3,8.8f); // 박쥐 적
        yield return Shot("battle"); // 가공 재료 검사
        Check(page["price0"].text.text.Contains("철 1") && page["owned0"].text.text.Contains(iron.ToString()),"필요량과 보유량 구분"); // 전투
        Check(page.music.clip==woods && page.music.volume<=0.46f && page.music.isPlaying,"숲 음악"); // 숲 음악 연결 // 전투 장면
        Press("w","play"); // 제어 기술 시연
        Check(cooldown[1]>0,"W 버튼"); // 재사용 대기 확인
        yield return Shot("skill"); // 대기 정보 확인
        Check(page["wText"].text.text.Length>3 && page["wait1"].text.text.Contains("초"),"기술명과 대기 시간 분리"); // 스킬 촬영
        Check(page["recast1"].rect.rect.width<1 && page["inlay0"].image.texture!=null && page["shade13"].rect.gameObject.activeSelf,"스킬과 장비 그림"); // 발동과 재사용 대기
        glow = 0; // 시연 종료
        hand = At(Belt); // 레일 장비 선택
        var picked = hand; // 처음 집은 장비
        float origin = picked.pos; // 선택 직전 위치
        pointer = new Vector2(384,458); // 가공 시설 근처 이동
        yield return Shot("drag"); // 드래그 상태
        Check(page["hand"].image.color.a==1 && page["handIcon"].image.color.a==1 && !page["cargo0"].rect.gameObject.activeSelf,"선택 장비 불투명 표시"); // 드래그 표시 확인
        EndDrag(new Vector2(3,70)); // 왼쪽 위의 빈 공간에 놓기
        Check(hand==null && picked.slot==Belt && picked.pos==origin && lost==0,"빈 영역에서 원위치"); // 가로 좌표에 따른 폐기 방지
        hand = picked; // 같은 장비 재선택
        EndDrag(Slot(picked.type<20 ? 13 : 12).center); // 종류가 다른 장착 칸
        Check(picked.slot==Belt && picked.pos==origin && lost==0,"장착 실패 후 복귀"); // 실패한 장비 이동 확인
        hand = picked; // 다시 선택
        EndDrag(Slot(0).center); // 실제 보관칸에 놓기
        Check(At(0)!=null,"보관 위치"); // 보관 결과 확인
        Release(At(Belt),Slot(1).center); // 두 번째 장비 보관
        Release(Make(2,1,2),Station(0).center); // 실제 대장간 위치에 도끼 투입
        Check(At(18)!=null,"대장간 위치"); // 좌표 연동 확인
        var blocked = At(Belt); // 세 번째 장비 선택
        float oldPosition = blocked.pos; // 이동 전 위치
        int beforeGold = gold; // 가공 전 골드
        hand = blocked; // 레일에서 장비 들기
        EndDrag(Station(0).center); // 이미 사용 중인 시설
        Check(gold==beforeGold && blocked.slot==Belt && blocked.pos==oldPosition,"가공 실패 후 복귀"); // 비용과 위치 확인
        hand = blocked; // 장비 재선택
        EndDrag(Slot(0).center); // 이미 차 있는 보관 칸
        Check(At(0)==picked && blocked.slot==Belt && blocked.pos==oldPosition,"보관 실패 후 복귀"); // 양쪽 장비 보존
        hand = picked; // 보관 장비 선택
        EndDrag(new Vector2(-1,-1)); // 화면 밖에 놓기
        Check(At(0)==picked && lost==0,"보관 장비 취소"); // 보관 위치 보존
        Debug.Log("CHI_DRAG_OK"); // 잘못 놓은 장비 복귀 확인
        BeginJob(Make(5,2,3),1); // 지팡이 마법부여
        BeginJob(Make(7,2,4),2); // 동시 작업 준비
        Craft(1.25f); // 대장간 절반
        yield return Shot("forging"); // 세 시설 작업 중
        Check(Approximately(page["meter0"].rect.rect.width,page["meter0"].width/2),"가공 진행률"); // 실제 시간 대조
        Craft(1.85f); // 앞의 두 시설 완료
        yield return Shot("workshop"); // 제작 화면
        yield return Shot("detail"); // 기본 설명 확인
        hand=At(18); // 가공 완료 도끼 선택
        pointer=Slot(12).center; // 철검과 비교
        yield return Shot("compare"); // 장비 비교 기록
        Check(hand!=null && hand.slot==18 && At(12).type==1 && page["description"].text.text.Contains("철검") && Fits(hand,12) && !Fits(hand,13),"비교 중 위치와 장착 조건 유지"); // 읽기 전용 검사
        EndDrag(); // 취소
        Debug.Log("CHI_COMPARE_OK"); // 완료 기록 // 장비 비교 안내
        Transport(4.6f); // 앞 장비의 폐기 임박 상태
        Check(At(Belt).warned,"폐기 예고"); // 경고 시점 검사
        yield return Shot("warning"); // 경고와 빨간 테두리
        hand = At(Belt); // 직접 폐기할 장비
        var removed = hand; // 폐기 대상 보관
        int beforeLoss = lost; // 기존 폐기 횟수
        Check(page["bin"].image.texture!=null && page["bin"].image.texture.name=="DisposalFurnace","용광로 그림 연결"); // 실제 씬의 그림 확인
        pointer = new Vector2(Bin.center.x,Bin.yMin+12); // 용광로 입구에 장비 올리기
        yield return Shot("furnace"); // 폐기 직전 안내 화면
        Check(page["note"].text.text.Contains("용광로") && page["hand"].image.color==Color.red && lost==beforeLoss,"폐기 전 경고"); // 놓기 전 장비 보존
        EndDrag(); // 용광로 위에서 선택 취소
        yield return Ready(); // 알림 복구 대기
        Check(items.Contains(removed) && lost==beforeLoss && !page["note"].text.text.Contains("용광로"),"용광로 위 취소"); // 장비와 기존 알림 복구
        hand = removed; // 같은 장비 재선택
        EndDrag(Bin.center); // 용광로 안에 놓기
        Check(!items.Contains(removed) && lost==beforeLoss+1,"직접 폐기"); // 선택한 장비 한 개만 제거
        clock+=0.21f; // 용광로 낙하 도중
        yield return Shot("melt"); // 폐기 후 화면
        Check(page["molten"].image.texture==page.equipment[removed.type] && lost==beforeLoss+1,"폐기 잔상과 소유 분리"); // 중복 소멸 방지
        Debug.Log("CHI_FURNACE_OK"); // 용광로 그림과 폐기 동작 확인
        Press("pause","pause"); // 정지 버튼
        yield return Shot("pause"); // 메뉴 촬영
        Press("play","play"); // 계속하기 버튼
        mobs.Clear(); // 일반전 종료
        wave = 3; // 보스 구간
        kills = EnemyGoal; // 지정 처치 완료
        spawnTime = 12; // 정비 시간
        yield return Shot("repair"); // 정비 화면
        spawnTime = 0; // 등장 시작
        Boss(0); // 보스 등장
        king.x = 5; // 접근 위치
        yield return Shot("boss"); // 등장
        Check(page.music.isPlaying && page.music.clip==throne && throne.length<woods.length && page.music.loop,"왕 테마 전환"); // 테마 검사
        var savedVolume=musicVolume; // 사용자 값 보존
        musicVolume=0; // 내부 시험
        Music(); // 반영
        Check(page.music.volume==0,"음악 음소거"); // 무음
        musicVolume=savedVolume; // 되돌림
        var sound=new float[4096]; // 파형 확인
        foreach(var clip in cues) // 효과별 검사
        {
            Check(clip.GetData(sound,0) && Array.Exists(sound,s=>Abs(s)>0.1f),"효과음 파형"); // 신호 확인
        }
        Debug.Log("CHI_AUDIO_OK"); // 기록 // 첫 단계
        roar=1.8f; // 전조
        yield return Shot("roar"); // 대응 촬영
        cooldown[1]=0; // 사용 가능
        Cast(1); // 차단
        Check(roar==15,"포효 차단"); // 확인
        roar=0; // 미차단
        Boss(0.01f); // 발동
        Check(trap==4,"포효 실패 시 약화"); // 효과
        glow=0; // 연출 정리
        king.hp = 224; // 단계 전환
        Boss(0.1f); // 부하 소환
        Check(Approximately(SlamTime(1,0.5f),1.15f) && Approximately(SlamTime(0.7f,2),1),"둔화 중 강타 시각"); // 중도 해제와 유지 구분
        float savedSlow=king.slow; king.slow=0; // 실제 1초 전
        slam=1; shield=0.2f; cooldown[2]=12; // 방어막이 더 일찍 끝나는 경우
        yield return Shot("ward-expiry"); // 만료 예고와 지면색
        Check(page["landing"].image.color.r>0.8f && page["hazard1Text"].text.text.Contains("만료"),"방벽 만료 경고 일치"); // 위험 표시 확인
        shield=1; Check(!Covered(1),"동시 만료는 위험"); // 경계값
        shield=2; Threats(); // 방어 가능
        Check(page["landing"].image.color.r<0.3f && page["hazard1Text"].text.text.Contains("유지"),"방벽 유지 표시 일치"); // 안전색 확인
        shield=cooldown[2]=0; king.slow=savedSlow; // 포효 차단 후 상태 복원
        slam = 1.2f; // 강타 전조
        yield return Shot("phase"); // 강타
        Check(page["hazard1"].rect.gameObject.activeInHierarchy && page["hazard1Text"].text.text.Contains("강타"),"강타 표시"); // 보스 전조
        hand=Make(2,2,6); // 교체 후보
        pointer=Slot(12).center; // 무기 칸
        yield return Shot("boss-compare"); // 전조와 동시 확인
        Check(StrikePower==15 && page["description"].text.text.Contains("초당 피해") && page.Area("tip").yMin>page.Area("boss").yMax,"철검과 보스 비교"); // 배치 확인
        EndDrag(); // 두 번째 단계
        NewRun(); // 첫 선택
        NeutralPick(); // 근접 동작 촬영 시작
        spawnTime = 20; // 추가 소환 대기
        clock = travel = 6.25f; // 숲의 동일한 장소
        Spawn(1,1.15f); // 가까이 다가온 고블린
        mobs[0].delay = 0.55f; // 첫 반격 대기
        Step(0.01f); // 기본 자세
        yield return Shot("duel"); // 대치 거리
        Step(WindupTime); // 철검 적중
        yield return Shot("strike"); // 검
        float originalSwing=swing; // 시점 보존
        int originalWeapon=fired; // 공격 기록
        for(int r=0;r<4;r++) // 그림판 행 검사
        {
            fired=new[]{4,5,2,3}[r]; // 대표 무기
            At(12).type=fired; // 장착
            swing=SwingTime*(r==0?0.52f:0.31f); // 대표 동작
            yield return Shot(new[]{"bow","staff","heavy","spear"}[r]); // 기록
            Check(page["hero"].image.texture==page.stances && Approximately(page["hero"].image.uvRect.y,(3-r)/4f),"무기 자세"); // 그림 확인
        }
        At(12).type=fired=originalWeapon; // 복원
        swing=originalSwing; // 시간 복원 // 평타
        Check(numbers[0].value!=null,"일반 피해 표시"); // 실전 숫자
        Pop(520,"32",1); // 치명타 색상 비교
        Pop(370,"회피",3); // 회피 색상 비교
        Pop(370,"-7",2); // 연속 피격 구분
        yield return Shot("damage"); // 표시 예시
        Check(numbers[2].y!=numbers[3].y && page["hit1"].text.resizeTextMaxSize==34,"피해 분리와 강조"); // 중첩 검사
        Array.Clear(numbers,0,numbers.Length); // 비교용 예시 제거
        Debug.Log("CHI_DAMAGE_OK"); // 판정 기록 // 주인공 전진
        Step(ReturnTime+0.01f); // 제자리 복귀
        yield return Shot("return"); // 타격 후 제자리
        Step(0.20f); // 적 공격
        yield return Shot("counter"); // 반격
        Spawn(0,3); // 동시 공격 대상
        mobs[0].hp=1; // 처치 직전 상태
        Cast(0); // 회전 베기
        Defeated(); // 골드 획득
        clock+=0.18f; // 효과 중간
        glow-=0.18f; // 궤적 진행
        yield return Shot("loot"); // 처치 연출
        Check(page["coin0"].rect.gameObject.activeSelf && page["trail0"].rect.gameObject.activeSelf,"보상과 참격"); // 표시 확인
        Debug.Log("CHI_FX_OK"); // 결과 기록 // 적 전진
        for(int job=0;job<6;job++) // 직업별 스킬 연결 확인
        {
            ResetRun(); BeginRole(job); Spawn(7,3); // 시전 상대
            Cast(job%3); glow=0.31f; // 서로 다른 기술
            yield return Shot("kit"+job); // 그림과 설명
            for(int slot=0;slot<3;slot++) Check(Approximately(page["skill"+slot].image.uvRect.x,job/6f) && page["qwe"[slot]+"Text"].text.text.Contains(arts[job,slot]),"직업별 스킬 그림"); // 좌표와 이름
        }
        Walkthrough(false,unarmedBoss:true); // 기본 철검 자동 전투
        Check(mode=="dead","맨손 보스전 패배 확인"); // 종료 상태 확인
        PlayerPrefs.DeleteKey(FeelingKey); // 이전 시험 응답 제외
        yield return Shot("dead"); // 패배 화면
        Press("rate","dead"); yield return Ready(); // 미선택
        Check(!page["rateSave"].button.interactable,"평가 기본값 없음"); // 강제 선택 방지
        Press("score5","dead"); yield return Ready(); Press("rateBack","dead"); yield return Ready(); // 취소
        Check(!PlayerPrefs.HasKey(FeelingKey),"평가 취소"); // 저장되지 않음 // 패배 화면
        Press("moreRecord","dead"); // 사망 원인
        yield return Shot("failure"); // 상세
        Check(page["ending"].text.text.Contains("마지막 피해") && !string.IsNullOrEmpty(report.finalBlow),"패배 원인"); // 실제 기록
        Press("summary","dead"); yield return Ready(); // 요약 복귀
        Press("restart","play"); // 재도전
        yield return Ready(); // 전투 준비
        Walkthrough(true); // 강화 장비 자동 전투
        yield return Shot("win"); // 승리
        Press("rate","win"); yield return Ready(); Press("score2","win"); yield return Ready(); // 선택
        Press("score3","win"); yield return Shot("rating"); // 선택 변경
        Press("rateSave","win"); yield return Ready(); // 로컬 저장
        Check(PlayerPrefs.GetString(FeelingKey).Contains("3/5 보통"),"변경 후 평가 저장"); // 결과
        Press("rate","win"); yield return Shot("rating-history"); // 최근 기록
        Press("rateClear","win"); yield return Ready(); // 삭제
        Check(!PlayerPrefs.HasKey(FeelingKey) && PlayerPrefs.HasKey(SaveKey),"평가만 삭제"); // 본편 보호
        Press("rateBack","win"); yield return Ready(); // 실제 완료 화면
        Press("title","title"); // 완료 후 메뉴 이동
        yield return Shot("continue"); // 이어하기 가능 메뉴
        string safeRun=PlayerPrefs.GetString(SaveKey); // 정상 검사본 보존
        PlayerPrefs.SetString(SaveKey,"{}"); // 필수 필드 누락
        yield return Ready(); // 메뉴 갱신
        Check(ResumeLabel()==null && SaveStatus()=="기록 손상" && !page["resume"].button.interactable,"손상 기록 구분"); // 진행 차단
        PlayerPrefs.SetString(SaveKey,safeRun); // 정상 저장 복구
        yield return Ready(); // 확인 화면 준비
        Press("start","confirm"); // 저장 경고 버튼
        yield return Shot("confirm"); // 기존 기록 확인
        Check(page["savedName"].text.text.Contains("숲"),"교체할 저장 이름"); // 확인 화면
        Press("back","title"); // 저장 유지
        yield return Ready(); // 메뉴 준비
        Press("resume","play"); // 저장 복원
        yield return Ready(); // 정비 전투 씬의 버튼 연결을 기다림
        Check(!page["q"].button.interactable && page["wait2"].text.text=="전투 전용","정비 기술 잠금"); // 정비에서 시전 금지
        int restCoins=gold; gold--; // 정비 중 자원 변경
        Press("pause","pause"); yield return Ready(); // 정비 종료 전 안내
        Check(page["titleText"].text.text.Contains("저장"),"저장 안내"); // 종료 방식 명시
        yield return Shot("rest-pause"); // 정비 정지 화면
        Press("title","title"); yield return Ready(); // 저장 후 이동
        Press("resume","play"); yield return Ready(); // 실제 메뉴로 재개
        Check(gold==restCoins-1 && ResumeLabel().Contains(":"),"정비 자원과 저장 시각 복구"); // 보스 보상 중복 방지
        gold=restCoins; // 비교 검사 자원 복구
        yield return Shot("rest"); // 자유 정비
        Check(report.rolls==0 && report.taken>0,"기록 저장 복원"); // 누적 피해 보존
        Check(traits!=0 && !choosing,"특성 저장 복원"); // 지역 완료
        Check(cleared && hp>0 && At(12).level==4,"자유 정비 복원"); // 완료 상태 확인
        Press("collection","collection"); // 전투 중 도감
        yield return Ready(); // 목록 준비
        int index = Array.FindIndex(gear,a=>!a.initial); // 첫 미해금 장비
        Press("gear"+index,"collection"); // 잠긴 무기 열람
        Check(!Unlocked(index) && tokens==1,"선택 시 비용 보존"); // 자동 소비 방지
        yield return Shot("unlock"); // 조각 보유 상태
        Press("unlock","collection"); // 별도 버튼으로 해금
        Check(Unlocked(index) && tokens==0 && !pool.Contains(index),"현재 도전 보존"); // 유지
        Press("back","play"); // 자유 정비
        yield return Ready(); // 화면 변경
        yield return CheckDescent(); // 기존 목록 확인
        ResetRun(); // 다음 도전 준비
        Check(pool.Contains(index),"다음 도전 해금"); // 새 목록 확인
        unlocks=0; // 기본 장비 풀
        Walkthrough(false,true); // 실수급군
        yield return Shot("report"); // 도전 결과
        Check(page["val1"].text.text==(report.rolls*3).ToString() && page["val6"].text.text=="1 / 1" && report.attempts==1,"실제 도전 통계"); // 화면과 기록 대조
        for(int id=0;id<12;id++) // 요약 항목과 수치 영역
        {
            Check(page.Area("tag"+id).xMax<=page.Area("val"+id).xMin && !string.IsNullOrEmpty(page["val"+id].text.text),"결과 이름과 수치 분리"); // 각 행 확인
        }
        Press("moreRecord",mode); // 자연 진행 상세
        yield return Shot("analysis"); // 장비와 비교 기록
        Check(page["best"].text.text.Contains("철검") && page["piece0"].image.texture==page.equipment[weapon],"주 무기 기록과 실제 장착"); // 원화 일치
        Debug.Log("CHI_SAMPLE "+report.Summary(lost).Replace("\n"," ")); // 요약
        Press("summary",mode); yield return Ready(); // 상세 닫기
        Check(page["ledger"].rect.gameObject.activeInHierarchy && !page["record"].rect.gameObject.activeInHierarchy,"기록 요약 복귀"); // 버튼 복귀
        Debug.Log("CHI_UI_OK"); // 화면 검증 완료
        Application.Quit(0); // 촬영 종료
    }
}
