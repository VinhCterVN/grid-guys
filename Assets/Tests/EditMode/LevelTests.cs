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
    [TestCase(". B .\n n .\n. o b\n . @\n. . .", 2)]
    [TestCase("@ . .\n k .\n# l #\n n .\n. o .", 3)]     // the key is next to the guy already
    [TestCase("@ . .\n . .\n# l #\n n .\n. o k", -1)]    // the key is behind its own lock
    [TestCase(". @ .\n # .\n. n f\n o .\n. . .", 3)]     // to the friend, then around the door to the ring
    [TestCase(". n .\n o .\n# ^ #\n * .\n. @ .", 3)]     // onto the button, onto the stone that came down, to the ring
    public void CountsMoves(string map, int moves)
    {
        var level = ScriptableObject.CreateInstance<LevelConfig>();
        level.map = map;
        Assert.AreEqual(moves, LevelCheck.MinMoves(level));
    }

    [TestCase("@ . .\n . .\n# l #\n n .\n. o .")]     // a lock without a key
    [TestCase("@ K .\n . .\n. . .\n n .\n. o .")]     // nothing brings the key down
    [TestCase(". k .\n . .\n. . .\n . .\n. . .")]     // nobody to take the key
    public void ErrandsMustBePossible(string map)
    {
        var level = ScriptableObject.CreateInstance<LevelConfig>();
        level.map = map;
        Assert.Throws<System.Exception>(() => LevelCheck.MinMoves(level));
    }

    [Test]
    public void DoorMustFaceThePlayer()
    {
        var level = ScriptableObject.CreateInstance<LevelConfig>();
        level.map = ". B .\n . .\n. o b\n n @\n. . .";
        Assert.Throws<System.Exception>(() => LevelCheck.MinMoves(level));
    }
}
