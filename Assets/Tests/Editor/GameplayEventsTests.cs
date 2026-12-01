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

    [Test]
    public void MixedQualityDeliveryPaysOnceAndNotifiesWithFinalTotals()
    {
        GameManager gm = CreateGameManager();
        gm.BowlsSpawned(5);
        for (int i = 0; i < 4; i++) gm.BowlWashed(true);
        Assert.That(gm.Money, Is.Zero);
        Assert.That(gm.DeliveredBowls, Is.Zero);
        Assert.That(gm.PendingDelivery, Is.EqualTo(4));
        Assert.That(gm.BowlsToWash, Is.EqualTo(1));

        int calls = 0;
        gm.BowlsDelivered += count =>
        {
            calls++;
            Assert.That(count, Is.EqualTo(4));
            Assert.That(gm.PendingDelivery, Is.Zero);
            Assert.That(gm.DeliveredBowls, Is.EqualTo(4));
            Assert.That(gm.Money, Is.EqualTo(24));
        };
        var stack = new[] { BowlQuality.Standard, BowlQuality.Perfect, BowlQuality.Standard, BowlQuality.Perfect };
        Assert.That(gm.Deliver(stack), Is.True);
        Assert.That(gm.Deliver(stack), Is.False);
        Assert.That(calls, Is.EqualTo(1));
    }

    [Test]
    public void BreakingCleanBowlsOnlyReducesPendingAndAddsToRejections()
    {
        GameManager gm = CreateGameManager();
        gm.BowlsSpawned(6);
        gm.BowlWashed(true);
        gm.BowlWashed(true);
        gm.BowlWashed(false);
        gm.BowlWashed(false);
        gm.BowlBroken(1, cleanCount: 1);
        Assert.That(gm.BowlsToWash, Is.EqualTo(2));
        Assert.That(gm.PendingDelivery, Is.EqualTo(1));
        Assert.That(gm.TotalMistakes, Is.EqualTo(3));
        Assert.That(gm.Money, Is.Zero);
        gm.BowlBroken();
        Assert.That(gm.BowlsToWash, Is.EqualTo(1));
        Assert.That(gm.PendingDelivery, Is.EqualTo(1));
        Assert.That(gm.TotalMistakes, Is.EqualTo(4));
    }

    [Test]
    public void ShiftEndKeepsUndeliveredBowlsWaiting()
    {
        GameManager gm = CreateGameManager();
        gm.BowlWashed(true);
        gm.MarkShiftEnded();
        Assert.That(gm.Deliver(new[] { BowlQuality.Perfect }), Is.False);
        Assert.That(gm.Money, Is.Zero);
        Assert.That(gm.PendingDelivery, Is.EqualTo(1));
    }

    [Test]
    public void ResetShiftScoreClearsScoreButKeepsBowlsInPlay()
    {
        GameManager gm = CreateGameManager();
        gm.BowlsSpawned(6);
        gm.BowlWashed(true);
        gm.BowlWashed(true);
        Assert.That(gm.Deliver(new[] { BowlQuality.Standard, BowlQuality.Perfect }), Is.True);
        gm.BowlWashed(true);
        gm.BowlWashed(false);
        gm.BowlBroken();
        Assert.That(gm.Money, Is.EqualTo(6));
        int changes = 0;
        gm.Changed += () =>
        {
            changes++;
            Assert.That(gm.Money, Is.Zero);
            Assert.That(gm.DeliveredBowls, Is.Zero);
            Assert.That(gm.BrokenBowls, Is.Zero);
            Assert.That(gm.RejectedBowls, Is.Zero);
            Assert.That(gm.PendingDelivery, Is.EqualTo(1));
            Assert.That(gm.BowlsToWash, Is.EqualTo(1));
        };

        gm.ResetShiftScore();
        Assert.That(changes, Is.EqualTo(1));
    }
}
