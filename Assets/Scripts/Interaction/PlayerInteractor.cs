using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private LayerMask interactableLayer;
    [SerializeField] private GameObject carriedDishVisual;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 1f, 0f);
    [SerializeField] private float interactRadius = 1.2f;
    [SerializeField] private int maxCarriedBowls = 10;
    [SerializeField] private AudioClip pickupSound;
    [SerializeField] private List<Sprite> BowlSpritesList;
    [SerializeField] private List<Sprite> cleanBowlSpritesList;

    private readonly List<Collider2D> hits = new List<Collider2D>();
    private readonly Dictionary<Collider2D, IInteractable> interactables = new Dictionary<Collider2D, IInteractable>();
    private CircleCollider2D feetCollider;
    private ContactFilter2D filter;
    private readonly List<DishPickup> carriedDishes = new List<DishPickup>();
    private readonly List<BowlQuality> cleanBowls = new List<BowlQuality>(4);
    private SpriteRenderer carriedDishRenderer;
    private Animator carriedDishAnimator;
    private Vector3 carryPosition;
    private bool playingBowlBreak;
    private static readonly int BowlBreakState = Animator.StringToHash("Base Layer.BowlsBreak");
    private int lastInteractionFrame = -1;
    private bool interactRequested;
    private InputAction interactAction;
    private InputAction collectAction;
    private InteractPrompt prompt;
    private Player movement;
    private AudioSource pickupAudioSource;

    /// <summary>Raised after a dish stack was actually added to the player's hands.</summary>
    public event Action<DishPickup> DishPicked;

    public bool HasDish => HasDirtyDishes || HasCleanBowls;
    public bool HasDirtyDishes => carriedDishes.Count > 0;
    public bool HasCleanBowls => cleanBowls.Count > 0;
    public int CarriedBowls => dirtyBowls + cleanBowls.Count;
    private int dirtyBowls;

    public int MaxCarriedBowls => maxCarriedBowls;
    public bool CanCarry(int bowls) => bowls > 0 && CarriedBowls + bowls <= maxCarriedBowls &&
        (movement == null || movement.CanLiftBowls);

    private void Awake()
    {
        feetCollider = GetComponent<CircleCollider2D>();
        movement = GetComponent<Player>();
        pickupAudioSource = gameObject.AddComponent<AudioSource>();
        pickupAudioSource.playOnAwake = false;
        pickupAudioSource.spatialBlend = 0f;
        if (interactableLayer.value == 0)
            interactableLayer = LayerMask.GetMask("Interactable");
        var playerInput = GetComponent<PlayerInput>();
        if (playerInput != null && playerInput.actions != null)
        {
            interactAction = playerInput.actions.FindAction("Player/Interact", false);
            collectAction = playerInput.actions.FindAction("Player/CollectCleanBowls", false);
        }
        filter = new ContactFilter2D();
        filter.SetLayerMask(interactableLayer);
        filter.useTriggers = true;
        if (carriedDishVisual != null)
        {
            carriedDishRenderer = carriedDishVisual.GetComponent<SpriteRenderer>();
            if (carriedDishRenderer != null)
            {
                // Sort the carried stack against the tilemap independently of the player's feet.
                if (!carriedDishVisual.TryGetComponent(out SortingGroup dishGroup))
                    dishGroup = carriedDishVisual.AddComponent<SortingGroup>();
                dishGroup.sortingLayerID = carriedDishRenderer.sortingLayerID;
                dishGroup.sortingOrder = carriedDishRenderer.sortingOrder;
                dishGroup.sortAtRoot = true;
            }
            carryPosition = carriedDishVisual.transform.localPosition;
            carriedDishAnimator = carriedDishVisual.GetComponent<Animator>();
            if (carriedDishAnimator != null) carriedDishAnimator.enabled = false;
            carriedDishVisual.SetActive(false);
        }
    }
    private void Start()
    {
        if (SettingsMenuController.SFXOutputGroup != null)
            pickupAudioSource.outputAudioMixerGroup = SettingsMenuController.SFXOutputGroup;
        if (GameInput.instance != null) GameInput.instance.InteractPressed += OnInteractPressed;
    }

    private void OnInteractPressed()
    {
        // Opening an interface may switch action maps. Wait until input dispatch has finished.
        interactRequested = true;
    }

    private void Update()
    {
        if (!CanInteractNow())
        {
            interactRequested = false;
            if (prompt != null) prompt.Hide();
            return;
        }

        // Supports scenes where PlayerInput's UnityEvent has not been wired.
        bool interact = interactRequested || (interactAction != null && interactAction.WasPressedThisFrame());
        interactRequested = false;
        if (interact) TryInteract();
        if (collectAction != null && collectAction.WasPressedThisFrame()) TryInteract(collecting: true);
        if (CanInteractNow()) UpdatePrompt();
        else if (prompt != null) prompt.Hide();
    }

    private void OnDisable()
    {
        interactRequested = false;
        if (playingBowlBreak) FinishBowlBreak();
        if (prompt != null) prompt.Hide();
    }
    private void OnDestroy()
    {
        if (GameInput.instance != null) GameInput.instance.InteractPressed -= OnInteractPressed;
    }

    public int BreakBowls(out int brokenCleanBowls)
    {
        brokenCleanBowls = 0;
        if (!HasDish) return 0;

        int brokenCount = UnityEngine.Random.Range(1, CarriedBowls + 1);
        if (HasCleanBowls)
        {
            cleanBowls.RemoveRange(cleanBowls.Count - brokenCount, brokenCount);
            brokenCleanBowls = brokenCount;
            PlayBowlBreak();
            return brokenCount;
        }

        int remaining = brokenCount;

        for (int i = carriedDishes.Count - 1; i >= 0 && remaining > 0; i--)
        {
            DishPickup dish = carriedDishes[i];
            int removeCount = Mathf.Min(remaining, dish.BowlCount);
            if (!dish.RemoveBowls(removeCount))
            {
                continue;
            }

            remaining -= removeCount;
            if (dish.BowlCount == 0)
            {
                carriedDishes.RemoveAt(i);
                Destroy(dish.gameObject);
            }
        }

        int actualBrokenCount = brokenCount - remaining;
        dirtyBowls -= actualBrokenCount;
        if (actualBrokenCount <= 0) return 0;

        PlayBowlBreak();
        return actualBrokenCount;
    }

    private void PlayBowlBreak()
    {
        if (carriedDishAnimator == null)
        {
            UpdateCarriedVisual();
            return;
        }

        carriedDishVisual.SetActive(true);
        carriedDishAnimator.enabled = true;
        playingBowlBreak = true;
        carriedDishAnimator.Play(BowlBreakState, 0, 0f);
        carriedDishAnimator.Update(0f);
    }

    private void LateUpdate()
    {
        if (!playingBowlBreak) return;
        AnimatorStateInfo state = carriedDishAnimator.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash != BowlBreakState || state.normalizedTime >= 1f)
            FinishBowlBreak();
    }

    private void FinishBowlBreak()
    {
        playingBowlBreak = false;
        carriedDishAnimator.enabled = false;
        carriedDishVisual.transform.localPosition = carryPosition;
        UpdateCarriedVisual();
    }
    private bool CanInteractNow() => isActiveAndEnabled && !DishWashingMode.IsOpen && !DialogueBox.IsOpen &&
        (InputModeManager.instance == null || !InputModeManager.instance.IsUIMode) &&
        (GameManager.Instance == null || GameManager.Instance.CanPlay);

    private void TryInteract(bool collecting = false)
    {
        if (!CanInteractNow() || lastInteractionFrame == Time.frameCount) return;
        FindNearest(out IInteractable interactable, collecting);
        if (interactable == null) return;
        lastInteractionFrame = Time.frameCount;
        if (collecting && interactable is Dishwasher station) station.TryCollect(this);
        else interactable.Interact(this);
    }

    public static string PromptText(bool canCollect, bool collectBlocked, bool targetIsWasher, bool targetIsShelf, bool hasTarget)
    {
        if (canCollect) return targetIsWasher ? "[F] Lấy bát sạch   [E] Rửa" : "[F] Lấy bát sạch";
        if (collectBlocked) return "Hết sức rồi, nghỉ chút mới bê được";
        if (targetIsShelf) return "[E] Giao bát sạch";
        return hasTarget ? "[E] Tương tác" : null;
    }

    private void UpdatePrompt()
    {
        Collider2D target = FindNearest(out IInteractable interaction);
        Collider2D collectTarget = FindNearest(out _, collecting: true);
        Collider2D blockedTarget = collectTarget == null && !HasDish ? FindBlockedStation() : null;
        string label = PromptText(collectTarget != null, blockedTarget != null,
            collectTarget != null && target == collectTarget, interaction is CleanDishShelf, target != null);
        if (label == null)
        {
            if (prompt != null) prompt.Hide();
            return;
        }

        Collider2D anchor = collectTarget ?? blockedTarget ?? target;
        if (prompt == null) prompt = InteractPrompt.Instance;
        if (prompt != null) prompt.Show(anchor.transform.position + promptOffset, label);
    }

    public void AddDish(DishPickup dish)
    {
        if (HasCleanBowls || !CanCarry(dish.BowlCount))
        {
            return;
        }

        carriedDishes.Add(dish);
        dirtyBowls += dish.BowlCount;
        if (pickupSound != null && pickupAudioSource != null)
            pickupAudioSource.PlayOneShot(pickupSound, 0.7f);
        UpdateCarriedVisual();
        DishPicked?.Invoke(dish);
    }

    // Returns the most recently picked-up dish, or null when empty-handed.
    public DishPickup RemoveDish()
    {
        if (!HasDirtyDishes)
        {
            return null;
        }

        DishPickup dish = carriedDishes[carriedDishes.Count - 1];
        carriedDishes.RemoveAt(carriedDishes.Count - 1);
        dirtyBowls -= dish.BowlCount;
        UpdateCarriedVisual();
        return dish;
    }

    public bool TryCarryCleanBowls(IReadOnlyList<BowlQuality> bowls)
    {
        if (HasDish || !CanCarry(bowls.Count)) return false;
        cleanBowls.AddRange(bowls);
        UpdateCarriedVisual();
        return true;
    }

    public bool TryDeliverCleanBowls()
    {
        var manager = GameManager.Instance;
        if (!HasCleanBowls || manager == null || !manager.CanPlay) return false;

        BowlQuality[] delivery = cleanBowls.ToArray();
        cleanBowls.Clear();
        if (!manager.Deliver(delivery))
        {
            cleanBowls.AddRange(delivery);
            return false;
        }

        UpdateCarriedVisual();
        return true;
    }

    private void UpdateCarriedVisual()
    {
        if (carriedDishVisual == null || playingBowlBreak) return;
        carriedDishVisual.SetActive(HasDish);
        if (!HasDish || carriedDishRenderer == null) return;

        int spriteIndex = CarriedBowls - 1;
        List<Sprite> sprites = BowlSpritesList;
        if (HasCleanBowls && cleanBowlSpritesList != null && spriteIndex < cleanBowlSpritesList.Count &&
            cleanBowlSpritesList[spriteIndex] != null)
            sprites = cleanBowlSpritesList;
        if (sprites == null || spriteIndex >= sprites.Count)
        {
            Debug.LogWarning($"No carried visual configured for {CarriedBowls} bowl(s).");
            return;
        }

        carriedDishRenderer.sprite = sprites[spriteIndex];
    }

    private Vector2 InteractionOrigin => feetCollider != null ? feetCollider.bounds.center : transform.position;

    private Collider2D FindBlockedStation()
    {
        // Reuse the nearby colliders from the collection query.
        Vector2 feet = InteractionOrigin;
        Collider2D nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (Collider2D hit in hits)
        {
            if (!(interactables[hit] is Dishwasher station) || !station.HasStackFor(this)) continue;
            float distance = (feet - hit.ClosestPoint(feet)).sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearest = hit;
            nearestDistance = distance;
        }
        return nearest;
    }

    private Collider2D FindNearest(out IInteractable nearest, bool collecting = false)
    {
        Vector2 feet = InteractionOrigin;
        Physics2D.OverlapCircle(feet, interactRadius, filter, hits);

        Collider2D nearestCollider = null;
        nearest = null;
        float nearestDistance = float.MaxValue;
        int nearestPriority = int.MaxValue;

        foreach (Collider2D hit in hits)
        {
            if (!interactables.TryGetValue(hit, out IInteractable candidate))
            {
                candidate = hit.GetComponent<IInteractable>();
                interactables[hit] = candidate;
            }

            float distance = Vector2.Distance(feet, hit.ClosestPoint(feet));
            bool available = collecting ? candidate is Dishwasher station && station.CanCollect(this) :
                candidate != null && candidate.CanInteract(this);
            // Carrying clean dishes makes the shelf the expected E target when nearby.
            // Counters and the shelf can share the same interaction radius in the restaurant.
            int priority = !collecting && HasCleanBowls && candidate is CleanDishShelf ? 0 : 1;
            if (available && (priority < nearestPriority || (priority == nearestPriority && distance < nearestDistance)))
            {
                nearestCollider = hit;
                nearest = candidate;
                nearestDistance = distance;
                nearestPriority = priority;
            }
        }

        return nearestCollider;
    }
}
