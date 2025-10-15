// SPDX-License-Identifier: MIT
// ZenVR - GameManager.cs
// Observação: Este código foi escrito para compilar sem SDKs externos.
// Integrações reais (Firebase, XR, Meta Integrity) são habilitadas via símbolos de compilação
// como ZENVR_FIREBASE, ZENVR_XR e ZENVR_META_XR.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using ZenVR.Meditation;
using ZenVR.Networking;
using ZenVR.Security;

namespace ZenVR.Core
{
    public interface IGameManager
    {
        Task InitializeAsync();
        Task LoadSceneAsync(string sceneName);
        void StartSession(MeditationSession session);
        void PauseSession();
        void EndSession();
        void SendAnalytics(AnalyticsEvent analyticsEvent, Dictionary<string, object> data = null);
        IObjectPool ObjectPool { get; }
        IFirebaseManager Firebase { get; }
        IAntiPiracyManager AntiPiracy { get; }
        string CurrentUserId { get; }
    }

    // Eventos de analytics obrigatórios
    public enum AnalyticsEvent
    {
        SessionStarted,
        SessionCompleted,
        SessionAbandoned,
        PremiumConversion,
        PiracyAttemptDetected,
        AIPersonalizationUsed,
        SocialSessionJoined
    }

    // Serviço simples de logging centralizado
    public static class ZenLogger
    {
        public static void Info(string message) => Debug.Log($"[ZenVR][INFO] {message}");
        public static void Warn(string message) => Debug.LogWarning($"[ZenVR][WARN] {message}");
        public static void Error(string message) => Debug.LogError($"[ZenVR][ERROR] {message}");
        public static void Exception(Exception ex, string context = null)
        {
            Debug.LogError($"[ZenVR][EXCEPTION] {context}\n{ex}");
        }
    }

    public interface IObjectPool
    {
        GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null);
        void Release(GameObject instance);
        void Prewarm(GameObject prefab, int count);
    }

    // Pooling genérico para GameObjects
    internal sealed class GameObjectPool : IObjectPool
    {
        private readonly Dictionary<GameObject, Stack<GameObject>> prefabToPool = new();
        private readonly Dictionary<GameObject, GameObject> instanceToPrefab = new();

        public void Prewarm(GameObject prefab, int count)
        {
            if (prefab == null || count <= 0) return;
            EnsurePool(prefab);
            for (int i = 0; i < count; i++)
            {
                var go = UnityEngine.Object.Instantiate(prefab);
                go.SetActive(false);
                prefabToPool[prefab].Push(go);
                instanceToPrefab[go] = prefab;
            }
        }

        public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));
            EnsurePool(prefab);

            GameObject instance = prefabToPool[prefab].Count > 0
                ? prefabToPool[prefab].Pop()
                : UnityEngine.Object.Instantiate(prefab);

            instanceToPrefab[instance] = prefab;
            if (parent != null) instance.transform.SetParent(parent, worldPositionStays: false);
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.SetActive(true);
            return instance;
        }

        public void Release(GameObject instance)
        {
            if (instance == null) return;
            if (!instanceToPrefab.TryGetValue(instance, out var prefab))
            {
                // Objeto não gerenciado pelo pool — destruir para evitar vazamento
                UnityEngine.Object.Destroy(instance);
                return;
            }
            instance.SetActive(false);
            instance.transform.SetParent(null);
            prefabToPool[prefab].Push(instance);
        }

        private void EnsurePool(GameObject prefab)
        {
            if (!prefabToPool.ContainsKey(prefab))
            {
                prefabToPool[prefab] = new Stack<GameObject>();
            }
        }
    }

    // Serviço simples de localização (PT/EN) baseado em SystemLanguage
    public sealed class LocalizationService
    {
        private readonly SystemLanguage systemLanguage;
        private readonly Dictionary<string, (string pt, string en)> table = new();

        public LocalizationService(SystemLanguage language)
        {
            systemLanguage = language;
            // Entradas essenciais usadas no fluxo inicial
            table["SESSION_STARTED"] = ("Sessão iniciada", "Session started");
            table["SESSION_COMPLETED"] = ("Sessão concluída", "Session completed");
            table["SESSION_ABORTED"] = ("Sessão abandonada", "Session abandoned");
        }

        public string T(string key)
        {
            if (!table.TryGetValue(key, out var tuple)) return key;
            return systemLanguage == SystemLanguage.Portuguese ? tuple.pt : tuple.en;
        }
    }

    // GameManager central
    public sealed class GameManager : MonoBehaviour, IGameManager
    {
        public static GameManager Instance { get; private set; }

        [Header("Desempenho")]
        [SerializeField] private int targetFps = 72; // Otimizado para Quest 2
        [SerializeField] private bool disableVSync = true;

        [Header("Referências de Managers (Opcional)")]
        [Tooltip("Componente que implementa IFirebaseManager")] [SerializeField]
        private MonoBehaviour firebaseManagerBehaviour;

        [Tooltip("Componente que implementa IAntiPiracyManager")] [SerializeField]
        private MonoBehaviour antiPiracyManagerBehaviour;

        private IFirebaseManager firebaseManager;
        private IAntiPiracyManager antiPiracyManager;
        private readonly IObjectPool objectPool = new GameObjectPool();
        private LocalizationService localization;

        private MeditationSession currentSession;
        private bool isInitialized;

        public IObjectPool ObjectPool => objectPool;
        public IFirebaseManager Firebase => firebaseManager;
        public IAntiPiracyManager AntiPiracy => antiPiracyManager;
        public string CurrentUserId => firebaseManager?.GetUserId();

        public event Action<MeditationSession> OnSessionStarted;
        public event Action<MeditationSession> OnSessionCompleted;
        public event Action<MeditationSession> OnSessionAbandoned;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (disableVSync)
            {
                QualitySettings.vSyncCount = 0;
            }
            Application.targetFrameRate = targetFps;

            localization = new LocalizationService(Application.systemLanguage);
        }

        private async void Start()
        {
            await InitializeAsync();
        }

        public async Task InitializeAsync()
        {
            if (isInitialized) return;
            try
            {
                ZenLogger.Info("Inicializando GameManager...");

                if (firebaseManagerBehaviour != null)
                {
                    firebaseManager = firebaseManagerBehaviour as IFirebaseManager;
                }
                else
                {
                    // Garante que exista um FirebaseManager no cenário
                    var fb = FindFirstObjectByType<MonoBehaviour>(FindObjectsInactive.Include);
                    if (fb is IFirebaseManager found)
                    {
                        firebaseManager = found;
                    }
                }

                if (antiPiracyManagerBehaviour != null)
                {
                    antiPiracyManager = antiPiracyManagerBehaviour as IAntiPiracyManager;
                }
                else
                {
                    var ap = FindFirstObjectByType<MonoBehaviour>(FindObjectsInactive.Include);
                    if (ap is IAntiPiracyManager foundAp)
                    {
                        antiPiracyManager = foundAp;
                    }
                }

                if (firebaseManager != null)
                {
                    await firebaseManager.InitializeAsync();
                    if (!firebaseManager.IsAuthenticated)
                    {
                        // Autenticação anônima como fallback
                        await firebaseManager.SignInAnonymouslyAsync();
                    }
                }

                isInitialized = true;
                ZenLogger.Info("GameManager inicializado.");
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, "Falha ao inicializar GameManager");
            }
        }

        public async Task LoadSceneAsync(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) throw new ArgumentException("sceneName inválido");
            try
            {
                ZenLogger.Info($"Carregando cena: {sceneName}");
                var tcs = new TaskCompletionSource<bool>();
                var asyncOp = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                if (asyncOp == null)
                {
                    throw new InvalidOperationException($"Falha ao carregar cena {sceneName}");
                }
                asyncOp.completed += _ => tcs.TrySetResult(true);
                await tcs.Task;
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, $"Erro ao carregar cena {sceneName}");
                throw;
            }
        }

        public void StartSession(MeditationSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            currentSession = session;
            currentSession.StartSession();
            OnSessionStarted?.Invoke(currentSession);
            SendAnalytics(AnalyticsEvent.SessionStarted, new Dictionary<string, object>
            {
                {"type", currentSession.type.ToString()},
                {"durationMin", currentSession.duration}
            });
            ZenLogger.Info(localization.T("SESSION_STARTED"));
        }

        public void PauseSession()
        {
            if (currentSession == null) return;
            currentSession.PauseSession();
        }

        public void EndSession()
        {
            if (currentSession == null) return;
            bool completed = currentSession.IsCompleted;
            currentSession.EndSession();

            if (completed)
            {
                OnSessionCompleted?.Invoke(currentSession);
                SendAnalytics(AnalyticsEvent.SessionCompleted, new Dictionary<string, object>
                {
                    {"type", currentSession.type.ToString()},
                    {"durationMin", currentSession.duration}
                });
                ZenLogger.Info(localization.T("SESSION_COMPLETED"));
            }
            else
            {
                OnSessionAbandoned?.Invoke(currentSession);
                SendAnalytics(AnalyticsEvent.SessionAbandoned, new Dictionary<string, object>
                {
                    {"type", currentSession.type.ToString()},
                    {"elapsedSec", currentSession.ElapsedSeconds}
                });
                ZenLogger.Warn(localization.T("SESSION_ABORTED"));
            }

            currentSession = null;
        }

        public async void SendAnalytics(AnalyticsEvent analyticsEvent, Dictionary<string, object> data = null)
        {
            try
            {
                if (firebaseManager != null)
                {
                    await firebaseManager.SendAnalyticsEventAsync(analyticsEvent, data);
                }
                else
                {
                    ZenLogger.Warn($"FirebaseManager indisponível para analytics: {analyticsEvent}");
                }
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, $"Falha ao enviar analytics {analyticsEvent}");
            }
        }
    }
}
