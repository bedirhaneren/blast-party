using System;
using System.IO;
using UnityEngine;

namespace Game.Core
{
    public class SaveSystem
    {
        readonly string directory;

        /// <param name="directory">Where the files go; the game's own save folder when left out.</param>
        public SaveSystem(string directory = null)
        {
            this.directory = directory ?? Application.persistentDataPath;
        }

        string PathFor(string key) => Path.Combine(directory, key + ".json");
        string CorruptPathFor(string key) => Path.Combine(directory, key + ".corrupt.json");

        public void Save<T>(string key, T data)
        {
            var json = JsonUtility.ToJson(data);
            File.WriteAllText(PathFor(key), json);
        }

        /// <summary>
        /// False when there is nothing usable to load. An unreadable file is set aside rather than
        /// thrown on, so a damaged save costs the player their progress but never the game.
        /// </summary>
        public bool TryLoad<T>(string key, out T data)
        {
            data = default;

            var path = PathFor(key);
            if (!File.Exists(path)) return false;

            var json = File.ReadAllText(path);
            if (TryParse(json, out data)) return true;

            File.Copy(path, CorruptPathFor(key), true);
            Debug.LogWarning($"[SaveSystem] '{key}' is unreadable. Kept a copy at {CorruptPathFor(key)} and starting fresh.");
            return false;
        }

        public void Delete(string key)
        {
            var path = PathFor(key);
            if (File.Exists(path))
                File.Delete(path);
        }

        static bool TryParse<T>(string json, out T data)
        {
            try
            {
                data = JsonUtility.FromJson<T>(json);
                return data != null;
            }
            catch (ArgumentException)
            {
                data = default;
                return false;
            }
        }
    }
}
