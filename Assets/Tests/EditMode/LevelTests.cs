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
    [TestCase("# # # # # #\n # # # # #\n@ # # # # #\n s n # # .\n# o # # . #\n # # # . #\n# # # . p #", 2)] // wind the empty lane three cells, then slide across the stone
    [TestCase("@ . n .\n . o #\ns # . .\n P . .\n. . . #", 2)] // wind down two cells, then the raised stone bends the next lane to the ring
    [TestCase("@ . n .\n . o #\ns # . .\n p . .\n. . . #", 1)] // the stone starts raised, so the bent lane is ready in one slide
    [TestCase("# # # # # #\n # # # # #\n@ # # # # #\n g n # # #\n# o # # # #\n # # # * #\n# # # & # #", 2)] // ghost holds the button, then the guy slides through the gate
    [TestCase("# # # # # #\n # # # # #\n@ # # # # #\n g n # # #\n# o # # # #\n # # # * #\n# # # . # #", -1)] // the guy cannot reach the button or pass the gate
    [TestCase("# # . .\n @ l n\n. . o .\n . g k\n* . # &", 4)] // the guy presses the button, two slides hand it to the ghost, then the guy crosses the gate
    [TestCase("# # # # # #\n # # # # #\n# # # # # #\n # S # # .\n# @ # # . #\n # l n . #\n# # o . p #", 2)] // wind up to reach the key, then open the lock and slide to the ring
    [TestCase("# # . & #\n # @ k #\nn l # # #\n o # # ^\n# # # * #", 2)] // the ghost rides past the key, which slides to the guy before he opens the lock and goes to the ring
    public void CountsMoves(string map, int moves)
    {
        var level = ScriptableObject.CreateInstance<LevelConfig>();
        level.map = map;
        Assert.AreEqual(moves, LevelCheck.MinMoves(level));
    }

    [TestCase("@ . .\n . .\n# l #\n n .\n. o .")]     // a lock without a key
    [TestCase("@ K .\n . .\n. . .\n n .\n. o .")]     // nothing brings the key down
    [TestCase(". k .\n . .\n. . .\n . .\n. . .")]     // nobody to take the key
    [TestCase(". n .\n o .\n@ P .")]     // pinwheel without a stone
    [TestCase(". n .\n o .\n@ s k")]     // stone without a pinwheel
    [TestCase(". n .\n o .\n@ g .")]     // gate without a button
    [TestCase(". n .\n o .\n@ & .")]     // ghost without a button
    [TestCase("& n g\n o *\n@ & .")]     // two ghosts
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
