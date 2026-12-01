using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InteractPromptTests
{
    [TestCase(true,  false, true,  false, true,  "[F] Lấy bát sạch   [E] Rửa")]
    [TestCase(true,  false, false, false, false, "[F] Lấy bát sạch")]
    [TestCase(false, true,  true,  false, true,  "Hết sức rồi, nghỉ chút mới bê được")]
    [TestCase(false, false, false, true,  true,  "[E] Giao bát sạch")]
    [TestCase(false, false, true,  false, true,  "[E] Tương tác")]
    [TestCase(false, false, false, false, false, null)]
    public void PromptTextFollowsPriority(bool canCollect, bool blocked, bool washer, bool shelf, bool target, string expected)
    {
        Assert.That(PlayerInteractor.PromptText(canCollect, blocked, washer, shelf, target), Is.EqualTo(expected));
    }

    [Test]
    public void PromptPrefabUsesTheGameCanvasAndDoesNotInterceptClicks()
    {
        var prompt = Resources.Load<InteractPrompt>("InteractPromptUI");
        Assert.That(prompt, Is.Not.Null);
        Assert.That(prompt.GetComponent<Canvas>().sortingOrder, Is.EqualTo(5));
        var background = prompt.GetComponentInChildren<Image>(true);
        Assert.That(background.sprite.border, Is.Not.EqualTo(Vector4.zero));
        Assert.That(background.raycastTarget, Is.False);
        Assert.That(prompt.GetComponentInChildren<TMP_Text>(true).raycastTarget, Is.False);
    }
}
