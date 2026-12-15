using System; // 기본 자료형
using System.Collections.Generic; // 목록과 사전
using UnityEngine; // 게임 엔진 기능
using UnityEngine.InputSystem; // 키보드와 마우스
using static UnityEngine.Mathf; // 수치 계산
using Rng = UnityEngine.Random; // 무작위 추첨

public sealed partial class Chi : MonoBehaviour // 룰렛 대장간 화면과 진행 관리
{
    float swing; // 공격 동작 남은 시간
    void Landscape(float time) // 숲 배경 표시
    {
        for (int i = 0; i < 32; i++) // 하늘의 색 띠 순회
        {
            Box(new Rect(0,i*12,1280,13),Color.Lerp(new Color32(50,139,230,255),new Color32(232,250,246,255),i/26f)); // 하늘 색 그라데이션
        }
        for (int i = 0; i < 2; i++) // 양쪽 경계 연결
        {
            Pic("Castle",new Rect(i*1450-Round(time*13%1450),-36,1451,380)); // 멀리 있는 성과 산
            Pic("Ground",new Rect(i*1280-Round(time*154%1280),77,1281,395)); // 가까운 잔디와 길
        }
    }

    void Runner(float x,float feet,float size,float time) // 주인공 동작 선택
    {
        bool attack = swing > 0; // 공격 여부
        int frame = attack ? Clamp((int)((0.34f-swing)*14),0,4) : (int)(time*12)%6; // 재생할 그림 번호
        Pic("Hero",new Rect(x-size/2,feet-size*0.95f,size,size),frame/6f,attack ? 0 : 0.5f,1f/6,0.5f); // 투명 그림 한 장 표시
    }
}
