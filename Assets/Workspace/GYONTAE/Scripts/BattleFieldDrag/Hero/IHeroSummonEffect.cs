/// <summary>
/// 영웅이 소환될 때 재생하는 연출. 영웅 프리팹에 붙이면 CHeroDisplaySetup 이 찾아서 재생한다.
/// </summary>
public interface IHeroSummonEffect
{
    /// <summary>
    /// 소환 연출을 처음부터 재생한다.
    /// </summary>
    void PlaySummon();
}
