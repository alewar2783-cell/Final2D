using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;

public class WalkStateTests
{
    private GameObject _go;
    private CombatantView _view;
    private Animator _animator;

    [SetUp]
    public void SetUp()
    {
        var controller = new AnimatorController();
        controller.AddLayer("Base");
        var sm = controller.layers[0].stateMachine;
        sm.AddState("Reposo");
        sm.AddState("Caminar");

        var data = ScriptableObject.CreateInstance<CombatantData>();
        data.idleState = "Reposo";
        data.walkState = "Caminar";

        _go = new GameObject("heroe");
        _animator = _go.AddComponent<Animator>();
        _animator.runtimeAnimatorController = controller;
        _view = _go.AddComponent<CombatantView>();
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        typeof(CombatantView).GetField("_data", flags).SetValue(_view, data);

        // En EditMode Unity no llama a Awake al agregar el componente.
        typeof(CombatantView).GetMethod("Awake", flags).Invoke(_view, null);
        _animator.Rebind();
        _animator.Update(0f);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_go);

    [Test]
    public void ConEstadoDeCaminar_HasWalkEsVerdadero() => Assert.IsTrue(_view.HasWalk);

    [Test]
    public void SinEstadoDeCaminar_HasWalkEsFalsoYNoCambiaNada()
    {
        _view.Data.walkState = "NoExiste";
        Assert.IsFalse(_view.HasWalk);
        Assert.DoesNotThrow(() => _view.SetWalking(true));
    }

    [Test]
    public void CaminarDosVeces_NoReiniciaElClip()
    {
        _view.SetWalking(true);
        _animator.Update(0.4f);
        float before = _animator.GetCurrentAnimatorStateInfo(0).normalizedTime;

        _view.SetWalking(true);
        Assert.AreEqual(before, _animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 0.0001f);
    }

    [Test]
    public void DejarDeCaminar_VuelveAlReposo()
    {
        _view.SetWalking(true);
        _animator.Update(0f);
        _view.SetWalking(false);
        _animator.Update(0f);
        Assert.IsTrue(_animator.GetCurrentAnimatorStateInfo(0).IsName("Reposo"));
    }

    [Test]
    public void UnPersonajeCaido_NoCamina()
    {
        _view.SetDown(true);
        _view.SetWalking(true);
        _animator.Update(0f);
        Assert.IsFalse(_animator.GetCurrentAnimatorStateInfo(0).IsName("Caminar"));
    }
}
