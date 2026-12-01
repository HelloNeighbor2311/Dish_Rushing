using NUnit.Framework;
using UnityEngine;

public class BowlWashTests
{
    private static readonly Vector2 PlateCenter = Vector2.one * (DirtMask.Size / 2f);

    [TestCase(0.99, WashOutcome.Rejected)]
    [TestCase(1.00, WashOutcome.Perfect)]
    [TestCase(1.10, WashOutcome.Perfect)]
    [TestCase(1.20, WashOutcome.Perfect)]
    [TestCase(1.21, WashOutcome.Standard)]
    public void FullyScrubbedBowlScoresAtRinseBoundaries(double seconds, WashOutcome expected)
    {
        var bowl = new BowlWash(DirtMask.Generate(new System.Random(17), 4));
        bowl.Scrub(PlateCenter, 128f, 255, 3f, true, true);
        bowl.Rinse(seconds);
        Assert.That(bowl.Score(0.9f), Is.EqualTo(expected));
    }

    [TestCase(0.399f, WashOutcome.Rejected)]
    [TestCase(0.4f, WashOutcome.NeedsMore)]
    [TestCase(0.899f, WashOutcome.NeedsMore)]
    [TestCase(0.9f, WashOutcome.Standard)]
    public void ScoringUsesInclusiveDirtBoundaries(float cleanRatio, WashOutcome expected)
    {
        Assert.That(BowlWash.Classify(cleanRatio, false, true, true, true, 0.9f), Is.EqualTo(expected));
    }

    [Test]
    public void DryScrubChangesDirtAndCanBeRescuedWithSoap()
    {
        var bowl = new BowlWash(DirtMask.Generate(new System.Random(17), 4));
        Assert.That(bowl.Scrub(PlateCenter, 128f, 255, 3f, true, false), Is.True);
        Assert.That(bowl.Mask.CleanRatio, Is.GreaterThan(0f).And.LessThanOrEqualTo(0.39f));
        bowl.Rinse(1.10);
        Assert.That(bowl.IsRinsed, Is.True);
        Assert.That(bowl.Score(0.9f), Is.EqualTo(WashOutcome.Rejected));

        Assert.That(bowl.Scrub(PlateCenter, 128f, 255, 3f, true, true), Is.True);
        Assert.That(bowl.IsRinsed, Is.False);
        Assert.That(bowl.Score(0.9f), Is.EqualTo(WashOutcome.Rejected));
        bowl.Rinse(1.10);
        Assert.That(bowl.Score(0.9f), Is.EqualTo(WashOutcome.Perfect));
    }

    [TestCase(1.10, 0.20, WashOutcome.Perfect)]
    [TestCase(1.21, 0.20, WashOutcome.Standard)]
    [TestCase(1.21, 1.10, WashOutcome.Perfect)]
    [TestCase(1.10, 1.30, WashOutcome.Perfect)]
    public void LaterRinseNeverDowngradesEarlierRinse(double first, double second, WashOutcome expected)
    {
        var bowl = new BowlWash(DirtMask.Generate(new System.Random(17), 4));
        bowl.Scrub(PlateCenter, 128f, 255, 3f, true, true);
        bowl.Rinse(first);
        bowl.Rinse(second);
        Assert.That(bowl.Score(0.9f), Is.EqualTo(expected));
    }

    [Test]
    public void ScrubAfterRinseStillClearsRinse()
    {
        var bowl = new BowlWash(DirtMask.Generate(new System.Random(17), 4));
        Assert.That(bowl.Scrub(PlateCenter, 20f, 255, 3f, true, true), Is.True);
        bowl.Rinse(1.10);
        Assert.That(bowl.IsPerfectRinse, Is.True);
        Assert.That(bowl.Scrub(PlateCenter, 128f, 255, 3f, true, true), Is.True);
        Assert.That(bowl.IsRinsed, Is.False);
        Assert.That(bowl.IsPerfectRinse, Is.False);
    }
}
