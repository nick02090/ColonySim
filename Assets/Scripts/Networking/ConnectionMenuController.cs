using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ColonySim.Networking
{
    /// <summary>
    /// Controls the connection menu UI and handles user interactions for hosting, joining, and exiting the game.
    /// </summary>
    public sealed class ConnectionMenuController : MonoBehaviour
    {
        private enum Mode
        {
            Menu,
            Connecting,
            InGame,
            Ended
        }

        [SerializeField] private NetworkConnectionController connection;

        [Header("UI")] [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject endedPanel;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Button exitButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private TextMeshProUGUI statusText;

        private Mode _mode = Mode.Menu;

        private void OnEnable()
        {
            SessionState.Started += EnterInGame;
            SessionState.Ended += ShowEnded;
            SessionState.Failed += ShowFailed;
        }

        private void OnDisable()
        {
            SessionState.Started -= EnterInGame;
            SessionState.Ended -= ShowEnded;
            SessionState.Failed -= ShowFailed;
        }

        private void Start()
        {
            hostButton.onClick.AddListener(OnHost);
            joinButton.onClick.AddListener(OnJoin);
            exitButton.onClick.AddListener(Quit);
            quitButton.onClick.AddListener(Quit);

            menuPanel.SetActive(true);
            hudPanel.SetActive(false);
            endedPanel.SetActive(false);
            exitButton.gameObject.SetActive(true);
            statusText.gameObject.SetActive(false);
        }

        private void OnHost()
        {
            connection.Host();
            ShowConnecting("Starting host...");
        }

        private void OnJoin()
        {
            connection.Join();
            ShowConnecting("Connecting...");
        }

        // The menu panel stays active while connecting: statusText is parented under it, so hiding
        // the panel would also hide the status line. It comes down only once the session starts.
        // The Host/Join buttons are disabled so a second click can't start an overlapping attempt.
        private void ShowConnecting(string message)
        {
            hostButton.interactable = false;
            joinButton.interactable = false;
            statusText.text = message;
            statusText.gameObject.SetActive(true);
            _mode = Mode.Connecting;
        }

        // A Failed event is always a start-up failure: ClientConnectionEventSystem only raises it
        // before the session starts, and ServerListenResultSystem runs once. So recover to the menu
        // from any mode, including a brief false-start InGame if the host's own client connected to a
        // foreign server on the port before the bind failure was reported.
        private void ShowFailed(SessionFailure failure)
        {
            if (_mode is Mode.Menu or Mode.Ended)
            {
                return;
            }

            _mode = Mode.Menu;
            hostButton.interactable = true;
            joinButton.interactable = true;
            menuPanel.SetActive(true);
            hudPanel.SetActive(false);
            statusText.text = failure switch
            {
                SessionFailure.HostUnavailable => "Could not host: a session is already running.",
                _ => "No host detected, cannot join."
            };
            statusText.gameObject.SetActive(true);
        }

        private void EnterInGame()
        {
            if (_mode != Mode.Connecting)
            {
                return;
            }

            menuPanel.SetActive(false);
            statusText.gameObject.SetActive(false);
            hudPanel.SetActive(true);
            _mode = Mode.InGame;
        }

        private void ShowEnded()
        {
            if (_mode is Mode.Menu or Mode.Ended)
            {
                return;
            }

            _mode = Mode.Ended;
            menuPanel.SetActive(false);
            hudPanel.SetActive(false);
            statusText.gameObject.SetActive(false);
            exitButton.gameObject.SetActive(false);
            endedPanel.SetActive(true);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
