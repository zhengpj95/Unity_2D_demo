using System;
using UnityEngine;

/// <summary>
/// 角色基类：创建并驱动角色状态机，提供状态共用的动画组件。
/// </summary>
public class Character : MonoBehaviour
{
  private string _username;

  /// <summary>角色使用的状态机，由 Awake 初始化。</summary>
  public StateMachine FSM { get; private set; }

  /// <summary>封装角色 Animator 操作的动画组件。</summary>
  public AnimationComponent Animation { get; private set; }

  /// <summary>预创建并复用的待机状态。</summary>
  public IdleState IdleState { get; private set; }

  /// <summary>预创建并复用的移动状态。</summary>
  public RunState RunState { get; private set; }

  /// <summary>预创建并复用的攻击状态。</summary>
  public AttackState AttackState { get; private set; }

  /// <summary>
  /// 初始化状态机、动画组件和状态实例；状态实例在角色存活期间复用。
  /// </summary>
  public virtual void Awake()
  {
    FSM = new StateMachine();
    Animation = new AnimationComponent(GetComponent<Animator>());
    CreateStates();
  }

  /// <summary>进入初始待机状态。</summary>
  public virtual void Start()
  {
    FSM.ChangeState(IdleState);
  }

  /// <summary>每帧驱动当前状态的持续逻辑。</summary>
  public virtual void Update()
  {
    FSM.OnUpdate();
  }

  /// <summary>创建此角色支持的状态；派生角色可按需扩展状态集合。</summary>
  private void CreateStates()
  {
    IdleState = new IdleState(this);
    RunState = new RunState(this);
    AttackState = new AttackState(this);
  }
}