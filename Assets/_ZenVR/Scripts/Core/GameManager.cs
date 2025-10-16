using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZenVR.Core
{
    /// <summary>
    /// GameManager - Gerenciador central do aplicativo ZenVR
    /// Controla o estado global, inicialização de sistemas e fluxo de cenas
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        #region Singleton
        private static GameManager _instance;
        public static GameManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<GameManager>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("GameManager");
                        _instance = go.AddComponent<GameManager>();
                    }
                }
                return _instance;
            }
        }
        #endregion

        #region Enums
        public enum GameState
        {
            Initializing,
            MainMenu,
            InSession,
            Paused,
            Loading
        }
        #endregion

        #region Properties
        [Header("Estado do Jogo")]
        [SerializeField] private GameState currentState = GameState.Initializing;
        
        [Header("Configurações de Performance")]
        [SerializeField] private int targetFrameRate = 72;
        [SerializeField] private bool enableVSync = false;
        
        [Header("Configurações de Debug")]
        [SerializeField] private bool debugMode = false;
        [SerializeField] private bool showFPS = true;

        // Referências aos managers
        private AudioManager audioManager;
        private FirebaseManager firebaseManager;
        private AntiPiracyManager antiPiracyManager;

        // Estado
        private bool isInitialized = false;
        private float sessionStartTime;
        
        // Eventos
        public event Action<GameState> OnStateChanged;
        public event Action OnInitializationComplete;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            // Configurar Singleton
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            // Configurações de performance
            Application.targetFrameRate = targetFrameRate;
            QualitySettings.vSyncCount = enableVSync ? 1 : 0;
            
            // Prevenir sleep durante sessões
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            LogInfo("GameManager iniciado");
        }

        private void Start()
        {
            StartCoroutine(InitializeGame());
        }

        private void Update()
        {
            if (debugMode && showFPS)
            {
                float fps = 1.0f / Time.deltaTime;
                if (fps < 72)
                {
                    LogWarning($"FPS abaixo do alvo: {fps:F1}");
                }
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                LogInfo("Aplicativo pausado");
                if (currentState == GameState.InSession)
                {
                    PauseSession();
                }
            }
            else
            {
                LogInfo("Aplicativo retomado");
                // Revalidar segurança ao retornar
                if (antiPiracyManager != null)
                {
                    StartCoroutine(antiPiracyManager.ValidateOnResume());
                }
            }
        }

        private void OnApplicationQuit()
        {
            LogInfo("Aplicativo fechando");
            SaveGameState();
        }
        #endregion

        #region Initialization
        private IEnumerator InitializeGame()
        {
            LogInfo("=== Iniciando ZenVR ===");
            ChangeState(GameState.Initializing);

            // 1. Validar integridade do aplicativo (CRÍTICO)
            LogInfo("Fase 1: Validação de segurança");
            yield return StartCoroutine(InitializeSecuritySystems());
            
            if (!isInitialized)
            {
                LogError("Falha na validação de segurança. Encerrando.");
                HandleSecurityFailure();
                yield break;
            }

            // 2. Inicializar Firebase e autenticação
            LogInfo("Fase 2: Inicialização Firebase");
            yield return StartCoroutine(InitializeFirebase());

            // 3. Inicializar sistemas de áudio
            LogInfo("Fase 3: Inicialização de áudio");
            InitializeAudioSystem();

            // 4. Verificar primeira execução
            if (IsFirstTimeUser())
            {
                LogInfo("Primeira execução detectada - Iniciando tutorial");
                yield return new WaitForSeconds(1f);
                LoadTutorialScene();
            }
            else
            {
                // 5. Carregar dados do usuário
                LogInfo("Fase 4: Carregando perfil do usuário");
                yield return StartCoroutine(LoadUserData());

                // 6. Transição para menu principal
                LogInfo("Inicialização completa!");
                isInitialized = true;
                OnInitializationComplete?.Invoke();
                LoadMainMenu();
            }
        }

        private IEnumerator InitializeSecuritySystems()
        {
            try
            {
                // Obter ou criar AntiPiracyManager
                antiPiracyManager = FindObjectOfType<AntiPiracyManager>();
                if (antiPiracyManager == null)
                {
                    GameObject securityObj = new GameObject("AntiPiracyManager");
                    securityObj.transform.SetParent(transform);
                    antiPiracyManager = securityObj.AddComponent<AntiPiracyManager>();
                }

                // Executar validação inicial
                yield return StartCoroutine(antiPiracyManager.InitialValidation());

                if (antiPiracyManager.IsValidated)
                {
                    LogInfo("✓ Validação de segurança bem-sucedida");
                    isInitialized = true;
                }
                else
                {
                    LogError("✗ Falha na validação de segurança");
                    isInitialized = false;
                }
            }
            catch (Exception e)
            {
                LogError($"Erro na inicialização de segurança: {e.Message}");
                isInitialized = false;
            }
        }

        private IEnumerator InitializeFirebase()
        {
            try
            {
                firebaseManager = FindObjectOfType<FirebaseManager>();
                if (firebaseManager == null)
                {
                    GameObject firebaseObj = new GameObject("FirebaseManager");
                    firebaseObj.transform.SetParent(transform);
                    firebaseManager = firebaseObj.AddComponent<FirebaseManager>();
                }

                yield return StartCoroutine(firebaseManager.Initialize());

                if (firebaseManager.IsInitialized)
                {
                    LogInfo("✓ Firebase inicializado");
                }
                else
                {
                    LogWarning("⚠ Firebase não inicializado - Funcionalidades limitadas");
                }
            }
            catch (Exception e)
            {
                LogError($"Erro na inicialização Firebase: {e.Message}");
            }
        }

        private void InitializeAudioSystem()
        {
            try
            {
                audioManager = FindObjectOfType<AudioManager>();
                if (audioManager == null)
                {
                    GameObject audioObj = new GameObject("AudioManager");
                    audioObj.transform.SetParent(transform);
                    audioManager = audioObj.AddComponent<AudioManager>();
                }

                LogInfo("✓ Sistema de áudio inicializado");
            }
            catch (Exception e)
            {
                LogError($"Erro na inicialização de áudio: {e.Message}");
            }
        }

        private IEnumerator LoadUserData()
        {
            if (firebaseManager != null && firebaseManager.IsInitialized)
            {
                yield return StartCoroutine(firebaseManager.LoadUserProfile());
            }
            yield return null;
        }
        #endregion

        #region State Management
        public void ChangeState(GameState newState)
        {
            if (currentState == newState) return;

            LogInfo($"Estado mudou: {currentState} → {newState}");
            GameState previousState = currentState;
            currentState = newState;

            OnStateChanged?.Invoke(newState);
            HandleStateTransition(previousState, newState);
        }

        private void HandleStateTransition(GameState from, GameState to)
        {
            switch (to)
            {
                case GameState.MainMenu:
                    Time.timeScale = 1f;
                    break;
                
                case GameState.InSession:
                    sessionStartTime = Time.time;
                    StartCoroutine(antiPiracyManager?.SessionHeartbeat());
                    break;
                
                case GameState.Paused:
                    Time.timeScale = 0f;
                    break;
                
                case GameState.Loading:
                    // Mostrar loading screen
                    break;
            }
        }

        public GameState GetCurrentState()
        {
            return currentState;
        }
        #endregion

        #region Scene Management
        public void LoadMainMenu()
        {
            LoadSceneAsync("MainMenu");
        }

        public void LoadMeditationScene(string sceneName)
        {
            if (!IsUserAuthenticated())
            {
                LogWarning("Usuário não autenticado. Redirecionando para login.");
                LoadLoginScene();
                return;
            }

            LoadSceneAsync(sceneName);
        }

        public void LoadTutorialScene()
        {
            LoadSceneAsync("Tutorial");
        }

        private void LoadLoginScene()
        {
            LoadSceneAsync("Login");
        }

        private void LoadSceneAsync(string sceneName)
        {
            StartCoroutine(LoadSceneCoroutine(sceneName));
        }

        private IEnumerator LoadSceneCoroutine(string sceneName)
        {
            ChangeState(GameState.Loading);
            
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
            asyncLoad.allowSceneActivation = false;

            while (asyncLoad.progress < 0.9f)
            {
                float progress = Mathf.Clamp01(asyncLoad.progress / 0.9f);
                LogInfo($"Carregando cena: {progress * 100:F0}%");
                yield return null;
            }

            // Aguardar mais um frame para garantir que tudo está pronto
            yield return new WaitForSeconds(0.5f);
            
            asyncLoad.allowSceneActivation = true;
            
            while (!asyncLoad.isDone)
            {
                yield return null;
            }

            LogInfo($"Cena '{sceneName}' carregada");
        }
        #endregion

        #region Session Management
        public void StartMeditationSession()
        {
            ChangeState(GameState.InSession);
            sessionStartTime = Time.time;
        }

        public void PauseSession()
        {
            ChangeState(GameState.Paused);
        }

        public void ResumeSession()
        {
            ChangeState(GameState.InSession);
        }

        public void EndSession()
        {
            float sessionDuration = Time.time - sessionStartTime;
            LogInfo($"Sessão finalizada. Duração: {sessionDuration:F1}s");
            
            // Salvar progresso
            SaveSessionData(sessionDuration);
            
            ChangeState(GameState.MainMenu);
            LoadMainMenu();
        }

        private void SaveSessionData(float duration)
        {
            try
            {
                if (firebaseManager != null)
                {
                    firebaseManager.SaveSessionData(duration);
                }
                
                PlayerPrefs.SetFloat("LastSessionDuration", duration);
                PlayerPrefs.SetString("LastSessionDate", DateTime.Now.ToString("O"));
                PlayerPrefs.Save();
            }
            catch (Exception e)
            {
                LogError($"Erro ao salvar dados da sessão: {e.Message}");
            }
        }
        #endregion

        #region User Management
        private bool IsFirstTimeUser()
        {
            return !PlayerPrefs.HasKey("FirstLaunchCompleted");
        }

        public void CompleteFirstLaunch()
        {
            PlayerPrefs.SetInt("FirstLaunchCompleted", 1);
            PlayerPrefs.Save();
            LogInfo("Primeira execução concluída");
        }

        private bool IsUserAuthenticated()
        {
            if (firebaseManager == null) return false;
            return firebaseManager.IsUserLoggedIn();
        }

        public string GetUserId()
        {
            return firebaseManager?.GetCurrentUserId() ?? "guest";
        }
        #endregion

        #region Data Persistence
        private void SaveGameState()
        {
            try
            {
                PlayerPrefs.SetString("LastPlayDate", DateTime.Now.ToString("O"));
                PlayerPrefs.Save();
                LogInfo("Estado do jogo salvo");
            }
            catch (Exception e)
            {
                LogError($"Erro ao salvar estado: {e.Message}");
            }
        }
        #endregion

        #region Security Handlers
        private void HandleSecurityFailure()
        {
            LogError("VIOLAÇÃO DE SEGURANÇA DETECTADA");
            
            // Mostrar mensagem ao usuário
            ShowSecurityAlert();
            
            // Aguardar e fechar aplicativo
            StartCoroutine(QuitApplicationDelayed(3f));
        }

        private void ShowSecurityAlert()
        {
            // TODO: Implementar UI de alerta
            Debug.LogError("⚠️ ERRO: Não foi possível validar a autenticidade do aplicativo. " +
                          "Por favor, reinstale o ZenVR da loja oficial.");
        }

        private IEnumerator QuitApplicationDelayed(float delay)
        {
            yield return new WaitForSeconds(delay);
            Application.Quit();
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #endif
        }
        #endregion

        #region Logging
        private void LogInfo(string message)
        {
            if (debugMode)
            {
                Debug.Log($"[GameManager] {message}");
            }
        }

        private void LogWarning(string message)
        {
            Debug.LogWarning($"[GameManager] {message}");
        }

        private void LogError(string message)
        {
            Debug.LogError($"[GameManager] {message}");
        }
        #endregion

        #region Public Getters
        public AudioManager GetAudioManager() => audioManager;
        public FirebaseManager GetFirebaseManager() => firebaseManager;
        public AntiPiracyManager GetAntiPiracyManager() => antiPiracyManager;
        public bool IsInitialized() => isInitialized;
        #endregion
    }
}
