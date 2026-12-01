using NUnit.Framework;
using UnityEngine;

public class GameplayEventsTests
{
    private GameObject host;

    [TearDown]
    public void TearDown()
    {
        if (host != null) Object.DestroyImmediate(host);
    }

    private GameManager CreateGameManager()
    {
        host = new GameObject("GameManagerTest");
        return host.AddComponent<GameManager>();
    }

    [Test]
    public void BowlWashed_RaisesEventWithCleanFlag()
    {
        GameManager gm = CreateGameManager();
        bool? got = null;
        gm.BowlWashedEvent += clean => got = clean;

        gm.BowlWashed(true);
        Assert.AreEqual(true, got);
        gm.BowlWashed(false);
        Assert.AreEqual(false, got);
    }

    [Test]
    public void ShelfDelivery_PaysOnceForAnEntireStackIncludingPerfectBowls()
    {
        var gm = CreateGameManager();
        gm.BowlsSpawned(4);
        for (int i = 0; i < 4; i++) gm.BowlWashed(true);
        Assert.AreEqual(4, gm.WaitingForDelivery);
        Assert.AreEqual(0, gm.Delivered);
        Assert.AreEqual(0, gm.Money);

        int trips = 0;
        gm.DeliveryCompleted += () => trips++;
        gm.DeliverBowls(4, 2);
        gm.DeliverBowls(4, 2);
        Assert.AreEqual(1, trips);
        Assert.AreEqual(4, gm.Delivered);
        Assert.AreEqual(24, gm.Money);
        Assert.AreEqual(0, gm.WaitingForDelivery);
    }

    [Test]
    public void CleanBowlBreakingInTransit_DoesNotConsumeAnotherDirtyBowl()
    {
        var gm = CreateGameManager();
        gm.BowlsSpawned(3);
        gm.BowlWashed(true);
        gm.BowlWashed(true);
        gm.BowlBroken(1, alreadyWashed: true);
        Assert.AreEqual(1, gm.BowlsToWash);
        Assert.AreEqual(1, gm.WaitingForDelivery);
        Assert.AreEqual(1, gm.Losses);
        Assert.AreEqual(0, gm.Delivered);
        gm.DeliverBowls(1, 0);
        Assert.AreEqual(1, gm.Delivered);
        Assert.AreEqual(5, gm.Money);
    }

    [Test]
    public void BowlBroken_RaisesEventWithCount_AndSkipsZero()
    {
        GameManager gm = CreateGameManager();
        int calls = 0, last = 0;
        gm.BowlBrokenEvent += count => { calls++; last = count; };

        gm.BowlBroken(0);
        gm.BowlBroken(3);

        Assert.AreEqual(1, calls);
        Assert.AreEqual(3, last);
    }
}
