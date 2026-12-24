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
    public IEnumerator GuyLeavesThroughTheDoorOnceTheShapesHaveSunk()
    {
        yield return PlayMap(". B .\n n .\n. o b\n . @\n. . .");
        Assert.IsNull(Object.FindObjectOfType<Guy>(), "nobody there before the shapes have sunk");
        Swipe(Start, Hole);
        yield return new WaitForSeconds(3);

        var guy = Object.FindObjectOfType<Guy>();
        Assert.IsNotNull(guy);
        Assert.IsNotNull(Object.FindObjectOfType<Exit>());
        Assert.IsFalse(board.Solved);
        Assert.IsTrue(Screen("Hud"), "the player still has to bring the guy to the ring");

        Swipe(new Vector2(1, 2), new Vector2(0, 2));
        yield return new WaitForSeconds(1);
        Assert.IsFalse(Screen("Hud"), "no pause button while the guy walks out");
        Assert.IsFalse(Screen("Level complete"));
        yield return new WaitForSeconds(4);
        Assert.IsFalse(guy.gameObject.activeSelf);
        Assert.IsTrue(board.Solved);
        Assert.IsTrue(Screen("Level complete"));
        Assert.IsFalse(Screen("Fade"), "the fade should be over");
    }

    [UnityTest]
    public IEnumerator KeyOpensTheLockOnlyForAGuyWhoStandsNextToThem()
    {
        yield return PlayMap(". . k\n @ .\n# l #\n n .\n. o .");
        Vector2 guy = Cell<Guy>(), key = Cell<Key>(), shut = Cell<Lock>();
        Assert.IsFalse(Object.FindObjectOfType<Key>().Near);
        board.Tap(key);
        Assert.AreEqual(0, board.Keys, "too far away");
        board.Tap(shut);
        yield return null;
        Assert.IsNotNull(Object.FindObjectOfType<Lock>(), "no key yet");

        yield return Slide(guy, guy + Vector2.up);
        yield return Slide(Cell<Guy>(), Cell<Guy>() + Vector2.right);
        Assert.IsTrue(Object.FindObjectOfType<Key>().Near, "the pin should be up");
        board.Tap(Cell<Key>());
        Assert.AreEqual(1, board.Keys);
        yield return new WaitForSeconds(1);
        Assert.IsNull(Object.FindObjectOfType<Key>());
        Assert.IsTrue(KeyOnScreen, "the key should show on the screen");

        Assert.IsTrue(Object.FindObjectOfType<Lock>().Near);
        board.Tap(PinOf(Object.FindObjectOfType<Lock>()));   // the pin works as well as the thing below it
        Assert.AreEqual(0, board.Keys);
        yield return new WaitForSeconds(2);
        Assert.IsNull(Object.FindObjectOfType<Lock>());
        Assert.IsFalse(KeyOnScreen);
        Assert.IsTrue(TileAt(shut), "the lock should have left a tile");
    }

    [UnityTest]
    public IEnumerator ExitWaitsForTheSadFriend()
    {
        yield return PlayMap(". @ .\n # .\n. n f\n o .\n. . .");
        var friend = Object.FindObjectOfType<Friend>();
        Assert.IsTrue(friend.Sad);
        Assert.IsNull(Object.FindObjectOfType<Exit>());
        Assert.IsNotNull(Object.FindObjectOfType<Guy>(), "with something to do the guy is there from the start");

        yield return Slide(Cell<Guy>(), Cell<Guy>() + Vector2.right);
        Assert.IsTrue(friend.Near);
        board.Tap(Cell<Friend>());
        yield return new WaitForSeconds(2.5f);
        Assert.IsFalse(friend.Sad);
        Assert.IsNotNull(Object.FindObjectOfType<Exit>());
        Assert.IsFalse(board.Solved);
    }

    [UnityTest]
    public IEnumerator ButtonBringsDownWhatHangs()
    {
        yield return PlayMap(". n .\n o .\n# K #\n . *\n. @ .");
        Vector2 hung = Cell<Perch>(), button = Cell<FloorButton>();
        board.Tap(hung);
        Assert.AreEqual(0, board.Keys, "out of reach");
        Assert.IsFalse(TileAt(hung));

        yield return Slide(Cell<Guy>(), button);
        Assert.IsTrue(Object.FindObjectOfType<FloorButton>().Pressed);
        yield return new WaitForSeconds(2);
        Assert.IsNull(Object.FindObjectOfType<Perch>());
        Assert.IsTrue(TileAt(hung), "the key should stand on a tile now");
        Assert.AreEqual(hung, Cell<Key>());
        Assert.AreEqual(0, Object.FindObjectOfType<Key>().transform.position.z, 0.001f);
        Assert.IsTrue(Object.FindObjectOfType<Key>().Near);
    }

    static bool KeyOnScreen => GameObject.Find("UI/Hud/Safe area/Keys").transform.GetChild(0).gameObject.activeInHierarchy;

    static Vector2 Cell<T>() where T : Component => (Vector2)Object.FindObjectOfType<T>().transform.position;

    bool TileAt(Vector2 cell) => board.transform.Find("Tiles").Cast<Transform>().Any(t => Vector2.Distance(t.position, cell) < 0.01f);

    // Where the finger meets the floor when it touches the pin on the screen.
    static Vector2 PinOf(Interactable thing)
    {
        Vector3 pin = thing.transform.Find("Pin").position;
        Ray ray = Camera.main.ScreenPointToRay(Camera.main.WorldToScreenPoint(pin));
        return ray.GetPoint(-ray.origin.z / ray.direction.z);
    }

    IEnumerator Slide(Vector2 from, Vector2 to)
    {
        Swipe(from, to);
        yield return new WaitForSeconds(0.8f);
    }

    [UnityTest]
    public IEnumerator TilesAreRoundOnlyBetweenCells()
    {
        yield return PlayMap(". B .\n . .\n. . b\n . .\n. . .");
        Transform tile = board.transform.Find("Tiles").Cast<Transform>().Single(t => (Vector2)t.position == Start);
        board.Press(Start);
        for (int i = 1; i <= 10; i++) board.Drag(Start + Vector2.right * i / 20f);
        Assert.Greater(Look(tile).x, 0.9f);
        Assert.AreEqual(1, Look(tile).y);
        Assert.IsTrue(board.transform.Find("Tile outline").gameObject.activeSelf, "the held tile should be marked");

        board.Release();
        yield return new WaitForSeconds(1);
        Assert.AreEqual(Vector4.zero, Look(tile));
        Assert.IsFalse(board.transform.Find("Tile outline").gameObject.activeSelf);
    }

    static Vector4 Look(Transform tile)
    {
        var look = new MaterialPropertyBlock();
        tile.GetComponent<Renderer>().GetPropertyBlock(look);
        return look.GetVector("_Slide");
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
