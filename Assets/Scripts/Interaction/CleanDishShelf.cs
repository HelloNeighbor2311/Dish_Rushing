using UnityEngine;

/// <summary>Accepts the complete clean stack and pays for the bowls that reach the shelf.</summary>
public sealed class CleanDishShelf : MonoBehaviour, IInteractable
{
    private void Awake() => UpdateSortingOrder();

    private void OnValidate() => UpdateSortingOrder();

    public static int CalculateSortingOrder(float bottomY) =>
        Mathf.Clamp(Mathf.RoundToInt(-bottomY * 100f), short.MinValue, short.MaxValue);

    private void UpdateSortingOrder()
    {
        if (!TryGetComponent<SpriteRenderer>(out var spriteRenderer)) return;
        float bottomY = TryGetComponent<Collider2D>(out var col) ? col.bounds.min.y : transform.position.y;
        spriteRenderer.sortingOrder = CalculateSortingOrder(bottomY);
    }

    public bool CanInteract(PlayerInteractor player) => player != null && player.HasCleanBowls &&
        GameManager.Instance != null && GameManager.Instance.CanPlay;

    public void Interact(PlayerInteractor player)
    {
        if (CanInteract(player)) player.TryDeliverCleanBowls();
    }
}
