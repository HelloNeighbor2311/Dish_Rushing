using UnityEngine;

public sealed class DishShelf : MonoBehaviour, IInteractable
{
    public bool CanInteract(PlayerInteractor player) =>
        player != null && player.CleanBowls > 0 && Time.timeScale > 0f;

    public void Interact(PlayerInteractor player)
    {
        if (CanInteract(player)) player.DeliverCleanStack();
    }
}
