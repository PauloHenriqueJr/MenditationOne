using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZenVR.Core;
using ZenVR.AI;

namespace ZenVR.Meditation
{
    /// <summary>
    /// MeditationSession - Controla sessões de meditação
    /// Inclui tracking de respiração, integração com IA e analytics
    /// </summary>
    public class MeditationSession : MonoBehaviour
    {
        #region Enums
        public enum MeditationType
        {
            GuidedMeditation,      // Meditação guiada com narração
            BreathingExercise,     // Exercício de respiração
            BodyScan,              // Escaneamento corporal
            Mindfulness,           // Atenção plena
            Visualization,         // Visualização guiada
            MantraMeditation,      // Meditação com mantra
            MovingMeditation       // Meditação em movimento
        }

        public enum SessionState
        {
            NotStarted,
            Introduction,
            Active,
            Paused,
            CoolDown,
            Completed,
            Abandoned
        }

        public enum DifficultyLevel
        {
            Beginner,      // 5-10 minutos
            Intermediate,  // 10-20 minutos
            Advanced,      // 20-30 minutos
            Expert         // 30+ minutos
        }
        #endregion

        #region Properties
        [Header("Configuração da Sessão")]
        [SerializeField] private string sessionId;
        [SerializeField] private string sessionName = "Sessão de Meditação";
        [SerializeField] private MeditationType type = MeditationType.GuidedMeditation;
        [SerializeField] private DifficultyLevel difficulty = DifficultyLevel.Beginner;
        [SerializeField] private float duration = 600f; // 10 minutos padrão
        
        [Header("Áudio")]
        [SerializeField] private AudioClip backgroundMusic;
        [SerializeField] private AudioClip introNarration;
        [SerializeField] private AudioClip outroNarration;
        [SerializeField] private List<AudioClip> guidanceClips;
        [SerializeField] private float musicVolume = 0.5f;
        [SerializeField] private float narrationVolume = 0.8f;

        [Header("Ambiente Visual")]
        [SerializeField] private string environmentScene = "ForestAmbient";
        [SerializeField] private bool useParticleEffects = true;
        [SerializeField] private Color ambientLightColor = new Color(0.8f, 0.9f, 1f);
        
        [Header("IA e Personalização")]
        [SerializeField] private bool useAIPersonalization = false;
        [SerializeField] private string aiPersonalizationPrompt;
        [SerializeField] private bool useVoiceNarration = true;
        [SerializeField] private string narratorVoiceId = "elevenlabs_default";

        [Header("Tracking")]
        [SerializeField] private bool trackBreathing = true;
        [SerializeField] private bool trackHeartRate = false;
        [SerializeField] private bool trackMovement = true;
        [SerializeField] private float breathingGuideRate = 4f; // 4 segundos por ciclo

        [Header("Recompensas")]
        [SerializeField] private int xpReward = 50;
        [SerializeField] private int bonusXPForStreak = 25;
        [SerializeField] private List<string> achievementIds;

        // Estado interno
        private SessionState currentState = SessionState.NotStarted;
        private float sessionStartTime;
        private float sessionElapsedTime;
        private float pausedTime;
        private bool isPremiumContent = false;
        
        // Componentes
        private AudioManager audioManager;
        private OpenAIController aiController;
        private BreathingTracker breathingTracker;
        private FirebaseManager firebaseManager;
        
        // Métricas
        private int breathCycles = 0;
        private float averageBreathRate = 0f;
        private float calmScore = 0f;
        private List<float> breathRateHistory = new List<float>();
        
        // Eventos
        public event Action<SessionState> OnStateChanged;
        public event Action<float> OnProgressUpdated;
        public event Action<SessionMetrics> OnSessionCompleted;
        public event Action OnSessionAbandoned;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            sessionId = Guid.NewGuid().ToString();
            InitializeComponents();
        }

        private void Start()
        {
            ValidateConfiguration();
        }

        private void Update()
        {
            if (currentState == SessionState.Active)
            {
                UpdateSession();
            }
        }

        private void OnDestroy()
        {
            CleanupSession();
        }
        #endregion

        #region Initialization
        private void InitializeComponents()
        {
            // Obter referências aos managers
            audioManager = GameManager.Instance?.GetAudioManager();
            firebaseManager = GameManager.Instance?.GetFirebaseManager();
            
            // Criar BreathingTracker se necessário
            if (trackBreathing)
            {
                breathingTracker = gameObject.AddComponent<BreathingTracker>();
                breathingTracker.OnBreathCycleCompleted += HandleBreathCycleCompleted;
            }

            // Inicializar AI Controller se personalização estiver ativa
            if (useAIPersonalization)
            {
                aiController = FindObjectOfType<OpenAIController>();
                if (aiController == null)
                {
                    GameObject aiObj = new GameObject("OpenAIController");
                    aiController = aiObj.AddComponent<OpenAIController>();
                }
            }
        }

        private void ValidateConfiguration()
        {
            if (duration <= 0)
            {
                LogWarning("Duração inválida, usando 10 minutos padrão");
                duration = 600f;
            }

            if (string.IsNullOrEmpty(sessionName))
            {
                sessionName = $"Sessão {type}";
            }

            LogInfo($"Sessão configurada: {sessionName} ({duration / 60f:F1} min)");
        }
        #endregion

        #region Session Control
        public void StartSession()
        {
            if (currentState != SessionState.NotStarted)
            {
                LogWarning("Sessão já iniciada!");
                return;
            }

            StartCoroutine(StartSessionCoroutine());
        }

        private IEnumerator StartSessionCoroutine()
        {
            LogInfo("=== Iniciando Sessão de Meditação ===");

            // 1. Verificar premium se necessário
            if (isPremiumContent && !IsUserPremium())
            {
                LogWarning("Conteúdo premium - usuário não tem acesso");
                ShowPremiumPrompt();
                yield break;
            }

            // 2. Preparar ambiente
            ChangeState(SessionState.Introduction);
            yield return StartCoroutine(PrepareEnvironment());

            // 3. Personalizar com IA se habilitado
            if (useAIPersonalization && aiController != null)
            {
                LogInfo("Gerando personalização via IA...");
                yield return StartCoroutine(PersonalizeSession());
            }

            // 4. Introdução
            yield return StartCoroutine(PlayIntroduction());

            // 5. Iniciar sessão ativa
            sessionStartTime = Time.time;
            sessionElapsedTime = 0f;
            ChangeState(SessionState.Active);

            // 6. Iniciar tracking
            StartTracking();

            // 7. Iniciar música de fundo
            PlayBackgroundMusic();

            // 8. Registrar início no analytics
            RecordSessionStart();

            LogInfo("✓ Sessão iniciada com sucesso");
        }

        public void PauseSession()
        {
            if (currentState != SessionState.Active)
            {
                LogWarning("Sessão não está ativa!");
                return;
            }

            ChangeState(SessionState.Paused);
            pausedTime = Time.time;
            
            // Pausar áudio
            if (audioManager != null)
            {
                audioManager.PauseMusic();
            }

            // Pausar tracking
            if (breathingTracker != null)
            {
                breathingTracker.enabled = false;
            }

            LogInfo("Sessão pausada");
        }

        public void ResumeSession()
        {
            if (currentState != SessionState.Paused)
            {
                LogWarning("Sessão não está pausada!");
                return;
            }

            ChangeState(SessionState.Active);
            
            // Resumir áudio
            if (audioManager != null)
            {
                audioManager.ResumeMusic();
            }

            // Resumir tracking
            if (breathingTracker != null)
            {
                breathingTracker.enabled = true;
            }

            LogInfo("Sessão retomada");
        }

        public void EndSession()
        {
            if (currentState == SessionState.Completed || currentState == SessionState.NotStarted)
            {
                return;
            }

            StartCoroutine(EndSessionCoroutine());
        }

        private IEnumerator EndSessionCoroutine()
        {
            LogInfo("Finalizando sessão...");

            // 1. Transição para cool-down
            ChangeState(SessionState.CoolDown);
            
            // 2. Parar tracking
            StopTracking();
            
            // 3. Fade out da música
            if (audioManager != null)
            {
                audioManager.FadeOutMusic(3f);
            }

            // 4. Tocar narração de encerramento
            if (outroNarration != null)
            {
                yield return StartCoroutine(PlayNarration(outroNarration));
            }

            // 5. Calcular métricas
            SessionMetrics metrics = CalculateMetrics();

            // 6. Salvar progresso
            yield return StartCoroutine(SaveSessionProgress(metrics));

            // 7. Concluir
            ChangeState(SessionState.Completed);
            OnSessionCompleted?.Invoke(metrics);

            LogInfo($"✓ Sessão concluída! XP ganho: {metrics.xpEarned}");
        }

        public void AbandonSession()
        {
            LogInfo("Sessão abandonada pelo usuário");
            
            StopTracking();
            RecordSessionAbandon();
            
            ChangeState(SessionState.Abandoned);
            OnSessionAbandoned?.Invoke();
        }
        #endregion

        #region Session Update
        private void UpdateSession()
        {
            // Atualizar tempo decorrido
            sessionElapsedTime = Time.time - sessionStartTime;
            
            // Calcular progresso
            float progress = Mathf.Clamp01(sessionElapsedTime / duration);
            OnProgressUpdated?.Invoke(progress);

            // Verificar se chegou ao fim
            if (sessionElapsedTime >= duration)
            {
                EndSession();
                return;
            }

            // Atualizar calm score baseado em respiração
            if (breathingTracker != null)
            {
                UpdateCalmScore();
            }

            // Tocar clipes de orientação em momentos específicos
            CheckGuidanceClips();
        }

        private void UpdateCalmScore()
        {
            if (breathRateHistory.Count > 0)
            {
                float targetRate = breathingGuideRate;
                float currentRate = breathRateHistory[breathRateHistory.Count - 1];
                float deviation = Mathf.Abs(currentRate - targetRate);
                
                // Score de 0 a 100
                calmScore = Mathf.Clamp(100f - (deviation * 20f), 0f, 100f);
            }
        }

        private void CheckGuidanceClips()
        {
            if (guidanceClips == null || guidanceClips.Count == 0) return;

            // Tocar clipes em intervalos específicos
            float interval = duration / (guidanceClips.Count + 1);
            int clipIndex = Mathf.FloorToInt(sessionElapsedTime / interval) - 1;

            if (clipIndex >= 0 && clipIndex < guidanceClips.Count)
            {
                // Verificar se ainda não tocou
                if (!HasPlayedGuidanceClip(clipIndex))
                {
                    PlayGuidanceClip(guidanceClips[clipIndex]);
                    MarkGuidanceClipPlayed(clipIndex);
                }
            }
        }
        #endregion

        #region Audio Management
        private void PlayBackgroundMusic()
        {
            if (audioManager != null && backgroundMusic != null)
            {
                audioManager.PlayMusic(backgroundMusic, musicVolume, loop: true);
            }
        }

        private IEnumerator PlayIntroduction()
        {
            if (introNarration != null)
            {
                yield return StartCoroutine(PlayNarration(introNarration));
            }
            else
            {
                yield return new WaitForSeconds(2f);
            }
        }

        private IEnumerator PlayNarration(AudioClip clip)
        {
            if (audioManager != null && clip != null)
            {
                audioManager.PlayNarration(clip, narrationVolume);
                yield return new WaitForSeconds(clip.length);
            }
        }

        private void PlayGuidanceClip(AudioClip clip)
        {
            if (audioManager != null && clip != null)
            {
                audioManager.PlayNarration(clip, narrationVolume);
            }
        }

        private HashSet<int> playedGuidanceClips = new HashSet<int>();

        private bool HasPlayedGuidanceClip(int index)
        {
            return playedGuidanceClips.Contains(index);
        }

        private void MarkGuidanceClipPlayed(int index)
        {
            playedGuidanceClips.Add(index);
        }
        #endregion

        #region Environment Setup
        private IEnumerator PrepareEnvironment()
        {
            LogInfo($"Preparando ambiente: {environmentScene}");
            
            // Carregar cena de ambiente se necessário
            // yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(environmentScene, UnityEngine.SceneManagement.LoadSceneMode.Additive);
            
            // Configurar iluminação
            RenderSettings.ambientLight = ambientLightColor;
            
            // Ativar efeitos de partículas
            if (useParticleEffects)
            {
                EnableParticleEffects();
            }

            yield return new WaitForSeconds(0.5f);
        }

        private void EnableParticleEffects()
        {
            // Ativar sistemas de partículas no ambiente
            ParticleSystem[] particles = FindObjectsOfType<ParticleSystem>();
            foreach (var ps in particles)
            {
                ps.Play();
            }
        }
        #endregion

        #region AI Personalization
        private IEnumerator PersonalizeSession()
        {
            if (aiController == null) yield break;

            // Obter estado emocional do usuário
            string userMood = GetUserMood();
            int sessionDurationMinutes = Mathf.RoundToInt(duration / 60f);

            // Gerar script personalizado
            var scriptTask = aiController.GeneratePersonalizedScript(userMood, sessionDurationMinutes, type.ToString());
            yield return new WaitUntil(() => scriptTask.IsCompleted);

            if (scriptTask.IsCompletedSuccessfully)
            {
                string personalizedScript = scriptTask.Result;
                LogInfo("Script personalizado gerado com sucesso");
                
                // Aplicar personalização (ajustar narração, música, etc)
                ApplyPersonalization(personalizedScript);
            }
            else
            {
                LogWarning("Falha ao gerar personalização via IA");
            }
        }

        private void ApplyPersonalization(string script)
        {
            // Aplicar ajustes baseados no script da IA
            aiPersonalizationPrompt = script;
            
            // TODO: Gerar narração via ElevenLabs se necessário
        }

        private string GetUserMood()
        {
            // Obter do MoodDetector ou input do usuário
            return PlayerPrefs.GetString("CurrentMood", "neutro");
        }
        #endregion

        #region Breathing Tracking
        private void StartTracking()
        {
            if (breathingTracker != null)
            {
                breathingTracker.StartTracking(breathingGuideRate);
            }
        }

        private void StopTracking()
        {
            if (breathingTracker != null)
            {
                breathingTracker.StopTracking();
            }
        }

        private void HandleBreathCycleCompleted(float cycleTime)
        {
            breathCycles++;
            breathRateHistory.Add(cycleTime);
            
            // Calcular média
            averageBreathRate = 0f;
            foreach (float rate in breathRateHistory)
            {
                averageBreathRate += rate;
            }
            averageBreathRate /= breathRateHistory.Count;

            LogInfo($"Ciclo de respiração: {breathCycles} (taxa: {cycleTime:F2}s)");
        }
        #endregion

        #region Metrics Calculation
        private SessionMetrics CalculateMetrics()
        {
            SessionMetrics metrics = new SessionMetrics
            {
                sessionId = sessionId,
                type = type.ToString(),
                duration = sessionElapsedTime,
                completionRate = (sessionElapsedTime / duration) * 100f,
                breathCycles = breathCycles,
                averageBreathRate = averageBreathRate,
                calmScore = calmScore,
                xpEarned = CalculateXP(),
                timestamp = DateTime.UtcNow
            };

            return metrics;
        }

        private int CalculateXP()
        {
            int totalXP = xpReward;

            // Bonus por completar 100%
            if (sessionElapsedTime >= duration)
            {
                totalXP += 25;
            }

            // Bonus por streak
            if (HasActiveStreak())
            {
                totalXP += bonusXPForStreak;
            }

            // Bonus por calm score alto
            if (calmScore > 80f)
            {
                totalXP += 15;
            }

            return totalXP;
        }

        private bool HasActiveStreak()
        {
            string lastSessionDate = PlayerPrefs.GetString("LastSessionDate", "");
            if (string.IsNullOrEmpty(lastSessionDate)) return false;

            DateTime lastDate = DateTime.Parse(lastSessionDate);
            TimeSpan diff = DateTime.Now - lastDate;
            
            return diff.TotalDays <= 1;
        }
        #endregion

        #region Data Persistence
        private IEnumerator SaveSessionProgress(SessionMetrics metrics)
        {
            LogInfo("Salvando progresso...");

            // Salvar localmente
            SaveLocalProgress(metrics);

            // Salvar no Firebase
            if (firebaseManager != null && firebaseManager.IsInitialized)
            {
                yield return StartCoroutine(firebaseManager.SaveSessionMetrics(metrics));
            }

            // Atualizar streak
            UpdateStreak();

            // Verificar conquistas
            CheckAchievements(metrics);

            LogInfo("✓ Progresso salvo");
        }

        private void SaveLocalProgress(SessionMetrics metrics)
        {
            int totalSessions = PlayerPrefs.GetInt("TotalSessions", 0);
            totalSessions++;
            PlayerPrefs.SetInt("TotalSessions", totalSessions);

            float totalMinutes = PlayerPrefs.GetFloat("TotalMinutesMeditated", 0f);
            totalMinutes += sessionElapsedTime / 60f;
            PlayerPrefs.SetFloat("TotalMinutesMeditated", totalMinutes);

            PlayerPrefs.SetString("LastSessionDate", DateTime.Now.ToString("O"));
            PlayerPrefs.Save();
        }

        private void UpdateStreak()
        {
            int currentStreak = PlayerPrefs.GetInt("MeditationStreak", 0);
            currentStreak++;
            PlayerPrefs.SetInt("MeditationStreak", currentStreak);

            int longestStreak = PlayerPrefs.GetInt("LongestStreak", 0);
            if (currentStreak > longestStreak)
            {
                PlayerPrefs.SetInt("LongestStreak", currentStreak);
            }

            PlayerPrefs.Save();
        }

        private void CheckAchievements(SessionMetrics metrics)
        {
            // Verificar conquistas baseadas nas métricas
            // TODO: Implementar sistema de conquistas
        }
        #endregion

        #region Analytics
        private void RecordSessionStart()
        {
            if (firebaseManager != null)
            {
                Dictionary<string, object> parameters = new Dictionary<string, object>
                {
                    { "session_id", sessionId },
                    { "type", type.ToString() },
                    { "duration_planned", duration },
                    { "premium", isPremiumContent },
                    { "ai_personalization", useAIPersonalization }
                };

                firebaseManager.LogEvent("session_started", parameters);
            }
        }

        private void RecordSessionAbandon()
        {
            if (firebaseManager != null)
            {
                Dictionary<string, object> parameters = new Dictionary<string, object>
                {
                    { "session_id", sessionId },
                    { "elapsed_time", sessionElapsedTime },
                    { "completion_rate", (sessionElapsedTime / duration) * 100f }
                };

                firebaseManager.LogEvent("session_abandoned", parameters);
            }
        }
        #endregion

        #region State Management
        private void ChangeState(SessionState newState)
        {
            if (currentState == newState) return;

            LogInfo($"Estado: {currentState} → {newState}");
            currentState = newState;
            OnStateChanged?.Invoke(newState);
        }

        public SessionState GetCurrentState()
        {
            return currentState;
        }
        #endregion

        #region Premium Check
        private bool IsUserPremium()
        {
            if (firebaseManager != null)
            {
                return firebaseManager.IsUserPremium();
            }
            return false;
        }

        private void ShowPremiumPrompt()
        {
            // TODO: Mostrar UI de upgrade premium
            LogInfo("Mostrando prompt de upgrade premium");
        }

        public void SetPremiumContent(bool isPremium)
        {
            isPremiumContent = isPremium;
        }
        #endregion

        #region Cleanup
        private void CleanupSession()
        {
            if (breathingTracker != null)
            {
                breathingTracker.OnBreathCycleCompleted -= HandleBreathCycleCompleted;
            }

            playedGuidanceClips.Clear();
            breathRateHistory.Clear();
        }
        #endregion

        #region Public Getters
        public string GetSessionId() => sessionId;
        public float GetProgress() => Mathf.Clamp01(sessionElapsedTime / duration);
        public float GetElapsedTime() => sessionElapsedTime;
        public float GetRemainingTime() => Mathf.Max(0, duration - sessionElapsedTime);
        public int GetBreathCycles() => breathCycles;
        public float GetCalmScore() => calmScore;
        #endregion

        #region Logging
        private void LogInfo(string message)
        {
            Debug.Log($"[MeditationSession] {message}");
        }

        private void LogWarning(string message)
        {
            Debug.LogWarning($"[MeditationSession] {message}");
        }

        private void LogError(string message)
        {
            Debug.LogError($"[MeditationSession] {message}");
        }
        #endregion
    }

    /// <summary>
    /// Estrutura de dados para métricas de sessão
    /// </summary>
    [Serializable]
    public class SessionMetrics
    {
        public string sessionId;
        public string type;
        public float duration;
        public float completionRate;
        public int breathCycles;
        public float averageBreathRate;
        public float calmScore;
        public int xpEarned;
        public DateTime timestamp;
    }
}
