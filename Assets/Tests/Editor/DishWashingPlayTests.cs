using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class DishWashingPlayTests
{
    private const string PreviousTutorialPref = "DishRushing.WashTests.PreviousTutorialPref";
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly MethodInfo Interact = typeof(PlayerInteractor).GetMethod("TryInteract", PrivateInstance);
    private static readonly MethodInfo FindTarget = typeof(PlayerInteractor).GetMethod("FindNearest", PrivateInstance);
    private static readonly MethodInfo CanInteractNow = typeof(PlayerInteractor).GetMethod("CanInteractNow", PrivateInstance);
    private static readonly MethodInfo Submit = typeof(DishWashingView).GetMethod("FinishBowl", PrivateInstance);
    private PlayerInteractor player;
    private Dishwasher station;
    private GameManager game;
    private CleanDishShelf shelf;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        SessionState.SetInt(PreviousTutorialPref, PlayerPrefs.GetInt(TutorialProgress.Key, -1));
        PlayerPrefs.SetInt(TutorialProgress.Key, 1);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene("Assets/Scenes/GamePlay.unity");
        yield return new EnterPlayMode();
        Time.timeScale = 1f;
        var tutorial = Object.FindFirstObjectByType<TutorialController>();
        if (tutorial != null) tutorial.enabled = false;
        IntroPlayer.Stop();
        DialogueBox.Close();
        InputModeManager.instance?.EnterGameplayMode();
        Object.FindFirstObjectByType<CountDownTime>()?.Release();
        Object.FindFirstObjectByType<BowlSpawn>()?.Release();
        Object.FindFirstObjectByType<CustomerSpawner>()?.Release();
        player = Object.FindFirstObjectByType<PlayerInteractor>();
        station = Object.FindFirstObjectByType<Dishwasher>();
        shelf = Object.FindFirstObjectByType<CleanDishShelf>();
        game = GameManager.Instance;
        Assert.That(shelf, Is.Not.Null, "The gameplay scene needs a delivery shelf.");
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (Application.isPlaying)
        {
            Time.timeScale = 1f;
            yield return new ExitPlayMode();
        }
        int previous = SessionState.GetInt(PreviousTutorialPref, -1);
        if (previous == -1) PlayerPrefs.DeleteKey(TutorialProgress.Key);
        else PlayerPrefs.SetInt(TutorialProgress.Key, previous);
        PlayerPrefs.Save();
    }

    [UnityTest]
    public IEnumerator WaterFlowsOnlyWhileRinsing()
    {
        GiveDirtyStack(1);
        station.Interact(player);
        var view = Object.FindFirstObjectByType<DishWashingView>();
        var water = view.transform.Find("Screen/Dirt/WaterFlow").GetComponent<UnityEngine.UI.RawImage>();
        Assert.That(water.enabled, Is.False);
        Assert.That(water.texture, Is.Not.Null);
        Assert.That(water.raycastTarget, Is.False);

        var updateMode = InputSystem.settings.updateMode;
        var inputRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var mouse = InputSystem.AddDevice<Mouse>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            Canvas.ForceUpdateCanvases();
            Vector2 center = RectTransformUtility.WorldToScreenPoint(null, water.transform.parent.position);
            var tick = typeof(DishWashingView).GetMethod("Update", PrivateInstance);
            // Drive each input sample and the view together, independent of Editor window focus.
            view.enabled = false;
            void Sample(MouseButton? button, bool addSoap = false)
            {
                var state = new MouseState { position = center };
                if (button.HasValue) state = state.WithButton(button.Value);
                InputSystem.QueueStateEvent(mouse, state);
                InputSystem.QueueStateEvent(keyboard, addSoap ? new KeyboardState(Key.Q) : new KeyboardState());
                InputSystem.Update();
                mouse.MakeCurrent();
                keyboard.MakeCurrent();
                tick.Invoke(view, null);
            }

            Sample(null);
            yield return null;
            Sample(null, addSoap: true);
            Assert.That(station.SoapLeft, Is.Positive, "Q adds a dose of soap.");
            Assert.That(water.enabled, Is.False, "Adding soap must leave the tap off.");
            var pour = view.transform.Find("Screen/Dirt/SoapPour").GetComponent<UnityEngine.UI.RawImage>();
            Assert.That(pour.enabled, Is.True);
            Assert.That(pour.texture, Is.Not.Null);
            Assert.That(Dishwasher.SoapPourDuration, Is.GreaterThanOrEqualTo(0.5));
            Rect openingFrame = pour.uvRect;
            Sample(MouseButton.Left);
            Assert.That(view.transform.Find("Screen/Dirt/Sponge").gameObject.activeSelf, Is.False);
            Assert.That(station.Scrub(Vector2.one * 64, 128, 255, 3, true), Is.False);
            Assert.That(station.AddSoapDose(), Is.False);
            Assert.That(station.SubmitCurrentBowl(out _), Is.EqualTo(WashOutcome.None));

            // Reopening the view uses the station's original clock.
            view.Hide();
            view.Show(station);
            var started = typeof(Dishwasher).GetField("soapPourStartedAt", PrivateInstance);
            started.SetValue(station, Time.realtimeSinceStartupAsDouble - 0.45);
            Sample(MouseButton.Right);
            Assert.That(pour.enabled, Is.True);
            Assert.That(pour.uvRect, Is.Not.EqualTo(openingFrame));
            Assert.That(water.enabled, Is.False);
            started.SetValue(station, Time.realtimeSinceStartupAsDouble - Dishwasher.SoapPourDuration);
            Sample(MouseButton.Right);
            Assert.That(pour.enabled, Is.False);
            Assert.That(water.enabled, Is.True);

            Sample(MouseButton.Left);
            Assert.That(view.transform.Find("Screen/Dirt/Sponge").gameObject.activeSelf, Is.True);
            Assert.That(water.enabled, Is.False, "Scrubbing must leave the tap off.");

            yield return null;
            Sample(MouseButton.Right);
            Assert.That(water.enabled, Is.True, "Rinsing starts the flow.");
            Rect first = water.uvRect;
            typeof(DishWashingView).GetField("waterStartedAt", PrivateInstance)
                .SetValue(view, Time.unscaledTimeAsDouble - 0.1);
            yield return null;
            Sample(MouseButton.Right);
            Assert.That(water.uvRect, Is.Not.EqualTo(first), "Holding the tap must advance frames.");

            Sample(MouseButton.Left);
            Assert.That(water.enabled, Is.False, "Releasing the tap stops the flow even while scrubbing.");
        }
        finally
        {
            view.enabled = true;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            InputSystem.settings.updateMode = updateMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = inputRouting;
            DishWashingMode.CloseCurrent();
        }
    }

    [UnityTest]
    public IEnumerator WasherPreservesTheCurrentBowlAndDeliveryPaysAtShelf()
    {
        var actions = player.GetComponent<PlayerInput>().actions;
        Assert.That(actions["Player/Interact"].bindings.Any(binding => binding.path == "<Keyboard>/e"), Is.True);
        Assert.That(actions["Player/CollectCleanBowls"].bindings.Any(binding => binding.path == "<Keyboard>/f"), Is.True);

        GiveDirtyStack(6);
        Vector2 washerApproach = (Vector2)station.GetComponent<Collider2D>().bounds.center + Vector2.down * 0.8f;
        MoveFeet(washerApproach);
        yield return null;
        Assert.That(station.CanInteract(player), Is.True, "The player should be able to load the washer.");
        Interact.Invoke(player, new object[] { false });
        Assert.That(DishWashingMode.IsOpen, Is.True);
        var view = Object.FindFirstObjectByType<DishWashingView>();
        Assert.That(view, Is.Not.Null);

        DirtMask dryMask = station.CurrentMask;
        ScrubAndRinse(1.10);
        Assert.That(dryMask.CleanRatio, Is.GreaterThan(0f).And.LessThanOrEqualTo(0.39f));
        DishWashingMode.CloseCurrent();
        yield return null;
        Interact.Invoke(player, new object[] { false });
        Assert.That(DishWashingMode.IsOpen, Is.True,
            () => $"Reopen Interact failed! CanInteractNow={CanInteractNow.Invoke(player, null)}, IsUIMode={InputModeManager.instance?.IsUIMode}, DialogueOpen={DialogueBox.IsOpen}, DirtyBowls={station.DirtyBowls}, Nearest={FindTarget.Invoke(player, new object[] { null, false })}");
        Assert.That(station.CurrentMask, Is.SameAs(dryMask));
        Assert.That(station.CurrentBowl.IsRinsed, Is.True);
        Assert.That(game.TotalMistakes, Is.Zero);
        Submit.Invoke(view, null);
        Assert.That(game.RejectedBowls, Is.EqualTo(1));
        Assert.That(station.DirtyBowls, Is.EqualTo(5));

        for (int i = 0; i < 4; i++)
        {
            if (i % 2 == 0)
            {
                Assert.That(station.AddSoapDose(), Is.True);
                while (station.SoapPourProgress < 1f) yield return null;
            }
            Assert.That(station.SoapLeft, Is.EqualTo(i % 2 == 0 ? 2 : 1));
            ScrubAndRinse(i % 2 == 0 ? 1.21 : 1.10);
            Assert.That(station.SoapLeft, Is.EqualTo(i % 2 == 0 ? 1 : 0));
            yield return null;
            Assert.That(station.DirtyBowls, Is.EqualTo(5 - i), "A fully clean bowl must wait for Space.");
            Submit.Invoke(view, null);
            if (i == 0)
            {
                Interact.Invoke(player, new object[] { true });
                Assert.That(player.CarriedBowls, Is.Zero, "The player cannot collect while washing.");
            }
        }

        Assert.That(station.WaitingBowls, Is.EqualTo(4));
        Assert.That(station.DirtyBowls, Is.EqualTo(1), "The next dirty bowl stays at the station when output is full.");
        Assert.That(game.PendingDelivery, Is.EqualTo(4));
        Assert.That(game.Money, Is.Zero);
        Assert.That(game.DeliveredBowls, Is.Zero);
        float autoCloseDeadline = Time.realtimeSinceStartup + 3f;
        while (DishWashingMode.IsOpen && Time.realtimeSinceStartup < autoCloseDeadline)
            yield return null;
        Assert.That(DishWashingMode.IsOpen, Is.False);
        MoveFeet(washerApproach);
        yield return null;
        Interact.Invoke(player, new object[] { false });
        Assert.That(DishWashingMode.IsOpen, Is.True, "Reopening a full station should show the pickup prompt.");
        float reopenedDeadline = Time.realtimeSinceStartup + 2f;
        while (DishWashingMode.IsOpen && Time.realtimeSinceStartup < reopenedDeadline)
            yield return null;
        Assert.That(DishWashingMode.IsOpen, Is.False, "A full station must return control so the clean stack can be collected.");
        yield return null;
        Interact.Invoke(player, new object[] { true });
        Assert.That(player.CarriedBowls, Is.EqualTo(4));
        Assert.That(game.PendingDelivery, Is.EqualTo(4));
        Assert.That(station.WaitingBowls, Is.Zero);

        // A tutorial remark may open while the test waits for the full output stack.
        // Close it as a player would before pressing E in the restaurant.
        DialogueBox.Close();
        var collider = shelf.GetComponent<Collider2D>();
        Vector2 edge = new Vector2(collider.bounds.center.x, collider.bounds.min.y);
        MoveFeet(edge + Vector2.down * 1.26f);
        yield return null;
        Interact.Invoke(player, new object[] { false });
        Assert.That(player.CarriedBowls, Is.EqualTo(4));
        MoveFeet(edge + Vector2.down * 1.19f);
        yield return null;
        DialogueBox.Close();
        InputModeManager.instance?.EnterGameplayMode();
        Assert.That(game.CanPlay, Is.True, "The shift must still accept a delivery.");
        Assert.That(shelf.CanInteract(player), Is.True, "The shelf must accept the carried clean stack.");
        Assert.That(Vector2.Distance(player.GetComponent<CircleCollider2D>().bounds.center,
            collider.ClosestPoint(player.GetComponent<CircleCollider2D>().bounds.center)), Is.LessThanOrEqualTo(1.2f));
        object[] targetArgs = { null, false };
        Assert.That(FindTarget.Invoke(player, targetArgs), Is.EqualTo(collider), "E must find the shelf as the nearest interactable.");
        Assert.That(DialogueBox.IsOpen, Is.False, "A tutorial or NPC dialogue must not cover the delivery check.");
        Assert.That(InputModeManager.instance == null || !InputModeManager.instance.IsUIMode, Is.True,
            "Gameplay input mode must be restored after leaving the washer.");
        Assert.That(CanInteractNow.Invoke(player, null), Is.EqualTo(true), "Player interaction must not be blocked by UI state.");
        Interact.Invoke(player, new object[] { false });
        yield return null;
        Interact.Invoke(player, new object[] { false });
        Assert.That(player.CarriedBowls, Is.Zero);
        Assert.That(game.PendingDelivery, Is.Zero);
        Assert.That(game.DeliveredBowls, Is.EqualTo(4));
        Assert.That(game.Money, Is.EqualTo(24));
    }

    [UnityTest]
    public IEnumerator CarryingCleanStackShowsCleanSprite()
    {
        var renderer = (SpriteRenderer)typeof(PlayerInteractor).GetField("carriedDishRenderer", PrivateInstance).GetValue(player);
        GiveDirtyStack(2);
        Assert.That(renderer.sprite.name, Is.EqualTo("bowls_1"));
        Object.Destroy(player.RemoveDish().gameObject);

        Assert.That(player.TryCarryCleanBowls(new[] { BowlQuality.Standard, BowlQuality.Perfect }), Is.True);
        yield return null;
        Assert.That(renderer.sprite.name, Is.EqualTo("bowls_clean_1"));
    }

    [UnityTest]
    public IEnumerator EmptyHandsDrainLeastAndRestRecovers()
    {
        var movement = player.GetComponent<Player>();
        var flags = PrivateInstance;
        var tick = typeof(Player).GetMethod("UpdateStamina", flags);
        var input = typeof(Player).GetField("moveInput", flags);
        typeof(Player).GetField("stamina", flags).SetValue(movement, 100f);
        typeof(Player).GetField("baseMovementDrain", flags).SetValue(movement, 1f);
        typeof(Player).GetField("drainPerBowl", flags).SetValue(movement, 2f);
        input.SetValue(movement, Vector2.right);
        tick.Invoke(movement, new object[] { 5f });
        Assert.That(movement.StaminaRatio, Is.EqualTo(0.95f).Within(0.001f));
        tick.Invoke(movement, new object[] { 0f });
        Assert.That(movement.StaminaRatio, Is.EqualTo(0.95f).Within(0.001f), "Pause must not drain stamina.");
        input.SetValue(movement, Vector2.zero);
        tick.Invoke(movement, new object[] { 1f });
        Assert.That(movement.StaminaRatio, Is.EqualTo(1f));
        GiveDirtyStack(2);
        input.SetValue(movement, Vector2.right);
        tick.Invoke(movement, new object[] { 5f });
        Assert.That(movement.StaminaRatio, Is.EqualTo(0.75f).Within(0.001f), "Two bowls must cost base + 2 * bowl drain.");
        yield return null;
    }

    [UnityTest]
    public IEnumerator EmptyHandExhaustionStopsMovementUntilRecovered()
    {
        var movement = player.GetComponent<Player>();
        var input = typeof(Player).GetField("moveInput", PrivateInstance);
        var read = typeof(Player).GetMethod("ReadMovement", PrivateInstance);
        var tick = typeof(Player).GetMethod("UpdateStamina", PrivateInstance);
        typeof(GameInput).GetProperty("moveInput").SetValue(GameInput.instance, Vector2.right);
        input.SetValue(movement, Vector2.right);
        movement.GetComponent<Rigidbody2D>().linearVelocity = Vector2.right * 5f;
        tick.Invoke(movement, new object[] { 1000f });
        Assert.That(movement.StaminaRatio, Is.Zero);
        Assert.That(read.Invoke(movement, null), Is.EqualTo(Vector2.zero));
        Assert.That(movement.GetComponent<Rigidbody2D>().linearVelocity, Is.EqualTo(Vector2.zero));
        movement.RestoreStamina(1f);
        Assert.That(read.Invoke(movement, null), Is.EqualTo(Vector2.zero));
        // Holding movement must still allow recovery while exhaustion blocks the character.
        input.SetValue(movement, Vector2.right);
        tick.Invoke(movement, new object[] { 2f });
        Assert.That(movement.CanLiftBowls, Is.True);
        Assert.That(read.Invoke(movement, null), Is.EqualTo(Vector2.right));
        typeof(GameInput).GetProperty("moveInput").SetValue(GameInput.instance, Vector2.zero);
        yield return null;
    }

    [UnityTest]
    public IEnumerator ExhaustedPlayerMustRecoverBeforeLiftingAgain()
    {
        GiveDirtyStack(1);
        var movement = player.GetComponent<Player>();
        typeof(Player).GetField("moveInput", PrivateInstance).SetValue(movement, Vector2.right);
        var staminaUpdate = typeof(Player).GetMethod("UpdateStamina", PrivateInstance);
        staminaUpdate.Invoke(movement, new object[] { 1000f });
        Assert.That(player.CarriedBowls, Is.Zero);
        Assert.That(movement.CanLiftBowls, Is.False);

        movement.RestoreStamina(1f);
        Assert.That(movement.CanLiftBowls, Is.False, "A single frame of recovery must not hide the exhaustion prompt.");
        movement.RestoreStamina(100f);
        Assert.That(movement.CanLiftBowls, Is.True);
        yield return null;
    }

    [UnityTest]
    public IEnumerator FirstOrientationResetsScoreButReplayKeepsIt()
    {
        var tutorial = Object.FindFirstObjectByType<TutorialController>();
        var holdingShift = typeof(TutorialController).GetField("holdingShift", PrivateInstance);
        var finish = typeof(TutorialController).GetMethod("FinishOrientation", PrivateInstance);
        holdingShift.SetValue(tutorial, true);
        game.BowlsSpawned(6);
        game.BowlWashed(true);
        Assert.That(game.Deliver(new[] { BowlQuality.Perfect }), Is.True);
        game.BowlWashed(true);
        for (int i = 0; i < 4; i++) game.BowlWashed(false);
        Assert.That(game.ShiftEnded, Is.False, "Practice faults must not end the shift before it starts.");

        finish.Invoke(tutorial, null);
        Assert.That(game.DeliveredBowls, Is.Zero);
        Assert.That(game.TotalMistakes, Is.Zero);
        Assert.That(game.Money, Is.Zero);
        Assert.That(game.PendingDelivery, Is.EqualTo(1));

        Assert.That(game.Deliver(new[] { BowlQuality.Standard }), Is.True);
        finish.Invoke(tutorial, null);
        Assert.That(game.DeliveredBowls, Is.EqualTo(1));
        Assert.That(game.Money, Is.EqualTo(5));
        yield return null;
    }

    [UnityTest]
    public IEnumerator NinthDeliveryDoesNotWinWhenTheFinalBowlIsStillOnHandAtTimeout()
    {
        var timer = Object.FindFirstObjectByType<CountDownTime>();
        var quality = new[] { BowlQuality.Standard };
        for (int i = 0; i < 9; i++)
        {
            game.BowlWashed(true);
            Assert.That(game.Deliver(quality), Is.True);
        }
        game.BowlWashed(true);
        Assert.That(player.TryCarryCleanBowls(quality), Is.True);
        Assert.That(game.ShiftEnded, Is.False);
        typeof(CountDownTime).GetField("timeRemaining", PrivateInstance)
            .SetValue(timer, 0.025f);
        float deadline = Time.realtimeSinceStartup + 2f;
        while (!game.ShiftEnded && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(game.ShiftEnded, Is.True);
        Assert.That(player.TryDeliverCleanBowls(), Is.False);
        Assert.That(game.DeliveredBowls, Is.EqualTo(9));
        Assert.That(game.PendingDelivery, Is.EqualTo(1));
        Assert.That(game.Money, Is.EqualTo(45));
        AssertResultContains("Đã giao: 9/10", "Hết giờ");
    }

    [UnityTest]
    public IEnumerator TenthDeliveryWinsWithThreeMistakes()
    {
        var quality = new[] { BowlQuality.Standard };
        game.BowlWashed(false);
        game.BowlWashed(false);
        game.BowlBroken();
        for (int i = 0; i < 10; i++)
        {
            game.BowlWashed(true);
            Assert.That(game.Deliver(quality), Is.True);
        }
        yield return null;
        Assert.That(game.ShiftEnded, Is.True);
        AssertResultContains("Đã giao: 10/10", "Lỗi: 3/3");
    }

    [UnityTest]
    public IEnumerator FourthCombinedMistakeEndsTheShift()
    {
        game.BowlWashed(false);
        game.BowlWashed(false);
        game.BowlBroken();
        Assert.That(game.ShiftEnded, Is.False);
        game.BowlWashed(false);
        yield return null;
        Assert.That(game.ShiftEnded, Is.True);
        AssertResultContains("Lỗi: 4/3", "Quá số lỗi cho phép");
    }

    private static void AssertResultContains(string first, string second)
    {
        var view = Object.FindFirstObjectByType<GameOverView>();
        Assert.That(view, Is.Not.Null);
        Assert.That(view.SummaryText, Does.Contain(first).And.Contain(second));
    }

    [UnityTest]
    public IEnumerator HudUsesLevelGoalsAndKeepsTheDrinkSlotAndFootstepEffects()
    {
        var hud = Object.FindFirstObjectByType<HudStats>();
        var root = hud.transform.Find("HUD");
        var goal = root.Find("CleanProgress/CleanCount").GetComponent<TMP_Text>();
        var pay = root.Find("CurrentPay/PayValue").GetComponent<TMP_Text>();
        var levels = Resources.Load<LevelCatalogSO>("LevelCatalog");
        hud.Configure(levels.GetLevel(2));
        game.BowlWashed(true);
        Assert.That(goal.text, Does.Contain("0/18"), "Washing alone must not advance the Hell delivery quota.");
        Assert.That(game.Deliver(new[] { BowlQuality.Standard }), Is.True);
        Assert.That(goal.text, Does.Contain("1/18"));
        hud.Configure(levels.GetLevel(1));
        Assert.That(pay.text, Does.Contain("/80"));
        game.SetBonusPerBowl(2);
        Assert.That(root.Find("CurrentPay/PayCaption").GetComponent<TMP_Text>().text, Does.Contain("+2"));

        var chefHud = new SerializedObject(Object.FindFirstObjectByType<ChefHelpHud>());
        foreach (string field in new[] { "slot", "icon", "quantity" })
            Assert.IsNotNull(chefHud.FindProperty(field).objectReferenceValue, field);
        var step = player.GetComponentInChildren<FootstepSound>(true);
        Assert.IsNotNull(step);
        Assert.IsFalse(step.enabled);
        Assert.IsTrue(player.GetComponent<PlayerFootstepVfx>().enabled);
        yield return null;
    }

    private void GiveDirtyStack(int count)
    {
        var stack = new GameObject("Practice stack", typeof(SpriteRenderer), typeof(DishPickup));
        var data = ScriptableObject.CreateInstance<BowlSO>();
        data.bowlCount = count;
        var pickup = stack.GetComponent<DishPickup>();
        pickup.Setup(data);
        Object.Destroy(data);
        pickup.Interact(player);
    }

    private void ScrubAndRinse(double seconds)
    {
        var center = Vector2.one * (DirtMask.Size / 2f);
        Assert.That(station.Scrub(center, 128f, 255, 3f, true), Is.True);
        station.CurrentBowl.Rinse(seconds);
    }

    private void MoveFeet(Vector2 target)
    {
        var feet = player.GetComponent<CircleCollider2D>();
        var body = player.GetComponent<Rigidbody2D>();
        Vector2 position = (Vector2)player.transform.position + target - (Vector2)feet.bounds.center;
        player.transform.position = new Vector3(position.x, position.y, player.transform.position.z);
        body.position = position;
        body.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
    }

}
