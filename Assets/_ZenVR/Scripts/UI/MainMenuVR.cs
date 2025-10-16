using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZenVR.Core;

namespace ZenVR.UI
{
    /// <summary>
    /// MainMenuVR - Interface principal do menu em VR
    /// Menu 3D flutuante com navegação por gaze e controlador
    /// </summary>
    public class MainMenuVR : MonoBehaviour
    {
        #region UI Elements
        [Header("Menu Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject sessionsPanel;
        [SerializeField] private GameObject profilePanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject premiumPanel;

        [Header("Buttons")]
        [SerializeField] private Button startSessionButton;
        [SerializeField] private Button profileButton;
        [SerializeField] private Button achievementsButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button upgradeButton;

        [Header("Info Display")]
        [SerializeField] private Text userLevelText;
        [SerializeField] private Text streakText;
        [SerializeField] private Text totalSessionsText;
        [SerializeField] private Image xpProgressBar;

        [Header("Session Selection")]
        [SerializeField] private Transform sessionButtonsContainer;
        [SerializeField] private GameObject sessionButtonPrefab;

        [Header("Menu Settings")]
        [SerializeField] private float menuDistance = 2f;
        [SerializeField] private float menuHeight = 1.5f;
        [SerializeField] private bool followPlayer = true;

        // Referências
        private GameManager gameManager;
        private FirebaseManager firebaseManager;
        private Camera xrCamera;

        // Estado
        private GameObject currentPanel;
        private List<GameObject> sessionButtons = new List<GameObject>();
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            InitializeReferences();
            SetupButtonListeners();
        }

        private void Start()
        {
            ShowMainPanel();
            UpdateUserInfo();
            LoadAvailableSessions();
        }

        private void Update()
        {
            if (followPlayer && xrCamera != null)
            {
                UpdateMenuPosition();
            }
        }
        #endregion

        #region Initialization
        private void InitializeReferences()
        {
            gameManager = GameManager.Instance;
            firebaseManager = gameManager?.GetFirebaseManager();
            
            // Encontrar câmera VR
            xrCamera = Camera.main;
        }

        private void SetupButtonListeners()
        {
            if (startSessionButton != null)
                startSessionButton.onClick.AddListener(OnStartSessionClicked);

            if (profileButton != null)
                profileButton.onClick.AddListener(OnProfileClicked);

            if (achievementsButton != null)
                achievementsButton.onClick.AddListener(OnAchievementsClicked);

            if (settingsButton != null)
                settingsButton.onClick.AddListener(OnSettingsClicked);

            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(OnUpgradeClicked);
        }
        #endregion

        #region Menu Positioning
        private void UpdateMenuPosition()
        {
            if (xrCamera == null) return;

            // Posicionar menu na frente do jogador
            Vector3 targetPosition = xrCamera.transform.position + 
                                    xrCamera.transform.forward * menuDistance;
            
            targetPosition.y = xrCamera.transform.position.y + menuHeight;

            // Suavizar movimento
            transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * 2f);

            // Rotacionar para o jogador
            Vector3 lookDirection = xrCamera.transform.position - transform.position;
            lookDirection.y = 0;
            
            if (lookDirection != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(-lookDirection);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 3f);
            }
        }
        #endregion

        #region Panel Management
        private void ShowMainPanel()
        {
            HideAllPanels();
            if (mainPanel != null)
            {
                mainPanel.SetActive(true);
                currentPanel = mainPanel;
            }
        }

        private void ShowSessionsPanel()
        {
            HideAllPanels();
            if (sessionsPanel != null)
            {
                sessionsPanel.SetActive(true);
                currentPanel = sessionsPanel;
            }
        }

        private void ShowProfilePanel()
        {
            HideAllPanels();
            if (profilePanel != null)
            {
                profilePanel.SetActive(true);
                currentPanel = profilePanel;
                UpdateProfileDisplay();
            }
        }

        private void ShowSettingsPanel()
        {
            HideAllPanels();
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(true);
                currentPanel = settingsPanel;
            }
        }

        private void ShowPremiumPanel()
        {
            HideAllPanels();
            if (premiumPanel != null)
            {
                premiumPanel.SetActive(true);
                currentPanel = premiumPanel;
            }
        }

        private void HideAllPanels()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (sessionsPanel != null) sessionsPanel.SetActive(false);
            if (profilePanel != null) profilePanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (premiumPanel != null) premiumPanel.SetActive(false);
        }

        public void BackToMain()
        {
            ShowMainPanel();
        }
        #endregion

        #region Button Handlers
        private void OnStartSessionClicked()
        {
            PlayButtonSound();
            ShowSessionsPanel();
        }

        private void OnProfileClicked()
        {
            PlayButtonSound();
            ShowProfilePanel();
        }

        private void OnAchievementsClicked()
        {
            PlayButtonSound();
            // TODO: Implementar painel de conquistas
            Debug.Log("Achievements clicked");
        }

        private void OnSettingsClicked()
        {
            PlayButtonSound();
            ShowSettingsPanel();
        }

        private void OnUpgradeClicked()
        {
            PlayButtonSound();
            ShowPremiumPanel();
        }

        private void OnSessionSelected(string sessionId, string sceneName)
        {
            PlayButtonSound();
            
            // Verificar se é conteúdo premium
            bool isPremium = sessionId.Contains("premium");
            bool userIsPremium = firebaseManager?.IsUserPremium() ?? false;

            if (isPremium && !userIsPremium)
            {
                ShowPremiumPrompt();
                return;
            }

            // Carregar cena de meditação
            StartCoroutine(LoadMeditationScene(sceneName));
        }
        #endregion

        #region User Info Display
        private void UpdateUserInfo()
        {
            if (firebaseManager == null) return;

            var userProfile = firebaseManager.GetCurrentUserProfile();
            if (userProfile == null) return;

            // Atualizar textos
            if (userLevelText != null)
            {
                userLevelText.text = $"Nível {userProfile.level}";
            }

            if (streakText != null)
            {
                streakText.text = $"{userProfile.streak} dias";
            }

            if (totalSessionsText != null)
            {
                totalSessionsText.text = $"{userProfile.totalSessions} sessões";
            }

            // Atualizar barra de XP
            if (xpProgressBar != null)
            {
                int xpForNextLevel = userProfile.level * 100;
                int currentLevelXP = (userProfile.level - 1) * 100;
                int xpProgress = userProfile.xp - currentLevelXP;
                
                float fillAmount = (float)xpProgress / (xpForNextLevel - currentLevelXP);
                xpProgressBar.fillAmount = fillAmount;
            }
        }

        private void UpdateProfileDisplay()
        {
            UpdateUserInfo();
            // TODO: Adicionar mais detalhes do perfil
        }
        #endregion

        #region Session Loading
        private void LoadAvailableSessions()
        {
            // Limpar botões existentes
            foreach (var btn in sessionButtons)
            {
                Destroy(btn);
            }
            sessionButtons.Clear();

            // Definir sessões disponíveis
            List<SessionInfo> sessions = GetAvailableSessions();

            // Criar botões
            foreach (var session in sessions)
            {
                CreateSessionButton(session);
            }
        }

        private List<SessionInfo> GetAvailableSessions()
        {
            bool isPremium = firebaseManager?.IsUserPremium() ?? false;

            List<SessionInfo> sessions = new List<SessionInfo>
            {
                // Sessões gratuitas
                new SessionInfo 
                { 
                    id = "forest_intro", 
                    name = "Floresta Zen - Introdução", 
                    duration = 5,
                    isPremium = false,
                    sceneName = "ForestAmbient"
                },
                new SessionInfo 
                { 
                    id = "breathing_basic", 
                    name = "Respiração Consciente", 
                    duration = 10,
                    isPremium = false,
                    sceneName = "MeditationSpace"
                },
                new SessionInfo 
                { 
                    id = "mindfulness_intro", 
                    name = "Mindfulness Básico", 
                    duration = 10,
                    isPremium = false,
                    sceneName = "MeditationSpace"
                },

                // Sessões premium
                new SessionInfo 
                { 
                    id = "premium_beach", 
                    name = "Praia Cósmica 🌟", 
                    duration = 20,
                    isPremium = true,
                    sceneName = "BeachAmbient"
                },
                new SessionInfo 
                { 
                    id = "premium_mountain", 
                    name = "Montanha Sagrada 🌟", 
                    duration = 30,
                    isPremium = true,
                    sceneName = "MountainAmbient"
                },
                new SessionInfo 
                { 
                    id = "premium_ai", 
                    name = "Sessão Personalizada IA 🌟", 
                    duration = 15,
                    isPremium = true,
                    sceneName = "MeditationSpace"
                }
            };

            return sessions;
        }

        private void CreateSessionButton(SessionInfo session)
        {
            if (sessionButtonPrefab == null || sessionButtonsContainer == null)
                return;

            GameObject buttonObj = Instantiate(sessionButtonPrefab, sessionButtonsContainer);
            
            // Configurar texto
            Text buttonText = buttonObj.GetComponentInChildren<Text>();
            if (buttonText != null)
            {
                buttonText.text = $"{session.name}\n{session.duration} min";
            }

            // Configurar cor se premium
            if (session.isPremium)
            {
                Image buttonImage = buttonObj.GetComponent<Image>();
                if (buttonImage != null)
                {
                    buttonImage.color = new Color(1f, 0.8f, 0.2f); // Dourado
                }
            }

            // Adicionar listener
            Button button = buttonObj.GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(() => OnSessionSelected(session.id, session.sceneName));
            }

            sessionButtons.Add(buttonObj);
        }

        private IEnumerator LoadMeditationScene(string sceneName)
        {
            // Fade out
            yield return StartCoroutine(FadeScreen(true));

            // Carregar cena
            gameManager.LoadMeditationScene(sceneName);
        }
        #endregion

        #region Premium Prompt
        private void ShowPremiumPrompt()
        {
            // Mostrar popup de upgrade
            Debug.Log("Conteúdo premium - upgrade necessário");
            ShowPremiumPanel();
        }
        #endregion

        #region Visual Effects
        private IEnumerator FadeScreen(bool fadeOut)
        {
            // TODO: Implementar fade de tela
            yield return new WaitForSeconds(0.5f);
        }
        #endregion

        #region Audio
        private void PlayButtonSound()
        {
            AudioManager audioManager = gameManager?.GetAudioManager();
            if (audioManager != null)
            {
                // audioManager.PlaySFX(buttonClickSound);
            }
        }
        #endregion

        #region Data Structures
        [System.Serializable]
        private class SessionInfo
        {
            public string id;
            public string name;
            public int duration;
            public bool isPremium;
            public string sceneName;
        }
        #endregion
    }
}
