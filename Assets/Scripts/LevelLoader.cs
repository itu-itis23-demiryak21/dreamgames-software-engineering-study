using System;
using UnityEngine;

public static class LevelLoader
{
    public static LevelData LoadLevel(int levelNumber)
    {
        if (levelNumber < 1 || levelNumber > LevelProgress.TotalLevels)
        {
            Debug.LogError("Level number must be between 1 and 10.");
            return null;
        }
        string path = $"Levels/level_{levelNumber:00}";
        TextAsset file = Resources.Load<TextAsset>(path);

        if (file == null)
        {
            Debug.LogError($"Seviye dosyası bulunamadı: {path}");
            return null;
        }

        LevelData data;

        try
        {
            data = JsonUtility.FromJson<LevelData>(file.text);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Seviye dosyası okunamadı: {exception.Message}"
            );
            return null;
        }

        if (data == null)
        {
            Debug.LogError("Seviye verisi boş.");
            return null;
        }

        if (data.level_number != levelNumber)
        {
            Debug.LogError("Dosyadaki seviye numarası uyuşmuyor.");
            return null;
        }

        if (data.grid_width < 6 || data.grid_width > 10 ||
            data.grid_height < 6 || data.grid_height > 10)
        {
            Debug.LogError("Tahta boyutları 6 ile 10 arasında olmalı.");
            return null;
        }

        if (data.move_count <= 0)
        {
            Debug.LogError("Hamle sayısı sıfırdan büyük olmalı.");
            return null;
        }

        int expectedCellCount =
            data.grid_width * data.grid_height;

        if (data.grid == null ||
            data.grid.Length != expectedCellCount)
        {
            Debug.LogError(
                $"Grid listesinde {expectedCellCount} hücre olmalı."
            );
            return null;
        }

        return data;
    }
}
