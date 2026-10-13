#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class LevelProgressEditor : EditorWindow
{
    private int selectedLevel = 1;

    [MenuItem("DreamBlast/Level Progress")]
    public static void OpenWindow()
    {
        GetWindow<LevelProgressEditor>("Level Progress");
    }

    private void OnEnable()
    {
        selectedLevel = Mathf.Clamp(
            LevelProgress.CurrentLevel,
            1,
            LevelProgress.TotalLevels
        );
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField(
            "Saved Progress",
            EditorStyles.boldLabel
        );

        string currentStatus = LevelProgress.IsFinished
            ? "Finished"
            : $"Level {LevelProgress.CurrentLevel}";

        EditorGUILayout.LabelField("Current Progress", currentStatus);

        EditorGUILayout.Space(10);

        selectedLevel = EditorGUILayout.IntSlider(
            "Selected Level",
            selectedLevel,
            1,
            LevelProgress.TotalLevels
        );

        EditorGUILayout.HelpBox(
            "Stop Play Mode before changing progress. " +
            "Start MainScene afterward to test the selected level.",
            MessageType.Info
        );

        bool isPlaying = EditorApplication.isPlayingOrWillChangePlaymode;

        using (new EditorGUI.DisabledScope(isPlaying))
        {
            if (GUILayout.Button("Set Selected Level"))
            {
                LevelProgress.SetCurrentLevel(selectedLevel);

                Debug.Log(
                    $"Saved progress set to Level {selectedLevel}."
                );
            }

            if (GUILayout.Button("Reset to Level 1"))
            {
                selectedLevel = 1;
                LevelProgress.SetCurrentLevel(1);

                Debug.Log("Saved progress reset to Level 1.");
            }

            if (GUILayout.Button("Set Finished"))
            {
                LevelProgress.SetCurrentLevel(
                    LevelProgress.TotalLevels + 1
                );

                Debug.Log("Saved progress set to Finished.");
            }
        }
    }
}
#endif
