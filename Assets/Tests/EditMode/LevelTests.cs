using NUnit.Framework;
using UnityEngine;

public class LevelTests
{
    [Test]
    public void SlidingRulesHold() => SlidePath.SelfCheck();

    [Test]
    public void EveryLevelCanBeSolved() => LevelCheck.CheckAll();

    [TestCase(". B .\n . .\n. . b\n . .\n. . .", 1)]
    [TestCase(". B .\n # #\n# # #\n # #\n. . b", -1)]
    public void CountsMoves(string map, int moves)
    {
        var level = ScriptableObject.CreateInstance<LevelConfig>();
        level.map = map;
        Assert.AreEqual(moves, LevelCheck.MinMoves(level));
    }
}
