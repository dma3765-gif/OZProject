using System;
using UnityEngine;

/// <summary>
/// 영웅 / 아이템 보드가 함께 쓰는 보드 공용 기능 (칸 찾기, 포인터, 하이라이트, 드래그 잠금)
/// ㄴ 아이템 보드는 영웅 보드 전체가 아니라 이 기능만 알면 된다.
/// </summary>
public interface IBoardServices
{
    // 대기석 그리드 (빈 칸 찾기용)
    CHeroGrid BenchGrid { get; }

    // 풀 사용 여부 (같은 보드의 시스템이 같은 규칙으로 생성 / 반환)
    bool UsePool { get; }

    // 전투 중 여부 (전투 중엔 필드 잠금)
    bool IsBattle { get; }

    // 보드를 비추는 카메라 → 칸 위 오브젝트의 클릭 판정 영역을 화면에 보이는 칸에 맞출 때
    Camera ViewCamera { get; }

    /// <summary>
    /// 영웅이 필드 칸에 배치되어 있는지 여부
    /// </summary>
    bool IsOnField(CHero hero);

    /// <summary>
    /// 화면 좌표를 그리드 평면(z = 0) 위의 월드 좌표로 바꾼다.
    /// </summary>
    Vector3 GetPointerWorld(Vector2 screenPosition);

    /// <summary>
    /// 월드 좌표가 속한 그리드 칸을 찾는다. 없으면 IsValid == false
    /// </summary>
    SCellRef FindCell(Vector3 world);

    /// <summary>
    /// 대상 칸에 결과 색으로 하이라이트를 표시한다.
    /// </summary>
    void ShowHighlight(SCellRef target, EDropResult result);

    /// <summary>
    /// 하이라이트를 숨긴다.
    /// </summary>
    void HideHighlight();

    /// <summary>
    /// 영웅 / 아이템 드래그가 진행 중이라 잠금이 잡혀 있는지
    /// </summary>
    bool IsDragLocked { get; }

    /// <summary>
    /// 드래그 잠금을 잡는다. 다른 드래그가 진행 중이면 false
    /// </summary>
    bool TryAcquireDragLock(object owner);

    /// <summary>
    /// 잡고 있던 드래그 잠금을 푼다.
    /// </summary>
    void ReleaseDragLock(object owner);
}

/// <summary>
/// 영웅에게 붙어 있는 것(아이템 등)을 챙겨야 하는 시스템이 구독하는 영웅 보드 이벤트와 합성 규칙 등록
/// </summary>
public interface IHeroBoardEvents
{
    // 합성 직전 (드래그한 영웅, 대상 영웅)
    event Action<CHero, CHero> OnHeroMerging;

    // 합성 완료 (새로 생성된 영웅)
    event Action<CHero> OnHeroMerged;

    // 영웅 제거 직전 (사망, 판매 등)
    event Action<CHero> OnHeroRemoving;

    // 전투 상태가 바뀜 (전투 중 여부)
    event Action<bool> OnBattleChanged;

    /// <summary>
    /// 영웅 합성을 추가로 막을 수 있는 규칙을 등록한다.
    /// </summary>
    void RegisterMergeRule(IHeroMergeRule rule);

    /// <summary>
    /// 등록한 합성 규칙을 뺀다.
    /// </summary>
    void UnregisterMergeRule(IHeroMergeRule rule);
}
