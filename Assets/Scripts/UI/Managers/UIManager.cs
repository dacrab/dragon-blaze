using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Core.Constants;
using Core.Events;
using Core.Input;
using Core.Managers;
using Core.Services;

namespace UI.Managers
{
    public sealed partial class UIManager : MonoBehaviour
    {
        static UIManager? instance;

        [Header("UI Screens")]
        [SerializeField] GameObject gameOverScreen, pauseScreen, loadingScreen;
        [SerializeField] Image loadingImage;
        [SerializeField] Button continueButton;
        [SerializeField] TextMeshProUGUI coinText;

        [Header("Audio")]
        [SerializeField] AudioClip gameOverSound;

        [Header("PowerUp Indicators")]
        [SerializeField] GameObject indicatorPrefab;
        [SerializeField] Transform indicatorPanel;

        InputReader? inputReader;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        void Awake()
        {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this;
            // LoadingManager resolves the UI through the locator; without this the loading screen never shows.
            ServiceLocator.Register<UIManager>(this);
        }

        void OnDestroy()
        {
            if (ReferenceEquals(ServiceLocator.Get<UIManager>(), this)) ServiceLocator.Unregister<UIManager>();
            if (instance == this) instance = null;
        }

        void OnEnable()
        {
            inputReader = InputReader.Instance;
            if (inputReader != null) inputReader.PauseEvent += TogglePause;
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Subscribe<ScoreChangedEvent>(UpdateCoinDisplay);
            EventBus.Subscribe<PowerUpActivatedEvent>(ActivateIndicator);
            SceneManager.sceneLoaded += OnSceneLoaded;
            // The scene is already loaded when a persistent UI first enables.
            if (gameObject.scene.isLoaded) OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        // TMP restores its serialized text after OnEnable, which would wipe an early refresh until the next coin event.
        // Also apply the scene setup here: the starting scene never raises sceneLoaded, so without this a level
        // launched directly (Play Mode from that scene, editor restart) would never enable the gameplay input map.
        void Start()
        {
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
            RefreshCoinDisplay();
        }

        void OnDisable()
        {
            if (inputReader != null) inputReader.PauseEvent -= TogglePause;
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Unsubscribe<ScoreChangedEvent>(UpdateCoinDisplay);
            EventBus.Unsubscribe<PowerUpActivatedEvent>(ActivateIndicator);
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (e.State == GameState.GameOver)
            {
                // Game over owns the screen: leaving pause open stacks two overlays and keeps timeScale at 0.
                DismissPause();
                if (gameOverScreen != null) gameOverScreen.SetActive(true);
                ServiceLocator.Get<IAudioManager>()?.PlaySound(gameOverSound);
            }
            else if (gameOverScreen != null && gameOverScreen.activeSelf)
            {
                gameOverScreen.SetActive(false);
            }
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            // A scene can be started directly (play from any scene, editor restart); never leave the overlay stuck on.
            ShowLoadingScreen(false);
            // Scene change owns the screen: a stale overlay from the previous scene must not survive it.
            DismissPause();
            HideGameOver();
            bool menu = GameConfig.Default.IsMenuScene(scene.name);
            if (inputReader != null)
            {
                if (menu) inputReader.EnableUIInput();
                else inputReader.EnableGameplayInput();
            }

            // The main menu is the only place "Continue" belongs.
            if (continueButton != null)
                continueButton.gameObject.SetActive(menu && (ServiceLocator.Get<IGameManager>()?.SaveDataExists() ?? false));
            RefreshCoinDisplay();

            // First-time controls reminder on the opening level.
            if (!menu && scene.name == GameConfig.Default.FirstLevelSceneName)
                Menus.ControlsHint.ShowIfFirstTime(transform);
        }
    }
}
