using System.Collections;
using System.Linq;
using System.Reflection;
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
    const string FriendMap = ". @ .\n # .\n. n f\n o .\n. . .";
    static readonly string[] OutfitKeys = { "Outfit face", "Outfit shirt", "Outfit legs" };
    static readonly string[] IntKeys = new[] { "Level" }.Concat(OutfitKeys).ToArray();
    static readonly string[] FloatKeys = { "Music volume", "Sound volume" };

    Board board;
    int?[] savedInts;
    float?[] savedFloats;

    [UnitySetUp]
    public IEnumerator OpenHomeScreen()
    {
        savedInts = SaveAndClear<int>(IntKeys, PlayerPrefs.GetInt);
        savedFloats = SaveAndClear<float>(FloatKeys, PlayerPrefs.GetFloat);

        yield return SceneManager.LoadSceneAsync("Game");
        yield return null;
        if (Screen("Hud"))
        {
            yield return Click("Pause");
            yield return Click("Go home");
            PlayerPrefs.DeleteKey("Level");   // Go home saves the level it loads.
        }
        PlayerPrefs.Save();
        board = Object.FindObjectOfType<Board>();
    }

    [UnityTearDown]
    public IEnumerator RestorePreferences()
    {
        Restore(IntKeys, savedInts, PlayerPrefs.SetInt);
        Restore(FloatKeys, savedFloats, PlayerPrefs.SetFloat);
        PlayerPrefs.Save();

        foreach (var sounds in Object.FindObjectsOfType<Sounds>()) Object.Destroy(sounds.gameObject);
        yield return null;
    }

    static T?[] SaveAndClear<T>(string[] keys, System.Func<string, T> read) where T : struct
    {
        var saved = new T?[keys.Length];
        for (int i = 0; i < keys.Length; i++)
        {
            if (PlayerPrefs.HasKey(keys[i])) saved[i] = read(keys[i]);
            PlayerPrefs.DeleteKey(keys[i]);
        }
        return saved;
    }

    static void Restore<T>(string[] keys, T?[] saved, System.Action<string, T> write) where T : struct
    {
        for (int i = 0; i < keys.Length; i++)
        {
            if (saved[i].HasValue) write(keys[i], saved[i].Value);
            else PlayerPrefs.DeleteKey(keys[i]);
        }
    }

    [UnityTest]
    public IEnumerator WinningIsRememberedAfterTheAppCloses()
    {
        Assert.AreEqual("Level 1", board.View.Level.name);
        yield return PlayMap(". B .\n . .\n. . b\n . .\n. . .");
        Swipe(Start, Hole);
        yield return new WaitForSeconds(2);
        Assert.IsTrue(Screen("Level complete"));

        yield return SceneManager.LoadSceneAsync("Game");
        yield return null;
        Assert.AreEqual(1, PlayerPrefs.GetInt("Level", -1));
        Assert.AreEqual("Level 2", Object.FindObjectOfType<Board>().View.Level.name);
    }

    [UnityTest]
    public IEnumerator SavedLevelBeyondTheLastOneIsClamped()
    {
        PlayerPrefs.SetInt("Level", 999);
        yield return SceneManager.LoadSceneAsync("Game");
        yield return null;

        Assert.IsTrue(Screen("Home"));
        Assert.AreEqual("Level 13", Object.FindObjectOfType<Board>().View.Level.name);
    }

    [UnityTest]
    public IEnumerator ResetAsksTwiceThenGoesBackToTheFirstLevel()
    {
        PlayerPrefs.SetInt("Level", 1);
        Sounds.MusicVolume = 0.35f;
        Sounds.EffectsVolume = 0.75f;
        yield return SceneManager.LoadSceneAsync("Game");
        yield return null;
        Assert.AreEqual("Level 2", Object.FindObjectOfType<Board>().View.Level.name);

        yield return Click("Settings");
        yield return Click("Reset progress");
        Assert.AreEqual("Tap again to reset", ResetLabel.text);
        Assert.AreEqual(1, PlayerPrefs.GetInt("Level", -1));
        yield return Click("Back");
        yield return Click("Settings");
        Assert.AreEqual("Reset progress", ResetLabel.text);
        yield return Click("Reset progress");
        Assert.AreEqual("Tap again to reset", ResetLabel.text);
        Assert.AreEqual(1, PlayerPrefs.GetInt("Level", -1));

        yield return Click("Reset progress");
        Assert.IsFalse(PlayerPrefs.HasKey("Level"));
        Assert.IsTrue(Screen("Home"));
        Assert.AreEqual("Level 1", Object.FindObjectOfType<Board>().View.Level.name);
        Assert.AreEqual(0.35f, PlayerPrefs.GetFloat("Music volume"), 0.001f);
        Assert.AreEqual(0.75f, PlayerPrefs.GetFloat("Sound volume"), 0.001f);
    }

    [UnityTest]
    public IEnumerator SettingsReturnToWhereTheyWereOpened()
    {
        yield return Click("Settings");
        Assert.IsTrue(Screen("Settings"));
        Assert.IsFalse(board.enabled);
        yield return Click("Back");
        Assert.IsTrue(Screen("Home"));

        yield return Click("Play");
        yield return Click("Pause");
        yield return Click("Settings");
        Assert.IsTrue(Screen("Settings"));
        Assert.IsFalse(board.enabled);
        yield return Click("Back");
        Assert.IsTrue(Screen("Pause menu"));
        Assert.IsFalse(board.enabled);
        yield return Click("Resume");
        Assert.IsTrue(Screen("Hud"));
        Assert.IsTrue(board.enabled);
    }

    [UnityTest]
    public IEnumerator OutfitIsWornInTheLevelAndKept()
    {
        yield return Click("Outfit");
        yield return Click("Face next");
        yield return Click("Shirt next");
        yield return Click("Shirt next");
        yield return Click("Legs previous");
        yield return Click("Continue");
        yield return SceneManager.LoadSceneAsync("Game");
        yield return null;

        board = Object.FindObjectOfType<Board>();
        yield return PlayMap(FriendMap);
        var groups = OutfitGroups(Object.FindObjectOfType<Guy>());
        AssertOutfit(groups, 1, 2, groups[2].childCount - 1, groups[3].childCount - 1);
    }

    static readonly int[] HiddenAndVisible = { 0, 1 };   // in the first level the guy only appears later

    [UnityTest]
    public IEnumerator GuyAlreadyOnTheBoardChangesToo([ValueSource(nameof(HiddenAndVisible))] int level)
    {
        PlayerPrefs.SetInt("Level", level);   // the board is built before Home shows
        yield return SceneManager.LoadSceneAsync("Game");
        yield return null;
        yield return Click("Outfit");
        yield return Click("Face next");
        yield return Click("Shirt previous");
        yield return Click("Legs next");
        yield return Click("Continue");
        yield return Click("Play");
        var guy = Object.FindObjectOfType<Board>().GetComponentInChildren<Guy>(true);
        Assert.AreEqual(level == 1, guy.gameObject.activeSelf);
        AssertOutfit(OutfitGroups(guy), 1, 4, 1, 1);
    }

    [UnityTest]
    public IEnumerator OutfitArrowsWrapAround()
    {
        yield return Click("Outfit");
        var groups = OutfitGroups(PreviewGuy());
        string[] parts = { "Face", "Shirt", "Legs" };
        var choices = new int[parts.Length];
        AssertOutfit(groups, 0, 0, 0, 0);
        for (int part = 0; part < parts.Length; part++)
        {
            int count = groups[part].childCount;
            for (int i = 1; i <= count; i++)
            {
                yield return Click(parts[part] + " next");
                choices[part] = i % count;
                AssertOutfit(groups, choices[0], choices[1], choices[2], choices[2]);
            }

            yield return Click(parts[part] + " previous");
            choices[part] = count - 1;
            AssertOutfit(groups, choices[0], choices[1], choices[2], choices[2]);
        }
    }

    [UnityTest]
    public IEnumerator OutfitScreenReturnsHome()
    {
        yield return Click("Outfit");
        Assert.IsTrue(Screen("Outfit"));
        Assert.IsFalse(Screen("Home"));
        Assert.IsFalse(board.enabled);
        var stage = GameObject.Find("Outfit stage");
        Assert.IsNotNull(stage);
        Assert.IsTrue(stage.activeInHierarchy);
        var guy = PreviewGuy();
        Assert.AreEqual(Vector3.one, guy.transform.localScale);

        yield return Click("Face next");
        bool bounced = false;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime)
        {
            bounced |= guy.transform.localScale != Vector3.one;
            yield return null;
        }
        Assert.IsTrue(bounced);
        Assert.AreEqual(Vector3.one, guy.transform.localScale);

        yield return Click("Continue");
        Assert.IsTrue(Screen("Home"));
        Assert.IsFalse(Screen("Outfit"));
        Assert.IsFalse(stage.activeSelf);
        Assert.IsNull(Object.FindObjectOfType<Guy>());
    }

    [UnityTest]
    public IEnumerator SavedOutfitBeyondTheChoicesFallsBack()
    {
        PlayerPrefs.SetInt("Outfit face", 999);
        PlayerPrefs.SetInt("Outfit shirt", -1);
        PlayerPrefs.SetInt("Outfit legs", 999);
        yield return Click("Outfit");
        AssertOutfit(OutfitGroups(PreviewGuy()), 0, 0, 0, 0);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator ResetProgressKeepsTheOutfit()
    {
        yield return Click("Outfit");
        yield return Click("Face next");
        yield return Click("Shirt next");
        yield return Click("Legs next");
        yield return Click("Continue");
        PlayerPrefs.SetInt("Level", 1);

        yield return Click("Settings");
        yield return Click("Reset progress");
        yield return Click("Reset progress");
        Assert.IsFalse(PlayerPrefs.HasKey("Level"));
        foreach (string key in OutfitKeys) Assert.AreEqual(1, PlayerPrefs.GetInt(key));
        yield return Click("Outfit");
        AssertOutfit(OutfitGroups(PreviewGuy()), 1, 1, 1, 1);
    }

    [UnityTest]
    public IEnumerator ArrowIsHighlightedWhileTouched()
    {
        yield return Click("Outfit");
        var arrow = GameObject.Find("UI/Outfit/Safe area/Shirt next");
        Assert.IsNotNull(arrow);
        var graphic = arrow.GetComponent<Graphic>();
        var finger = new PointerEventData(EventSystem.current);

        Assert.AreEqual(Palette.Current[PaletteColor.Shape], graphic.color);
        ExecuteEvents.Execute(arrow, finger, ExecuteEvents.pointerDownHandler);
        Assert.AreEqual(Palette.Current[PaletteColor.Main], graphic.color);
        Assert.AreEqual(Vector3.one * 1.15f, arrow.transform.localScale);
        ExecuteEvents.Execute(arrow, finger, ExecuteEvents.pointerUpHandler);
        Assert.AreEqual(Palette.Current[PaletteColor.Shape], graphic.color);
        Assert.AreEqual(Vector3.one, arrow.transform.localScale);

        ExecuteEvents.Execute(arrow, finger, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(arrow, finger, ExecuteEvents.pointerExitHandler);
        Assert.AreEqual(Palette.Current[PaletteColor.Shape], graphic.color);
    }

    [UnityTest]
    public IEnumerator EveryPartHasFiveChoices()
    {
        yield return Click("Outfit");
        foreach (var group in OutfitGroups(PreviewGuy()))
        {
            Assert.AreEqual(5, group.childCount, group.name);
            foreach (Transform choice in group)
            {
                var meshes = choice.GetComponentsInChildren<MeshFilter>(true);
                Assert.IsNotEmpty(meshes, choice.name);
                foreach (var mesh in meshes)
                {
                    Assert.IsTrue(mesh.sharedMesh != null, choice.name);
                    var renderer = mesh.GetComponent<MeshRenderer>();
                    Assert.IsNotNull(renderer, choice.name);
                    Assert.IsNotEmpty(renderer.sharedMaterials, choice.name);
                    foreach (var material in renderer.sharedMaterials)
                        Assert.IsTrue(material != null, choice.name);
                }
            }
        }
    }

    static Guy PreviewGuy() => GameObject.Find("Outfit stage").GetComponentInChildren<Guy>();

    static Transform[] OutfitGroups(Guy guy)
    {
        Assert.IsNotNull(guy);
        var groups = new[] { "Body/Faces", "Body/Shirts", "Left leg", "Right leg" };
        return groups.Select(path =>
        {
            var group = guy.transform.Find(path);
            Assert.IsNotNull(group, path);
            return group;
        }).ToArray();
    }

    static void AssertOutfit(Transform[] groups, params int[] choices)
    {
        for (int part = 0; part < groups.Length; part++)
        {
            var group = groups[part];
            Assert.Less(choices[part], group.childCount, group.name);
            for (int i = 0; i < group.childCount; i++)
                Assert.AreEqual(i == choices[part], group.GetChild(i).gameObject.activeSelf, group.name + " choice " + i);
        }
    }

    [UnityTest]
    public IEnumerator VolumesAreAppliedAndKept()
    {
        var sounds = Object.FindObjectsOfType<Sounds>().Single();
        var music = SoundField<AudioSource>(sounds, "music");
        var effects = SoundField<AudioSource>(sounds, "effects");
        yield return Click("Settings");
        var musicSlider = SettingsItem("Music").GetComponent<Slider>();
        var effectsSlider = SettingsItem("Sounds").GetComponent<Slider>();
        Assert.AreEqual(0.6f, musicSlider.value, 0.001f);
        Assert.AreEqual(1f, effectsSlider.value, 0.001f);
        Assert.AreEqual(0.6f, music.volume, 0.001f);
        Assert.AreEqual(1f, effects.volume, 0.001f);

        musicSlider.value = 0.25f;
        effectsSlider.value = 0.4f;
        Assert.AreEqual(0.25f, music.volume, 0.001f);
        Assert.AreEqual(0.4f, effects.volume, 0.001f);
        yield return Click("Back");
        Object.Destroy(sounds.gameObject);   // closing the app ends it, loading the scene alone does not
        yield return null;
        yield return SceneManager.LoadSceneAsync("Game");
        yield return null;
        sounds = Object.FindObjectsOfType<Sounds>().Single();
        Assert.AreEqual(0.25f, SoundField<AudioSource>(sounds, "music").volume, 0.001f);
        Assert.AreEqual(0.4f, SoundField<AudioSource>(sounds, "effects").volume, 0.001f);
        yield return Click("Settings");
        Assert.AreEqual(0.25f, SettingsItem("Music").GetComponent<Slider>().value, 0.001f);
        Assert.AreEqual(0.4f, SettingsItem("Sounds").GetComponent<Slider>().value, 0.001f);
    }

    [UnityTest]
    public IEnumerator MusicPlaysOnWhenTheSceneReloads()
    {
        var sounds = Object.FindObjectsOfType<Sounds>().Single();
        var music = SoundField<AudioSource>(sounds, "music");
        Assert.IsTrue(music.isPlaying);
        Assert.IsTrue(music.loop);
        yield return new WaitForSeconds(1);
        float played = music.time;
        Assert.Greater(played, 0.5f);
        yield return SceneManager.LoadSceneAsync("Game");
        yield return null;

        Assert.AreSame(sounds, Object.FindObjectsOfType<Sounds>().Single());
        Assert.GreaterOrEqual(music.time, played, "it should not start over");
        Assert.IsTrue(music.isPlaying);
        Assert.IsTrue(music.loop);
    }

    [UnityTest]
    public IEnumerator EverySoundHasAClip()
    {
        var sounds = Object.FindObjectsOfType<Sounds>().Single();
        var clips = SoundField<AudioClip[]>(sounds, "clips");
        Assert.IsNotNull(clips);
        Assert.AreEqual(System.Enum.GetValues(typeof(Sound)).Length, clips.Length);
        foreach (var sound in (Sound[])System.Enum.GetValues(typeof(Sound)))
            Assert.AreEqual(sound.ToString(), clips[(int)sound].name);
        yield break;
    }

    [UnityTest]
    public IEnumerator OnlyTheTrackTakesTheFinger()
    {
        yield return Click("Settings");
        yield return new WaitForSeconds(1);
        foreach (string name in new[] { "Music", "Sounds" })
        {
            Transform item = SettingsItem(name).transform;
            Assert.IsNull(SliderUnder(item.Find("Label")), "touching the word must not change the volume");
            Assert.AreEqual(item.GetComponent<Slider>(), SliderUnder(item.Find("Touch")));
        }
    }

    // Which slider a finger in the middle of `place` would move.
    static Slider SliderUnder(Transform place)
    {
        var rect = (RectTransform)place;
        float width = place.TryGetComponent(out TMP_Text text) ? text.preferredWidth : rect.rect.width;
        var finger = new PointerEventData(EventSystem.current)
        {
            position = rect.TransformPoint(new Vector2(rect.rect.xMin + width / 2, rect.rect.center.y))
        };
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(finger, hits);
        Assert.IsNotEmpty(hits);
        return hits[0].gameObject.GetComponentInParent<Slider>();
    }

    static GameObject SettingsItem(string name) => GameObject.Find("UI/Settings/Safe area/Menu/" + name);

    static TMP_Text ResetLabel => SettingsItem("Reset progress").GetComponentInChildren<TMP_Text>();

    static T SoundField<T>(Sounds sounds, string name) =>
        (T)typeof(Sounds).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(sounds);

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
        yield return PlayMap(FriendMap);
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
    public IEnumerator LaneStaysRoundUntilItStops()
    {
        yield return PlayMap(". B .\n . .\n. . b\n . .\n. . .");
        Transform tile = TileOn(Start);
        board.Press(Start);
        for (int i = 1; i <= 20; i++) board.Drag(Start + Vector2.right * i / 20f);
        Assert.Less(Vector2.Distance(tile.position, Start + Vector2.right), 0.01f);
        Assert.Greater(Look(tile).x, 0.9f, "still round, although it is on a cell");
        Assert.AreEqual(1, Look(tile).y);
        Assert.AreEqual(Vector4.zero, Look(tile, "_Press"), "there is room on a straight lane");
        Assert.IsTrue(Outline, "the held tile should be marked");

        board.Release();
        yield return new WaitForSeconds(1);
        Assert.AreEqual(Vector4.zero, Look(tile));
        Assert.IsFalse(Outline);
    }

    [UnityTest]
    public IEnumerator TilesPressAgainstEachOtherInACorner()
    {
        yield return PlayMap(". . . .\n . # .\n. . . B\n . . .\nb . . .");
        var below = new Vector2(0, 1);   // the next tile has to turn at the wall
        board.Press(below);
        for (int i = 1; i <= 10; i++) board.Drag(below + Vector2.up * i / 20f);
        var tiles = board.transform.Find("Tiles").Cast<Transform>().ToArray();
        Vector4 pressed = tiles.Select(t => Look(t, "_Press")).First(p => p != Vector4.zero);
        float room = Mathf.Max(((Vector2)pressed).magnitude, new Vector2(pressed.z, pressed.w).magnitude);
        Assert.Greater(room, 0.25f);
        Assert.Less(room, 0.465f, "less than half a tile");

        board.Release();
        yield return new WaitForSeconds(1);
        Assert.IsTrue(tiles.All(t => Look(t, "_Press") == Vector4.zero));
    }

    bool Outline => board.transform.Find("Tile outline").gameObject.activeSelf;

    Transform TileOn(Vector2 cell) => board.transform.Find("Tiles").Cast<Transform>().Single(t => Vector2.Distance(t.position, cell) < 0.01f);

    static Vector4 Look(Transform tile, string property = "_Slide")
    {
        var look = new MaterialPropertyBlock();
        tile.GetComponent<Renderer>().GetPropertyBlock(look);
        return look.GetVector(property);
    }

    [UnityTest]
    public IEnumerator WindingThePinwheelDownRaisesTheStone()
    {
        yield return PlayMap(". . . .\n . n .\n. o . .\n . . .\n. . P .\n . . .\n. S . .\n @ . .\n. . . .");
        Vector2 stone = Cell<Key>(), lane = Cell<Pinwheel>() + Vector2.right;
        var key = Object.FindObjectOfType<Key>();
        Assert.IsFalse(Raised(stone));

        yield return Slide(lane, lane + Vector2.down * 2);
        Assert.AreEqual(1, Object.FindObjectOfType<Pinwheel>().Height, 0.001f);
        yield return Slide(lane + Vector2.down * 2, lane + Vector2.down * 3);
        Assert.AreEqual(0, Object.FindObjectOfType<Pinwheel>().Height, 0.001f);
        Assert.IsTrue(Raised(stone));
        Assert.Less(key.transform.position.z, -0.5f, "the key goes up with it");
        Assert.IsFalse(key.Near);
        board.Tap(stone);
        Assert.AreEqual(0, board.Keys, "out of reach");

        yield return Slide(lane + Vector2.down * 3, lane + Vector2.up);
        Assert.AreEqual(3, Object.FindObjectOfType<Pinwheel>().Height, 0.001f, "it stops at the top, the lane does not");
        Assert.IsFalse(Raised(stone));
        Assert.AreEqual(0, key.transform.position.z, 0.001f);
        Assert.IsTrue(key.Near);
        board.Tap(stone);
        Assert.AreEqual(1, board.Keys);
    }

    [UnityTest]
    public IEnumerator GateIsOpenOnlyWhileTheGhostStandsOnTheButton()
    {
        yield return PlayMap(". . . .\n . n .\n. o . .\n . g .\n. . . .\n . * .\n. k & .\n . . .\n. @ . .");
        Vector2 gate = Cell<Stone>(), button = Cell<FloorButton>(), ghost = Cell<Ghost>();
        Assert.IsTrue(Raised(gate));

        yield return Slide(ghost, button);
        Assert.IsTrue(Object.FindObjectOfType<FloorButton>().Pressed);
        Assert.IsFalse(Raised(gate));
        Assert.IsFalse(Object.FindObjectOfType<Key>().Near, "ghosts have no use for keys");

        yield return Slide(button, ghost);
        Assert.IsFalse(Object.FindObjectOfType<FloorButton>().Pressed);
        Assert.IsTrue(Raised(gate));

        // Down and up again before the stone has arrived.
        Swipe(ghost, button);
        yield return new WaitForSeconds(0.3f);
        Swipe(button, ghost);
        yield return new WaitForSeconds(1.2f);
        Assert.IsTrue(Raised(gate));
    }

    // Up in the air, and nothing there that can be dragged.
    bool Raised(Vector2 cell)
    {
        board.Press(cell);
        bool closed = !Outline;
        board.Release();
        Assert.AreEqual(closed, TileOn(cell).position.z < -0.5f, "looks open but is not, or the other way round");
        Assert.AreEqual(closed, !TileOn(cell).GetComponent<Renderer>().enabled);
        return closed;
    }

    [UnityTest]
    public IEnumerator GlassShowsOnlyInLevelsWithAGhost()
    {
        float[] keyAt = new float[2];
        for (int level = 8; level <= 9; level++)
        {
            PlayerPrefs.SetInt("Level", level);
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            yield return Click("Play");
            Assert.AreEqual(level == 9, Object.FindObjectOfType<Ghost>() != null);
            Assert.AreEqual(level == 9, Screen("Hud/Safe area/Glass"));
            keyAt[level - 8] = GameObject.Find("UI/Hud/Safe area/Keys").transform.GetChild(0).localPosition.x;
            yield return Click("Pause");
            yield return Click("Go home");
        }
        Assert.Less(keyAt[1], keyAt[0] - 100, "the keys make room");
    }

    [UnityTest]
    public IEnumerator GhostWearsTheGuysOutfit()
    {
        PlayerPrefs.SetInt("Outfit shirt", 2);
        yield return PlayMap(". n .\n o .\n. g .\n @ &\n. . *");
        Transform shirts = Object.FindObjectOfType<Ghost>().transform.Find("Body/Shirts");
        for (int i = 0; i < shirts.childCount; i++) Assert.AreEqual(i == 2, shirts.GetChild(i).gameObject.activeSelf);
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

    // Find can also return a switched off object when the path is deep.
    static bool Screen(string name) => GameObject.Find("UI/" + name) is { activeInHierarchy: true };

    static IEnumerator Click(string name)
    {
        Object.FindObjectsOfType<Button>().Single(b => b.name == name).onClick.Invoke();
        yield return null;
        yield return null;
    }
}
