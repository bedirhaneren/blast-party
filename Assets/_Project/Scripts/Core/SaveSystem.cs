using System.IO;
using UnityEngine;

namespace Game.Core
{
    public class SaveSystem
    {
        static string PathFor(string key) => Path.Combine(Application.persistentDataPath, key + ".json");

        public void Save<T>(string key, T data)
        {
            var json = JsonUtility.ToJson(data);
            File.WriteAllText(PathFor(key), json);
        }

        public bool TryLoad<T>(string key, out T data)
        {
            var path = PathFor(key);
            if (!File.Exists(path))
            {
                data = default;
                return false;
            }

            var json = File.ReadAllText(path);
            data = JsonUtility.FromJson<T>(json);
            return true;
        }

        public void Delete(string key)
        {
            var path = PathFor(key);
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
