using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PupsGame
{
    internal static class GameProgress
    {
        internal const string MenuScene = "MainMenu";
        internal const string FirstLevel = "World";
        private const string SaveKey = "pups.checkpoint.v1";

        internal static string SavedLevel
        {
            get
            {
                string scene = PlayerPrefs.GetString(SaveKey, "");
                return IsGameLevel(scene) ? scene : null;
            }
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

        internal static bool Save(string scene)
        {
            if (!IsGameLevel(scene))
                return false;

            try
            {
                PlayerPrefs.SetString(SaveKey, scene);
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
