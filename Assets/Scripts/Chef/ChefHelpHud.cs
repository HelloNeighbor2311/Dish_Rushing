using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Persistent collected-drink slot, also reachable while washing.</summary>
public sealed class ChefHelpHud : MonoBehaviour
{
    [SerializeField] private ChefNpc chef;
    [SerializeField] private Button slot;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text quantity;
    private int displayedDrinks = -1;

    private void Awake()
    {
        if (slot == null) slot = GetComponentInChildren<Button>(true);
        if (slot != null)
        {
            if (icon == null) icon = slot.GetComponentsInChildren<Image>(true)
                .FirstOrDefault(image => image != slot.targetGraphic);
            if (quantity == null) quantity = slot.GetComponentInChildren<TMP_Text>(true);
            bool alreadyBound = Enumerable.Range(0, slot.onClick.GetPersistentEventCount()).Any(i =>
                slot.onClick.GetPersistentTarget(i) == this && slot.onClick.GetPersistentMethodName(i) == nameof(UseDrink));
            if (!alreadyBound) slot.onClick.AddListener(UseDrink);
        }
    }

    private void Update()
    {
        if (slot == null) return;
        bool visible = chef != null && chef.ShowHud;
        slot.gameObject.SetActive(visible);
        if (!visible) return;

        slot.interactable = chef.CanUseDrink && !DialogueBox.IsOpen && !IntroPlayer.IsPlaying;
        if (slot.interactable && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            UseDrink();
        int drinks = chef.Drinks;
        if (drinks == displayedDrinks) return;
        displayedDrinks = drinks;
        if (icon != null) icon.enabled = drinks > 0 && icon.sprite != null;
        if (quantity != null)
            quantity.text = drinks > 1 || (drinks == 1 && (icon == null || !icon.enabled))
                ? drinks.ToString() : string.Empty;
    }

    public void UseDrink()
    {
        if (chef != null) chef.TryUseDrink();
    }
}
