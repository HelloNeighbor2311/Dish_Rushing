using NUnit.Framework;
using UnityEngine;

public class BowlWashTests
{
    private static BowlWash MakeBowl() => new BowlWash(DirtMask.Generate(new System.Random(41), 4));

    [TestCase(0.99f, WashResult.Rejected)]
    [TestCase(1f, WashResult.Perfect)]
    [TestCase(1.2f, WashResult.Perfect)]
    [TestCase(1.21f, WashResult.Clean)]
    public void FullyScrubbedBowl_UsesRinseReleaseTime(float seconds, WashResult expected)
    {
        var bowl = MakeBowl();
        bowl.ApplySoap();
        bowl.Mask.BeginStroke(new Vector2(64, 64), 128, 255);
        bowl.FinishRinse(seconds);
        Assert.AreEqual(expected, bowl.Grade(0.9f));
    }

    [Test]
    public void WaterAloneCannotPass_AndScrubbingRequiresAnotherRinse()
    {
        var bowl = MakeBowl();
        bowl.Mask.BeginStroke(new Vector2(64, 64), 128, 255);
        bowl.FinishRinse(1.1f);
        Assert.AreEqual(WashResult.Rejected, bowl.Grade(0.9f));
        bowl.ApplySoap();
        bowl.FinishRinse(1.1f);
        bowl.Scrubbed();
        Assert.AreEqual(WashResult.Rejected, bowl.Grade(0.9f));
    }

    [Test]
    public void DrySpongeCanScrubButLeavesGreaseUntilSoapIsUsed()
    {
        var host = new GameObject("Dry sponge test");
        try
        {
            var station = host.AddComponent<Dishwasher>();
            typeof(Dishwasher).GetProperty(nameof(Dishwasher.DirtyBowls)).SetValue(station, 1);
            var bowl = station.CurrentWash;
            var center = Vector2.one * (DirtMask.Size / 2f);
            Assert.IsTrue(station.StartScrubbing());
            Assert.IsFalse(bowl.Soaped);
            Assert.IsTrue(bowl.Mask.BeginStroke(center, DirtMask.Size, 255, bowl.ScrubDirtFloor));
            bowl.Mask.ContinueStroke(center + Vector2.right * 10, DirtMask.Size, 255, 3f, bowl.ScrubDirtFloor);
            Assert.That(bowl.Mask.CleanRatio, Is.GreaterThan(0f).And.LessThan(0.4f));
            bowl.FinishRinse(1.1f);
            Assert.AreEqual(WashResult.Rejected, bowl.Grade(0.9f));

            station.PumpSoap();
            Assert.IsTrue(station.StartScrubbing());
            Assert.AreEqual(1, station.SoapLeft);
            bowl.Mask.BeginStroke(center, DirtMask.Size, 255, bowl.ScrubDirtFloor);
            bowl.FinishRinse(1.1f);
            Assert.AreEqual(WashResult.Perfect, bowl.Grade(0.9f));
        }
        finally
        {
            Object.DestroyImmediate(host);
        }
    }

    [Test]
    public void PartlyCleanBowlCanBeReworked()
    {
        var bowl = MakeBowl();
        bowl.ApplySoap();
        while (bowl.Mask.CleanRatio < 0.5f)
            bowl.Mask.BeginStroke(new Vector2(64, 64), 128, 1);
        bowl.FinishRinse(1.1f);
        Assert.AreEqual(WashResult.NeedsWork, bowl.Grade(0.9f));
        bowl.Mask.BeginStroke(new Vector2(64, 64), 128, 255);
        bowl.Scrubbed();
        bowl.FinishRinse(1.4f);
        Assert.AreEqual(WashResult.Clean, bowl.Grade(0.9f));
    }
}
