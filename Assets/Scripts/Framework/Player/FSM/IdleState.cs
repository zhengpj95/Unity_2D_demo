/// <summary>播放角色待机动画的状态。</summary>
public class IdleState : BaseState
{
  /// <summary>创建待机状态并关联所属角色。</summary>
  /// <param name="owner">此状态所属的角色。</param>
  public IdleState(Character owner) : base(owner)
  {
  }

  /// <summary>进入待机状态时播放待机动画。</summary>
  public override void OnEnter()
  {
    owner.Animation.Play(EntityState.Idle);
  }
}