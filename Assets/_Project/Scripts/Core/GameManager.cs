using UnityEngine;

namespace Game.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState CurrentState { get; private set; } = GameState.Boot;

        const string MainMenuScene = "MainMenu";
        const string LevelSelectScene = "LevelSelect";
        const string GameplayScene = "Gameplay";

        SceneLoader sceneLoader;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            sceneLoader = new SceneLoader();
            ServiceLocator.Register(sceneLoader);
            ServiceLocator.Register(new SaveSystem());
        }

        void Start()
        {
            // A scene opened directly in the editor can create the manager and immediately choose
            // a destination before Start runs. Do not overwrite that explicit navigation.
            if (CurrentState == GameState.Boot)
                GoToMainMenu();
        }

        public static GameManager EnsureExists()
        {
            if (Instance != null) return Instance;

            var existing = FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
            if (existing != null) return existing;
            return new GameObject("GameManager").AddComponent<GameManager>();
        }

        public void GoToMainMenu()
        {
            CurrentState = GameState.MainMenu;
            sceneLoader.Unload(LevelSelectScene);
            sceneLoader.Unload(GameplayScene);
            sceneLoader.LoadAdditive(MainMenuScene);
            Debug.Log("[GameManager] State -> MainMenu");
        }

        public void GoToLevelSelect()
        {
            CurrentState = GameState.LevelSelect;
            sceneLoader.Unload(MainMenuScene);
            sceneLoader.Unload(GameplayScene);
            sceneLoader.LoadAdditive(LevelSelectScene);
            Debug.Log("[GameManager] State -> LevelSelect");
        }

        public void GoToGameplay()
        {
            CurrentState = GameState.Gameplay;
            sceneLoader.Unload(MainMenuScene);
            sceneLoader.Unload(LevelSelectScene);
            sceneLoader.LoadAdditive(GameplayScene);
            Debug.Log("[GameManager] State -> Gameplay");
        }
    }
}
