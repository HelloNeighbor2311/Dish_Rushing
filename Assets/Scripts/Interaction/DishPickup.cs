using System;
using UnityEngine;

public class DishPickup : MonoBehaviour, IInteractable
{
    [SerializeField] private int bowlCount = 1;

    public event Action<DishPickup> PickedUp;

    public int BowlCount => bowlCount;
    public Sprite Sprite => GetComponent<SpriteRenderer>().sprite;
    public bool RemoveBowls(int count)
    {
        if (count <= 0 || count > bowlCount) return false;
        bowlCount -= count;
        return true;
    }

    // Called by BowlSpawn right after Instantiate.
    public void Setup(BowlSO bowl)
    {
        Setup(bowl, bowl.bowlCount);
    }

    public void Setup(BowlSO bowl, int count)
    {
        bowlCount = Mathf.Max(1, count);
        GetComponent<SpriteRenderer>().sprite = bowl.sprite;
        if (GameManager.Instance != null) GameManager.Instance.BowlsSpawned(bowlCount);
    }

    public bool CanInteract(PlayerInteractor player)
    {
        return !player.HasCleanBowls && player.CanCarry(bowlCount);
    }

    public void Interact(PlayerInteractor player)
    {
        if (!CanInteract(player)) return;
        transform.SetParent(null, true);
        PickedUp?.Invoke(this);
        player.AddDish(this);
        // SetActive rather than Destroy: the collider must disappear this frame so the dish can't be taken twice.
        gameObject.SetActive(false);
    }
}
