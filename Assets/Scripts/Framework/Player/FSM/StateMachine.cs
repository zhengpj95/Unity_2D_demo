/// <summary>
/// 维护当前状态并转发状态生命周期回调；由所属角色负责调用逐帧更新。
/// </summary>
public class StateMachine
{
  private IState _currentState;

  /// <summary>当前状态；尚未进入状态或已切换为 null 时返回 null。</summary>
  public IState CurrentState => _currentState;

  /// <summary>
  /// 切换当前状态：先退出旧状态，再设置并进入新状态。
  /// 传入 null 可退出并清空当前状态。
  /// </summary>
  /// <param name="newState">要进入的状态，允许为 null。</param>
  public void ChangeState(IState newState)
  {
    if (_currentState == newState)
    {
      return;
    }

    _currentState?.OnExit();
    _currentState = newState;
    // 先更新当前状态，再调用进入回调，使回调中读取到的状态保持一致。
    _currentState?.OnEnter();
  }

  /// <summary>驱动当前状态的逐帧逻辑；需由角色的 Update 调用。</summary>
  public void OnUpdate()
  {
    _currentState?.OnUpdate();
  }
}