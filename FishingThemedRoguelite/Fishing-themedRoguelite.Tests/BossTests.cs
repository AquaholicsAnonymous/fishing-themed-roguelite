using FishingThemedRoguelite.Entities;
using Xunit;

namespace Fishing_themedRoguelite.Tests;

public class BossTests
{
    [Fact]
    public void CalculateDefeatReward_ReturnsFiveCatchesOnlyOnTheDefeatingHit()
    {
        const int catchReward = 5;

        Assert.Null(Boss.CalculateDefeatReward(2, 1, catchReward));
        Assert.Equal<int?>(5, Boss.CalculateDefeatReward(1, 0, catchReward));
        Assert.Null(Boss.CalculateDefeatReward(0, 0, catchReward));
    }
}