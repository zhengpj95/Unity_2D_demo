using UnityEngine;

/// <summary>播放移动动画，并在没有方向输入时切回待机状态。</summary>
public class RunState : BaseState
{
  /// <summary>创建移动状态并关联所属角色。</summary>
  /// <param name="owner">此状态所属的角色。</param>
  public RunState(Character owner) : base(owner)
  {
  }

  /// <summary>进入移动状态时播放移动动画。</summary>
  public override void OnEnter()
  {
    owner.Animation.Play(EntityState.Run);
  }

  /// <summary>
  /// 读取旧 Input Manager 的方向轴；玩家输入归零时切回待机。
  /// </summary>
  public override void OnUpdate()
  {
    if (Input.GetAxisRaw("Horizontal") == 0 && Input.GetAxisRaw("Vertical") == 0)
    {
      owner.FSM.ChangeState(owner.IdleState);
    }
  }
}