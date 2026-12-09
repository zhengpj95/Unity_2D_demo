/// <summary>定义状态进入、退出和逐帧更新的生命周期回调。</summary>
public interface IState
{
  /// <summary>状态成为当前状态时调用，用于一次性初始化。</summary>
  void OnEnter();

  /// <summary>状态不再是当前状态时调用，用于清理本状态持有的临时行为。</summary>
  void OnExit();

  /// <summary>状态处于激活期间逐帧调用。</summary>
  void OnUpdate();
}

/// <summary>
/// 角色状态基类，保存所属角色引用，并为可选生命周期回调提供空实现。
/// </summary>
public abstract class BaseState : IState
{
  /// <summary>此状态所属的角色，用于访问状态机和角色组件。</summary>
  protected Character owner;

  /// <summary>
  /// 创建角色状态并绑定其所属角色。
  /// </summary>
  /// <param name="owner">此状态所属的角色。</param>
  protected BaseState(Character owner)
  {
    this.owner = owner;
  }

  /// <summary>可选的进入回调；派生状态按需重写。</summary>
  public virtual void OnEnter()
  {
  }

  /// <summary>可选的退出回调；派生状态按需重写并清理自身行为。</summary>
  public virtual void OnExit()
  {
  }

  /// <summary>可选的逐帧回调；派生状态按需重写。</summary>
  public virtual void OnUpdate()
  {
  }
}