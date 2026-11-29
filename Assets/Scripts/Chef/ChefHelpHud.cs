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

    private void Update()
    {
        bool visible = chef != null && chef.ShowHud;
        slot.gameObject.SetActive(visible);
        if (!visible) return;

        slot.interactable = chef.CanUseDrink && !DialogueBox.IsOpen && !IntroPlayer.IsPlaying;
        if (slot.interactable && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            UseDrink();
        int drinks = chef.Drinks;
        if (drinks == displayedDrinks) return;
        displayedDrinks = drinks;
        icon.enabled = drinks > 0 && icon.sprite != null;
        quantity.text = drinks > 1 || (drinks == 1 && !icon.enabled) ? drinks.ToString() : string.Empty;
    }

    public void UseDrink()
    {
        chef.TryUseDrink();
    }
}
