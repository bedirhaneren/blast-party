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
            GoToMainMenu();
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
