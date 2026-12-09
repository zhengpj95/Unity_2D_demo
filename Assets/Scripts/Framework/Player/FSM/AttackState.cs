/// <summary>播放攻击动画，并在当前动画播放完毕后返回待机状态。</summary>
public class AttackState : BaseState
{
  /// <summary>创建攻击状态并关联所属角色。</summary>
  /// <param name="owner">此状态所属的角色。</param>
  public AttackState(Character owner) : base(owner)
  {
  }

  /// <summary>进入攻击状态时播放攻击动画。</summary>
  public override void OnEnter()
  {
    owner.Animation.Play(EntityState.Attack, 0.5f);
  }

  /// <summary>攻击动画结束后切回待机状态。</summary>
  public override void OnUpdate()
  {
    base.OnUpdate();
    if (owner.Animation.IsCurrentAnimFinished())
    {
      owner.FSM.ChangeState(owner.IdleState);
    }
  }
}