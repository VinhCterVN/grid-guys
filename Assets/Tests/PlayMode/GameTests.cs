using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Plays the real Game scene with its real buttons. Only the finger is simulated.
public class GameTests
{
    static readonly Vector2 Start = new Vector2(-1, 3), Hole = new Vector2(1, 3);   // in the small maps below

    Board board;

    [UnitySetUp]
    public IEnumerator OpenHomeScreen()
    {
        yield return SceneManager.LoadSceneAsync("Game");
        yield return null;
        if (Screen("Hud")) { yield return Click("Pause"); yield return Click("Go home"); }   // left open by the test before
        board = Object.FindObjectOfType<Board>();
    }

    [UnityTest]
    public IEnumerator SinkingTheLastShapeCompletesTheLevel()
    {
        yield return PlayMap(". B .\n . .\n. . b\n . .\n. . .");
        Swipe(Start, Hole);
        yield return new WaitForSeconds(2);

        Assert.IsTrue(board.Solved);
        Assert.IsTrue(Screen("Level complete"));
        Assert.Greater(Object.FindObjectOfType<Shape>().transform.position.z, 0.4f, "the shape should be below the floor");

        yield return Click("Next");
        Assert.IsTrue(Screen("Hud"));
        Assert.IsFalse(Object.FindObjectOfType<Board>().Solved, "the next round should start clean");
    }

    [UnityTest]
    public IEnumerator WrongShapeDoesNotSink()
    {
        yield return PlayMap(". C .\n . .\n. . b\n . .\nB . c");
        Swipe(Start, Hole);
        yield return new WaitForSeconds(1);

        Assert.AreEqual(2, board.OpenHoles);
        Assert.IsTrue(board.enabled);
    }

    [UnityTest]
    public IEnumerator PausingMidDragPutsTilesBackOnCells()
    {
        yield return PlayMap(". B .\n . .\n. . b\n . .\n. . .");
        board.Press(Start);
        board.Drag(Start + Vector2.right * 0.4f);
        yield return Click("Pause");
        Assert.IsTrue(Screen("Pause menu"));
        Assert.IsFalse(board.enabled);

        yield return Click("Resume");
        yield return new WaitForSeconds(1);
        foreach (Transform tile in board.transform.Find("Tiles"))
            Assert.Less(Vector2.Distance(tile.position, Vector2Int.RoundToInt(tile.position)), 0.001f);
    }

    [UnityTest]
    public IEnumerator BoardIgnoresTouchesOutsidePlay()
    {
        Assert.IsTrue(Screen("Home"));
        Assert.IsFalse(board.enabled);
        yield return Click("Play");
        Assert.IsTrue(board.enabled);
        yield return Click("Pause");
        yield return Click("Restart");
        Assert.IsTrue(Screen("Hud"));
        yield return Click("Pause");
        yield return Click("Go home");
        Assert.IsTrue(Screen("Home"));
    }

    [UnityTest]
    public IEnumerator MenuMarkerJumpsToTheTouchedItem()
    {
        yield return Click("Play");
        yield return Click("Pause");
        Transform menu = GameObject.Find("UI/Pause menu/Safe area/Menu").transform;
        Transform marker = menu.Find("Marker");
        Assert.AreEqual(menu.Find("Resume").position.y, marker.position.y, 1);

        EventSystem.current.SetSelectedGameObject(menu.Find("Restart").gameObject);   // what a finger landing on it does
        yield return new WaitForSeconds(1);
        Assert.AreEqual(menu.Find("Restart").position.y, marker.position.y, 1);
        Assert.AreEqual(1, menu.GetComponentInParent<CanvasGroup>().alpha, 0.01f);
    }

    [UnityTest]
    public IEnumerator TitleLettersPopInOneByOne()
    {
        var title = GameObject.Find("UI/Home/Safe area/Title guys").GetComponent<TMP_Text>();
        title.gameObject.SetActive(false);
        title.gameObject.SetActive(true);
        yield return null;
        Assert.Less(Height(title, 3), 1, "the last letter should still be hidden");
        yield return new WaitForSeconds(2);
        for (int i = 0; i < 4; i++) Assert.Greater(Height(title, i), 50);
    }

    static float Height(TMP_Text text, int letter)
    {
        int first = text.textInfo.characterInfo[letter].vertexIndex;
        Vector3[] corners = text.textInfo.meshInfo[0].vertices;
        return Vector3.Distance(corners[first], corners[first + 1]);
    }

    IEnumerator PlayMap(string map)
    {
        var level = ScriptableObject.CreateInstance<LevelConfig>();
        level.map = map;
        level.props = new LevelConfig.Prop[0];
        board.Build(level);
        yield return Click("Play");
    }

    void Swipe(Vector2 from, Vector2 to)
    {
        board.Press(from);
        // Hold still at the end, so there is no flick.
        for (int i = 1; i <= 60; i++) board.Drag(Vector2.Lerp(from, to, i / 20f));
        board.Release();
    }

    static bool Screen(string name) => GameObject.Find("UI/" + name) != null;

    static IEnumerator Click(string name)
    {
        Object.FindObjectsOfType<Button>().Single(b => b.name == name).onClick.Invoke();
        yield return null;
        yield return null;
    }
}
