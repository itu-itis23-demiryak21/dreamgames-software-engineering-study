using UnityEngine;

public static class LevelProgress
{
    public const int TotalLevels = 10;

    private const string CurrentLevelKey = "CurrentLevel";

    public static int CurrentLevel
    {
        get
        {
            return Mathf.Clamp(
                PlayerPrefs.GetInt(CurrentLevelKey, 1),
                1,
                TotalLevels + 1
            );
        }
    }

    public static bool IsFinished => CurrentLevel > TotalLevels;

    public static void CompleteLevel(int completedLevel)
    {
        if (completedLevel < 1 || completedLevel > TotalLevels)
        {
            Debug.LogError("Invalid completed level number.");
            return;
        }

        // Only completing the current level advances progress.
        if (completedLevel != CurrentLevel)
        {
            return;
        }

        SetCurrentLevel(completedLevel + 1);
    }

    public static void SetCurrentLevel(int level)
    {
        int validLevel = Mathf.Clamp(level, 1, TotalLevels + 1);

        PlayerPrefs.SetInt(CurrentLevelKey, validLevel);
        PlayerPrefs.Save();
    }
}
