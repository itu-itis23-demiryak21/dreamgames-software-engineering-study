using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private Button levelButton;

    private bool isLoading;

    private void Start()
    {
        RefreshMenu();
    }

    private void RefreshMenu()
    {
        bool isFinished = LevelProgress.IsFinished;

        if (levelText != null)
        {
            levelText.text = isFinished
                ? "Finished"
                : $"Level {LevelProgress.CurrentLevel}";
        }

        if (levelButton != null)
        {
            levelButton.interactable = !isFinished;
        }
    }

    public void OpenLevel()
    {
        if (isLoading || LevelProgress.IsFinished)
        {
            return;
        }

        isLoading = true;
        SceneManager.LoadScene("LevelScene");
    }
}
