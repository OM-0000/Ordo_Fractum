using NUnit.Framework;
using UnityEngine;

/// <summary>
/// EditMode regression tests for EnemyStateManager's transition rules.
/// These tests deliberately omit EnemyCombat, EnemyPosture, NavMeshAgent,
/// and BehaviorGraphAgent to isolate state arbitration from gameplay dependencies.
/// </summary>
public class EnemyStateTransitionTests
{
    private GameObject enemyObject;
    private EnemyStateManager manager;

    [SetUp]
    public void SetUp()
    {
	    enemyObject = new GameObject("Enemy State Transition Test");

	    manager = enemyObject.AddComponent<EnemyStateManager>();

	    // EditMode does not guarantee normal MonoBehaviour lifecycle execution.
	    // Initialize the states if Awake has not executed.
	    if (manager.NeutralState == null)
	    {
		manager.Awake();
	    }

	    Assert.IsNotNull(manager.NeutralState);
	    Assert.IsNotNull(manager.BlockState);
	    Assert.IsNotNull(manager.StunnedState);
	    Assert.IsNotNull(manager.DeathState);
	    Assert.IsNotNull(manager.ExecutedState);
	    Assert.IsNotNull(manager.AttackingState);

	    Assert.IsTrue(
		manager.SwitchState(manager.NeutralState),
		"Enemy should initialize into NeutralState."
	    );
    }

    [TearDown]
    public void TearDown()
    {
        if (enemyObject != null)
            Object.DestroyImmediate(enemyObject);
    }

    [Test]
    public void NeutralToBlock_IsAllowed()
    {
        Assert.IsTrue(manager.SwitchState(manager.BlockState));
        Assert.AreSame(manager.BlockState, manager.CurrentState);
    }

    [Test]
    public void BlockToAttack_WithoutForce_IsRejected()
    {
        Assert.IsTrue(manager.SwitchState(manager.BlockState));
        Assert.IsFalse(manager.SwitchState(manager.AttackingState));
        Assert.AreSame(manager.BlockState, manager.CurrentState);
    }

    [Test]
    public void AttackToBlock_WithoutForce_IsRejected()
    {
        Assert.IsTrue(manager.SwitchState(manager.AttackingState));
        Assert.IsFalse(manager.SwitchState(manager.BlockState));
        Assert.AreSame(manager.AttackingState, manager.CurrentState);
    }

    [Test]
    public void RequestStun_FromNeutral_EntersStunnedState()
    {
        manager.RequestStun();
        Assert.AreSame(manager.StunnedState, manager.CurrentState);
        Assert.IsFalse(manager.AllowsAI);
    }

    [Test]
    public void StunnedToNeutral_WithoutForce_IsRejected()
    {
        manager.RequestStun();
        Assert.IsFalse(manager.SwitchState(manager.NeutralState));
        Assert.AreSame(manager.StunnedState, manager.CurrentState);
    }

    [Test]
    public void Execution_FromStunned_IsAllowed()
    {
        manager.RequestStun();
        Assert.IsTrue(manager.RequestExecution());
        Assert.AreSame(manager.ExecutedState, manager.CurrentState);
        Assert.IsFalse(manager.AllowsAI);
    }

    [Test]
    public void Execution_FromNeutral_IsRejected()
    {
        Assert.IsFalse(manager.RequestExecution());
        Assert.AreSame(manager.NeutralState, manager.CurrentState);
    }

    [Test]
    public void Death_FromStunned_OverridesCurrentState()
    {
        manager.RequestStun();
        manager.RequestDeath();
        Assert.AreSame(manager.DeathState, manager.CurrentState);
        Assert.IsFalse(manager.AllowsAI);
    }

    [Test]
    public void DeathToNeutral_EvenWithForce_IsRejected()
    {
        manager.RequestDeath();
        Assert.IsFalse(manager.SwitchState(manager.NeutralState, true));
        Assert.AreSame(manager.DeathState, manager.CurrentState);
    }

    [Test]
    public void DeathToStunned_EvenWithForce_IsRejected()
    {
        manager.RequestDeath();
        Assert.IsFalse(manager.SwitchState(manager.StunnedState, true));
        Assert.AreSame(manager.DeathState, manager.CurrentState);
    }

    [Test]
    public void TransitionToSameState_IsRejected()
    {
        Assert.IsFalse(manager.SwitchState(manager.NeutralState));
        Assert.AreSame(manager.NeutralState, manager.CurrentState);
    }

    [Test]
    public void TransitionToNull_IsRejected()
    {
        Assert.IsFalse(manager.SwitchState(null));
        Assert.AreSame(manager.NeutralState, manager.CurrentState);
    }
}
