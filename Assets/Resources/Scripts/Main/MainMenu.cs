using Assets.Resources.Scripts.Scene;
using Assets.Resources.Scripts.Utils;
using Assets.Scripts.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.Main
{
    /// <summary>
    /// Main-menu entry point for creating a player, opening the save selector, and entering MainScene.
    /// Persistent state is delegated to DataUtil and save-list presentation to GameLoadManager.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        public Button buttonLoad;
        public Button buttonNewGame;
        public Button buttonSettings;
        public Button buttonCloseLoadPanel;
        public GameObject loadPanel;

        void Start()
        {
            LocalizationUtil.Initialize();
            buttonLoad.onClick.AddListener(OnLoadButtonClick);
            buttonNewGame.onClick.AddListener(OnNewButtonClick);
            if (buttonSettings != null)
                buttonSettings.onClick.AddListener(OnSettingsButtonClick);
            buttonCloseLoadPanel.onClick.AddListener(OnCloseLoadPanelClick);
        }

        void OnEnable()
        {
            loadPanel.SetActive(false);
            GameStatusManager.Instance.CurrentScene = CurrentScene.MAIN_MENU_SCENE;
        }

        void OnDisable()
        {
            loadPanel.SetActive(false);
        }

        void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape))
                return;
            if (UI.Nexus.SystemSettingsOverlay.IsOpen)
                return; // the settings overlay handles Esc itself
            if (loadPanel != null && loadPanel.activeSelf)
                loadPanel.SetActive(false);
        }

        void OnLoadButtonClick()
        {
            loadPanel.SetActive(true);
            GameLoadManager.Instance.LoadGame();
        }

        void OnNewButtonClick()
        {
            bool success = DataUtil.Instance.CreatePlayerData();
            if (success)
            {
                Debug.Log("New game created successfully");
                LoadingOverlay.LoadScene(nameof(SceneLoader.SceneName.MainScene));
            }
            else
            {
                Debug.Log("Failed to create new game");
            }
        }

        void OnCloseLoadPanelClick()
        {
            loadPanel.SetActive(false);
        }

        void OnSettingsButtonClick()
        {
            Debug.Log("Main menu settings are available after entering the game.");
        }
    }
}
