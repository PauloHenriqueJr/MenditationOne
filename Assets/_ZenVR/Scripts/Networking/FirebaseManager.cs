using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using ZenVR.Meditation;

namespace ZenVR.Core
{
    /// <summary>
    /// FirebaseManager - Gerencia todas as integrações com Firebase
    /// Autenticação, Firestore, Analytics e Remote Config
    /// </summary>
    public class FirebaseManager : MonoBehaviour
    {
        #region Configuration
        [Header("Firebase Config")]
        [SerializeField] private bool autoInitialize = true;
        [SerializeField] private bool enableAnalytics = true;
        [SerializeField] private bool enableCrashlytics = true;
        
        [Header("Authentication")]
        [SerializeField] private bool requireAuthentication = true;
        [SerializeField] private bool enableAnonymousAuth = true;
        
        [Header("Firestore")]
        [SerializeField] private string userProfileCollection = "user_profiles";
        [SerializeField] private string sessionsCollection = "meditation_sessions";
        [SerializeField] private string achievementsCollection = "achievements";

        [Header("Remote Config")]
        [SerializeField] private long cacheExpiration = 3600; // 1 hora
        [SerializeField] private Dictionary<string, object> defaultConfigs;

        [Header("Debug")]
        [SerializeField] private bool debugMode = false;

        // Estado
        private bool isInitialized = false;
        private bool isAuthenticationReady = false;
        private string currentUserId;
        private UserProfile currentUserProfile;
        
        // Firebase instances (placeholders para quando o Firebase SDK estiver integrado)
        // private FirebaseApp firebaseApp;
        // private FirebaseAuth auth;
        // private FirebaseFirestore firestore;
        // private FirebaseAnalytics analytics;
        // private FirebaseRemoteConfig remoteConfig;

        // Cache local
        private Dictionary<string, object> remoteConfigCache = new Dictionary<string, object>();
        
        // Eventos
        public event Action<UserProfile> OnUserProfileLoaded;
        public event Action<string> OnAuthenticationChanged;
        public event Action OnInitializationComplete;
        #endregion

        #region Properties
        public bool IsInitialized => isInitialized;
        public bool IsUserLoggedIn() => !string.IsNullOrEmpty(currentUserId);
        public string GetCurrentUserId() => currentUserId;
        public UserProfile GetCurrentUserProfile() => currentUserProfile;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            InitializeDefaults();
        }

        private void Start()
        {
            if (autoInitialize)
            {
                StartCoroutine(Initialize());
            }
        }
        #endregion

        #region Initialization
        private void InitializeDefaults()
        {
            // Configurações padrão do Remote Config
            defaultConfigs = new Dictionary<string, object>
            {
                { "premium_price_brl", 19.99 },
                { "premium_price_usd", 4.99 },
                { "free_session_limit", 3 },
                { "enable_ai_features", true },
                { "maintenance_mode", false },
                { "min_app_version", "1.0.0" }
            };
        }

        public IEnumerator Initialize()
        {
            LogInfo("=== Inicializando Firebase ===");

            #if UNITY_EDITOR
            LogWarning("Running in Editor - Firebase features limited");
            #endif

            try
            {
                // 1. Inicializar Firebase App
                LogInfo("Fase 1: Inicializando Firebase App");
                yield return StartCoroutine(InitializeFirebaseApp());

                // 2. Inicializar Authentication
                if (requireAuthentication)
                {
                    LogInfo("Fase 2: Inicializando Authentication");
                    yield return StartCoroutine(InitializeAuthentication());
                }

                // 3. Inicializar Firestore
                LogInfo("Fase 3: Inicializando Firestore");
                yield return StartCoroutine(InitializeFirestore());

                // 4. Inicializar Analytics
                if (enableAnalytics)
                {
                    LogInfo("Fase 4: Inicializando Analytics");
                    InitializeAnalytics();
                }

                // 5. Inicializar Remote Config
                LogInfo("Fase 5: Inicializando Remote Config");
                yield return StartCoroutine(InitializeRemoteConfig());

                // 6. Login automático se necessário
                if (enableAnonymousAuth && !IsUserLoggedIn())
                {
                    LogInfo("Fase 6: Realizando login anônimo");
                    yield return StartCoroutine(SignInAnonymously());
                }

                isInitialized = true;
                LogInfo("✓ Firebase inicializado com sucesso");
                OnInitializationComplete?.Invoke();
            }
            catch (Exception e)
            {
                LogError($"Erro na inicialização do Firebase: {e.Message}");
                isInitialized = false;
            }
        }

        private IEnumerator InitializeFirebaseApp()
        {
            // Placeholder: Inicializar Firebase App
            // Em produção:
            // FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task => {
            //     var dependencyStatus = task.Result;
            //     if (dependencyStatus == DependencyStatus.Available) {
            //         firebaseApp = FirebaseApp.DefaultInstance;
            //     }
            // });

            yield return new WaitForSeconds(0.5f);
            LogInfo("✓ Firebase App inicializado");
        }

        private IEnumerator InitializeAuthentication()
        {
            // Placeholder: Inicializar Firebase Auth
            // auth = FirebaseAuth.DefaultInstance;
            // auth.StateChanged += AuthStateChanged;

            yield return new WaitForSeconds(0.3f);
            isAuthenticationReady = true;
            LogInfo("✓ Authentication inicializado");
        }

        private IEnumerator InitializeFirestore()
        {
            // Placeholder: Inicializar Firestore
            // firestore = FirebaseFirestore.DefaultInstance;

            yield return new WaitForSeconds(0.3f);
            LogInfo("✓ Firestore inicializado");
        }

        private void InitializeAnalytics()
        {
            // Placeholder: Inicializar Analytics
            // FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
            
            LogInfo("✓ Analytics inicializado");
        }

        private IEnumerator InitializeRemoteConfig()
        {
            // Placeholder: Inicializar Remote Config
            // remoteConfig = FirebaseRemoteConfig.DefaultInstance;
            // remoteConfig.SetDefaultsAsync(defaultConfigs);
            
            // Fetch configs
            yield return StartCoroutine(FetchRemoteConfig());
            
            LogInfo("✓ Remote Config inicializado");
        }
        #endregion

        #region Authentication
        public IEnumerator SignInAnonymously()
        {
            if (!isAuthenticationReady)
            {
                LogError("Authentication não está pronto");
                yield break;
            }

            LogInfo("Realizando login anônimo...");

            // Placeholder: Login anônimo
            // var authTask = auth.SignInAnonymouslyAsync();
            // yield return new WaitUntil(() => authTask.IsCompleted);
            
            // if (authTask.IsCompletedSuccessfully) {
            //     currentUserId = authTask.Result.UserId;
            // }

            // Simulação
            yield return new WaitForSeconds(0.5f);
            currentUserId = $"anon_{Guid.NewGuid().ToString().Substring(0, 8)}";
            
            LogInfo($"✓ Login anônimo realizado: {currentUserId}");
            OnAuthenticationChanged?.Invoke(currentUserId);
            
            // Carregar perfil do usuário
            yield return StartCoroutine(LoadUserProfile());
        }

        public IEnumerator SignInWithGoogle()
        {
            LogInfo("Realizando login com Google...");

            // Placeholder: Implementar Google Sign-In
            // Requer Google Play Services e Firebase Auth

            yield return new WaitForSeconds(1f);
            
            LogInfo("✓ Login com Google realizado");
        }

        public IEnumerator SignInWithFacebook()
        {
            LogInfo("Realizando login com Facebook...");

            // Placeholder: Implementar Facebook Login
            // Requer Facebook SDK e Firebase Auth

            yield return new WaitForSeconds(1f);
            
            LogInfo("✓ Login com Facebook realizado");
        }

        public void SignOut()
        {
            LogInfo("Realizando logout...");

            // auth?.SignOut();
            
            currentUserId = null;
            currentUserProfile = null;
            
            OnAuthenticationChanged?.Invoke(null);
            LogInfo("✓ Logout realizado");
        }

        private void AuthStateChanged(object sender, EventArgs eventArgs)
        {
            // Callback quando o estado de autenticação muda
            LogInfo("Estado de autenticação alterado");
        }
        #endregion

        #region User Profile
        public IEnumerator LoadUserProfile()
        {
            if (string.IsNullOrEmpty(currentUserId))
            {
                LogError("Usuário não está logado");
                yield break;
            }

            LogInfo($"Carregando perfil do usuário: {currentUserId}");

            // Placeholder: Carregar do Firestore
            // var docRef = firestore.Collection(userProfileCollection).Document(currentUserId);
            // var snapshot = await docRef.GetSnapshotAsync();

            yield return new WaitForSeconds(0.5f);

            // Verificar se perfil existe
            if (PlayerPrefs.HasKey($"profile_{currentUserId}"))
            {
                // Carregar do cache local
                string json = PlayerPrefs.GetString($"profile_{currentUserId}");
                currentUserProfile = JsonUtility.FromJson<UserProfile>(json);
                LogInfo("✓ Perfil carregado do cache");
            }
            else
            {
                // Criar novo perfil
                currentUserProfile = CreateNewUserProfile();
                yield return StartCoroutine(SaveUserProfile());
                LogInfo("✓ Novo perfil criado");
            }

            OnUserProfileLoaded?.Invoke(currentUserProfile);
        }

        private UserProfile CreateNewUserProfile()
        {
            return new UserProfile
            {
                userId = currentUserId,
                displayName = "Meditador",
                level = 1,
                xp = 0,
                totalSessions = 0,
                totalMinutesMeditated = 0,
                streak = 0,
                isPremium = false,
                createdAt = DateTime.UtcNow,
                lastLoginAt = DateTime.UtcNow,
                preferences = new UserPreferences
                {
                    language = "pt-BR",
                    defaultSessionDuration = 10,
                    enableVoiceGuidance = true,
                    musicVolume = 0.5f,
                    narrationVolume = 0.8f
                }
            };
        }

        public IEnumerator SaveUserProfile()
        {
            if (currentUserProfile == null || string.IsNullOrEmpty(currentUserId))
            {
                LogError("Nenhum perfil para salvar");
                yield break;
            }

            LogInfo("Salvando perfil do usuário...");

            // Salvar localmente
            string json = JsonUtility.ToJson(currentUserProfile);
            PlayerPrefs.SetString($"profile_{currentUserId}", json);
            PlayerPrefs.Save();

            // Placeholder: Salvar no Firestore
            // var docRef = firestore.Collection(userProfileCollection).Document(currentUserId);
            // await docRef.SetAsync(currentUserProfile);

            yield return new WaitForSeconds(0.3f);
            
            LogInfo("✓ Perfil salvo");
        }

        public void UpdateUserXP(int xpGained)
        {
            if (currentUserProfile == null) return;

            currentUserProfile.xp += xpGained;
            
            // Verificar level up
            int newLevel = CalculateLevel(currentUserProfile.xp);
            if (newLevel > currentUserProfile.level)
            {
                currentUserProfile.level = newLevel;
                LogInfo($"🎉 Level Up! Novo nível: {newLevel}");
                // Trigger evento de level up
            }

            StartCoroutine(SaveUserProfile());
        }

        private int CalculateLevel(int xp)
        {
            // Fórmula: XP necessário = level * 100
            return Mathf.FloorToInt(xp / 100f) + 1;
        }

        public bool IsUserPremium()
        {
            return currentUserProfile?.isPremium ?? false;
        }
        #endregion

        #region Session Data
        public IEnumerator SaveSessionMetrics(SessionMetrics metrics)
        {
            if (string.IsNullOrEmpty(currentUserId))
            {
                LogWarning("Usuário não logado - sessão não será sincronizada");
                yield break;
            }

            LogInfo($"Salvando métricas da sessão: {metrics.sessionId}");

            // Atualizar perfil do usuário
            if (currentUserProfile != null)
            {
                currentUserProfile.totalSessions++;
                currentUserProfile.totalMinutesMeditated += metrics.duration / 60f;
                currentUserProfile.lastSessionAt = DateTime.UtcNow;
                
                // Atualizar XP
                UpdateUserXP(metrics.xpEarned);
            }

            // Salvar sessão no Firestore
            // Placeholder: 
            // var docRef = firestore.Collection(sessionsCollection).Document(metrics.sessionId);
            // await docRef.SetAsync(metrics);

            yield return new WaitForSeconds(0.3f);
            
            LogInfo("✓ Métricas de sessão salvas");
        }

        public void SaveSessionData(float duration)
        {
            if (currentUserProfile != null)
            {
                currentUserProfile.totalSessions++;
                currentUserProfile.totalMinutesMeditated += duration / 60f;
                currentUserProfile.lastSessionAt = DateTime.UtcNow;
                
                StartCoroutine(SaveUserProfile());
            }
        }
        #endregion

        #region Analytics
        public void LogEvent(string eventName, Dictionary<string, object> parameters = null)
        {
            if (!enableAnalytics)
            {
                return;
            }

            LogInfo($"Analytics Event: {eventName}");

            // Placeholder: Firebase Analytics
            // FirebaseAnalytics.LogEvent(eventName, parameters);

            // Log local para debug
            if (debugMode && parameters != null)
            {
                foreach (var param in parameters)
                {
                    LogInfo($"  {param.Key}: {param.Value}");
                }
            }
        }

        public void SetUserProperty(string propertyName, string value)
        {
            if (!enableAnalytics)
            {
                return;
            }

            // FirebaseAnalytics.SetUserProperty(propertyName, value);
            LogInfo($"User Property Set: {propertyName} = {value}");
        }
        #endregion

        #region Remote Config
        private IEnumerator FetchRemoteConfig()
        {
            LogInfo("Buscando Remote Config...");

            // Placeholder: Fetch do Firebase
            // var fetchTask = remoteConfig.FetchAsync(TimeSpan.FromSeconds(cacheExpiration));
            // yield return new WaitUntil(() => fetchTask.IsCompleted);
            
            // if (fetchTask.IsCompletedSuccessfully) {
            //     await remoteConfig.ActivateAsync();
            // }

            yield return new WaitForSeconds(0.5f);

            // Carregar configs padrão no cache
            foreach (var config in defaultConfigs)
            {
                remoteConfigCache[config.Key] = config.Value;
            }

            LogInfo("✓ Remote Config atualizado");
        }

        public T GetRemoteConfigValue<T>(string key, T defaultValue)
        {
            if (remoteConfigCache.ContainsKey(key))
            {
                try
                {
                    return (T)Convert.ChangeType(remoteConfigCache[key], typeof(T));
                }
                catch
                {
                    LogWarning($"Erro ao converter config '{key}'");
                }
            }

            return defaultValue;
        }

        public bool IsMaintenanceMode()
        {
            return GetRemoteConfigValue("maintenance_mode", false);
        }

        public string GetMinimumAppVersion()
        {
            return GetRemoteConfigValue("min_app_version", "1.0.0");
        }
        #endregion

        #region Premium Check
        public IEnumerator ValidatePremiumStatus()
        {
            if (string.IsNullOrEmpty(currentUserId))
            {
                yield break;
            }

            LogInfo("Validando status premium...");

            // Verificar no servidor
            // Placeholder para integração com sistema de pagamentos

            yield return new WaitForSeconds(0.5f);

            // Atualizar perfil se necessário
            if (currentUserProfile != null)
            {
                // currentUserProfile.isPremium = validatedStatus;
                yield return StartCoroutine(SaveUserProfile());
            }
        }
        #endregion

        #region Cloud Functions
        public IEnumerator CallCloudFunction(string functionName, Dictionary<string, object> data)
        {
            LogInfo($"Chamando Cloud Function: {functionName}");

            // Placeholder: Chamar Firebase Cloud Function
            // var functions = FirebaseFunctions.DefaultInstance;
            // var callable = functions.GetHttpsCallable(functionName);
            // var result = await callable.CallAsync(data);

            yield return new WaitForSeconds(1f);

            LogInfo($"✓ Cloud Function '{functionName}' executada");
        }
        #endregion

        #region Logging
        private void LogInfo(string message)
        {
            if (debugMode)
            {
                Debug.Log($"[Firebase] {message}");
            }
        }

        private void LogWarning(string message)
        {
            Debug.LogWarning($"[Firebase] {message}");
        }

        private void LogError(string message)
        {
            Debug.LogError($"[Firebase] {message}");
        }
        #endregion
    }

    #region Data Structures
    [Serializable]
    public class UserProfile
    {
        public string userId;
        public string displayName;
        public int level;
        public int xp;
        public int totalSessions;
        public float totalMinutesMeditated;
        public int streak;
        public bool isPremium;
        public DateTime createdAt;
        public DateTime lastLoginAt;
        public DateTime lastSessionAt;
        public UserPreferences preferences;
        public List<string> unlockedAchievements;
    }

    [Serializable]
    public class UserPreferences
    {
        public string language;
        public int defaultSessionDuration;
        public bool enableVoiceGuidance;
        public float musicVolume;
        public float narrationVolume;
        public string favoriteEnvironment;
    }
    #endregion
}
