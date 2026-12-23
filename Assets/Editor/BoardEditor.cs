using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(Board))]
public class BoardEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (Application.isPlaying) return;

        var board = (Board)target;
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("The board shows the level set on Board View. The game spawns levels from their LevelConfig, so save moved props back to it.", MessageType.Info);
        if (GUILayout.Button("Show level"))
        {
            board.Build(board.View.Level);
            EditorSceneManager.MarkSceneDirty(board.gameObject.scene);
        }
        if (GUILayout.Button("Save props to level")) SaveProps(board);
    }

    // Position and turn only: size and height belong to the prefab.
    public static void SaveProps(Board board)
    {
        LevelConfig level = board.View.Level;
        Undo.RecordObject(level, "Save props to level");
        level.props = board.View.PropRoot.Cast<Transform>().Select(t => new LevelConfig.Prop
        {
            prefab = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject),
            cell = t.localPosition,
            angle = t.localEulerAngles.z,
        }).ToArray();
        EditorUtility.SetDirty(level);
        AssetDatabase.SaveAssetIfDirty(level);
    }
}
