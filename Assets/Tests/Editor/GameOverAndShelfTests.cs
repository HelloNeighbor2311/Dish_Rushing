using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class GameOverAndShelfTests
{
    [Test]
    public void CleanDishShelf_SortingOrder_PlacesChefInFrontWhenChefIsLower()
    {
        // Clean Dish Shelf bottom Y ~4.56 (center 4.86 - half-height 0.30); Chef feet Y = 3.60 (4.5 - 0.9)
        int shelfOrder = CleanDishShelf.CalculateSortingOrder(4.56f);
        int chefOrder = CleanDishShelf.CalculateSortingOrder(3.60f);

        Assert.Less(shelfOrder, chefOrder);
    }

    [Test]
    public void GameOverUI_Prefab_LoadsAndSwitchesWinLossStatesCorrectly()
    {
        GameOverView prefab = Resources.Load<GameOverView>("GameOverUI");
        Assert.IsNotNull(prefab, "Resources/GameOverUI.prefab should exist. Run Tools/Dish Rushing/Build GameOverUI Prefab if missing.");

        GameOverView instance = Object.Instantiate(prefab);
        try
        {
            var so = new SerializedObject(instance);
            var titleImage = so.FindProperty("titleImage").objectReferenceValue as Image;
            var winSprite = so.FindProperty("winTitleSprite").objectReferenceValue as Sprite;
            var loseSprite = so.FindProperty("loseTitleSprite").objectReferenceValue as Sprite;
            var reasonText = so.FindProperty("reasonText").objectReferenceValue as TMP_Text;
            var deliveredText = so.FindProperty("deliveredValueText").objectReferenceValue as TMP_Text;
            var pendingText = so.FindProperty("pendingValueText").objectReferenceValue as TMP_Text;
            var mistakesText = so.FindProperty("mistakesValueText").objectReferenceValue as TMP_Text;
            var moneyText = so.FindProperty("moneyValueText").objectReferenceValue as TMP_Text;
            var retryButton = so.FindProperty("retryButton").objectReferenceValue as Button;
            var nextLevelButton = so.FindProperty("nextLevelButton").objectReferenceValue as Button;
            var mainMenuButton = so.FindProperty("mainMenuButton").objectReferenceValue as Button;
            var noticeText = so.FindProperty("nextLevelNotice").objectReferenceValue as TMP_Text;
            var rankText = so.FindProperty("rankText").objectReferenceValue as TMP_Text;

            Assert.IsNotNull(titleImage);
            Assert.IsNotNull(winSprite);
            Assert.IsNotNull(loseSprite);
            Assert.IsNotNull(reasonText);
            Assert.IsNotNull(deliveredText);
            Assert.IsNotNull(pendingText);
            Assert.IsNotNull(mistakesText);
            Assert.IsNotNull(moneyText);
            Assert.IsNotNull(retryButton);
            Assert.IsNotNull(nextLevelButton);
            Assert.IsNotNull(mainMenuButton);
            Assert.IsNotNull(noticeText);
            Assert.IsNotNull(rankText);

            instance.ShowResult(true, string.Empty, "10/10", "0", "1/3 (hỏng 1, vỡ 0)", "50");
            Assert.AreEqual(winSprite, titleImage.sprite);
            Assert.IsFalse(reasonText.gameObject.activeSelf);
            Assert.IsTrue(nextLevelButton.gameObject.activeSelf);
            Assert.IsFalse(rankText.gameObject.activeSelf);
            Assert.AreEqual("10/10", deliveredText.text);
            Assert.AreEqual("50", moneyText.text);

            instance.ShowResult(true, string.Empty, "18 bát", "0", "1/5 (hỏng 1, vỡ 0)", "135", false, "★ 2/3  |  Kỷ lục: 135 xu");
            Assert.IsFalse(nextLevelButton.gameObject.activeSelf);
            Assert.IsTrue(rankText.gameObject.activeSelf);
            Assert.AreEqual("★ 2/3  |  Kỷ lục: 135 xu", rankText.text);

            instance.ShowNextLevelNotice();
            Assert.IsTrue(noticeText.gameObject.activeSelf);

            instance.ShowResult(false, "Hết giờ trước khi giao đủ bát.", "4/10", "1", "2/3 (hỏng 1, vỡ 1)", "20");
            Assert.AreEqual(loseSprite, titleImage.sprite);
            Assert.IsTrue(reasonText.gameObject.activeSelf);
            Assert.AreEqual("Hết giờ trước khi giao đủ bát.", reasonText.text);
            Assert.IsFalse(nextLevelButton.gameObject.activeSelf);
            Assert.IsFalse(noticeText.gameObject.activeSelf);
        }
        finally
        {
            Object.DestroyImmediate(instance.gameObject);
        }
    }
}
