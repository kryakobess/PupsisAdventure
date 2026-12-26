using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PupsGame
{
    internal enum GameDifficulty { Hard, Normal }

    internal static class GameProgress
    {
        internal const string MenuScene = "MainMenu";
        internal const string FirstLevel = "World";
        private const string LegacySaveKey = "pups.checkpoint.v1";
        private const string SaveKey = "pups.checkpoint.v2";

        internal static string SavedLevel => ReadCheckpoint().Scene;
        internal static GameDifficulty Difficulty => ReadCheckpoint().Difficulty;
        internal static bool IsNormal => Difficulty == GameDifficulty.Normal;

        private static (string Scene, GameDifficulty Difficulty) ReadCheckpoint()
        {
            string checkpoint = PlayerPrefs.GetString(SaveKey);
            int separator = checkpoint.IndexOf('|');
            if (separator >= 0)
            {
                string scene = checkpoint.Substring(separator + 1);
                if (IsGameLevel(scene))
                    return (scene, checkpoint.StartsWith("Normal|", StringComparison.Ordinal)
                        ? GameDifficulty.Normal : GameDifficulty.Hard);
            }

            string oldScene = PlayerPrefs.GetString(LegacySaveKey);
            return (IsGameLevel(oldScene) ? oldScene : null, GameDifficulty.Hard);
        }

        private static bool IsGameLevel(string scene)
        {
            if (string.IsNullOrEmpty(scene) || scene == MenuScene)
                return false;

            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
                if (Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)) == scene)
                    return true;
            return false;
        }

        internal static bool Save(string scene, GameDifficulty? difficulty = null)
        {
            if (!IsGameLevel(scene))
                return false;

            try
            {
                PlayerPrefs.SetString(SaveKey, $"{difficulty ?? Difficulty}|{scene}");
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception error)
            {
                Debug.LogError($"Could not save checkpoint for {scene}: {error.Message}");
                return false;
            }
        }
    }
}
