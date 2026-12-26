using UnityEngine; // 전투 화면

public sealed partial class Chi : MonoBehaviour // 보관함 합성
{
    Item Partner(Item keep) // 잠그지 않은 미가공 재료 한 개
    {
        if(keep==null || keep.locked || keep.slot<0 || keep.slot>=12 || keep.tier>=4 || !items.Contains(keep)) return null; // 기준 장비 검사
        for(int i=0;i<12;i++) // 앞쪽 칸부터 표시와 확정에 같은 순서 적용
        {
            var it=At(i); // 해당 칸
            if(it!=null && it!=keep && !it.locked && it.type==keep.type && it.tier==keep.tier && it.level==0 && it.bonus==0 && it.magic==0) return it; // 가공품 보호
        }
        return null; // 적합한 재료 없음
    }
    string FusionHint(Item keep,Item material) // 소모 전 손실 미리보기
    {
        string cost=material.mods==0?"":"\n<color=#FFAC95>사라질 옵션   "+ModLine(material).Trim()+"</color>"; // 재료의 무작위 옵션은 승계되지 않음
        return "<color=#FFDA73>F  합성  ·  "+(material.slot+1)+"번 칸 소모  →  "+Grades[keep.tier+1]+"</color>"+cost; // 목표 등급과 재료 위치
    }
    void Fuse(Item keep) // 직접 확정
    {
        var material=Partner(keep); // 입력 시 재검사
        if(material==null) // 잘못된 조합
        {
            Tell("보관함에 잠금 없는 같은 종류·등급의 미가공 장비가 필요합니다"); // 안내
            return; // 소모 없음
        }
        items.Remove(material); // 재료 한 개 소비
        keep.tier++; Imbue(keep); // 고유 옵션 유지
        report.fusions++; // 도전 기록
        PlayCue(Cue.Arcane); // 완료음
        Tell("합성 성공   "+gear[keep.type].name+"  ·  "+Grades[keep.tier]); // 새 등급
    }
}
