using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace ZenVR.AI
{
    /// <summary>
    /// OpenAIController - Integração com OpenAI GPT-4 para personalização
    /// Gera scripts de meditação personalizados baseados no humor do usuário
    /// </summary>
    public class OpenAIController : MonoBehaviour
    {
        #region Configuration
        [Header("OpenAI Config")]
        [SerializeField] private string apiKey = ""; // Configurar via Remote Config em produção
        [SerializeField] private string apiEndpoint = "https://api.openai.com/v1/chat/completions";
        [SerializeField] private string model = "gpt-4";
        [SerializeField] private int maxTokens = 500;
        [SerializeField] private float temperature = 0.7f;
        
        [Header("Rate Limiting")]
        [SerializeField] private int maxRequestsPerHour = 10;
        [SerializeField] private float requestCooldown = 2f;

        [Header("Caching")]
        [SerializeField] private bool enableCaching = true;
        [SerializeField] private int cacheExpirationHours = 24;

        [Header("Debug")]
        [SerializeField] private bool debugMode = false;

        // Estado
        private int requestsThisHour = 0;
        private DateTime hourStartTime;
        private float lastRequestTime;
        private Dictionary<string, CachedResponse> responseCache = new Dictionary<string, CachedResponse>();

        // Sistema de prompts
        private string systemPrompt = @"Você é um instrutor de meditação experiente e compassivo. 
Seu objetivo é criar experiências de meditação personalizadas que ajudem as pessoas a alcançar 
paz interior e bem-estar mental. Use uma linguagem calma, acolhedora e inspiradora.";

        // Eventos
        public event Action<string> OnResponseReceived;
        public event Action<string> OnError;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            hourStartTime = DateTime.UtcNow;
            
            // Carregar API Key do Remote Config se disponível
            LoadAPIKey();
        }

        private void Update()
        {
            // Reset contador de requisições a cada hora
            if ((DateTime.UtcNow - hourStartTime).TotalHours >= 1)
            {
                requestsThisHour = 0;
                hourStartTime = DateTime.UtcNow;
            }
        }
        #endregion

        #region Initialization
        private void LoadAPIKey()
        {
            // Em produção, carregar do Firebase Remote Config ou arquivo seguro
            if (string.IsNullOrEmpty(apiKey))
            {
                apiKey = PlayerPrefs.GetString("OpenAI_API_Key", "");
            }

            if (string.IsNullOrEmpty(apiKey))
            {
                LogWarning("API Key da OpenAI não configurada!");
            }
        }
        #endregion

        #region Main API Methods
        /// <summary>
        /// Gera um script de meditação personalizado
        /// </summary>
        public async Task<string> GeneratePersonalizedScript(string userMood, int durationMinutes, string meditationType)
        {
            // Validações
            if (!CanMakeRequest())
            {
                LogError("Limite de requisições atingido");
                return GetFallbackScript(meditationType, durationMinutes);
            }

            // Verificar cache
            string cacheKey = GenerateCacheKey(userMood, durationMinutes, meditationType);
            if (enableCaching && TryGetCachedResponse(cacheKey, out string cachedResponse))
            {
                LogInfo("Retornando resposta do cache");
                return cachedResponse;
            }

            // Construir prompt
            string userPrompt = BuildMeditationPrompt(userMood, durationMinutes, meditationType);

            try
            {
                // Fazer requisição
                string response = await MakeChatCompletionRequest(userPrompt);

                // Cachear resposta
                if (enableCaching && !string.IsNullOrEmpty(response))
                {
                    CacheResponse(cacheKey, response);
                }

                OnResponseReceived?.Invoke(response);
                return response;
            }
            catch (Exception e)
            {
                LogError($"Erro na geração do script: {e.Message}");
                OnError?.Invoke(e.Message);
                return GetFallbackScript(meditationType, durationMinutes);
            }
        }

        /// <summary>
        /// Gera sugestão de meditação baseada no humor
        /// </summary>
        public async Task<string> GetMeditationSuggestion(string userMood, List<string> completedSessions)
        {
            if (!CanMakeRequest())
            {
                return GetFallbackSuggestion(userMood);
            }

            string sessionsContext = completedSessions.Count > 0 
                ? $"Sessões já completadas: {string.Join(", ", completedSessions)}" 
                : "Primeira sessão";

            string userPrompt = $@"
Usuário está se sentindo: {userMood}
{sessionsContext}

Sugira UMA técnica de meditação apropriada (máximo 2 frases curtas).
Seja direto e específico.";

            try
            {
                string response = await MakeChatCompletionRequest(userPrompt);
                return response;
            }
            catch (Exception e)
            {
                LogError($"Erro ao obter sugestão: {e.Message}");
                return GetFallbackSuggestion(userMood);
            }
        }

        /// <summary>
        /// Analisa o progresso do usuário e fornece feedback
        /// </summary>
        public async Task<string> GenerateProgressFeedback(int totalSessions, float totalMinutes, int streak)
        {
            if (!CanMakeRequest())
            {
                return GetGenericProgressFeedback(totalSessions, streak);
            }

            string userPrompt = $@"
Estatísticas do meditador:
- Total de sessões: {totalSessions}
- Minutos totais: {totalMinutes:F0}
- Sequência atual: {streak} dias

Forneça um feedback motivacional curto (2-3 frases) sobre o progresso.
Seja encorajador e específico.";

            try
            {
                string response = await MakeChatCompletionRequest(userPrompt);
                return response;
            }
            catch (Exception e)
            {
                LogError($"Erro ao gerar feedback: {e.Message}");
                return GetGenericProgressFeedback(totalSessions, streak);
            }
        }
        #endregion

        #region API Communication
        private async Task<string> MakeChatCompletionRequest(string userPrompt)
        {
            // Validar cooldown
            if (Time.realtimeSinceStartup - lastRequestTime < requestCooldown)
            {
                await Task.Delay((int)((requestCooldown - (Time.realtimeSinceStartup - lastRequestTime)) * 1000));
            }

            // Construir request body
            ChatCompletionRequest request = new ChatCompletionRequest
            {
                model = model,
                messages = new List<ChatMessage>
                {
                    new ChatMessage { role = "system", content = systemPrompt },
                    new ChatMessage { role = "user", content = userPrompt }
                },
                max_tokens = maxTokens,
                temperature = temperature
            };

            string jsonRequest = JsonUtility.ToJson(request);
            
            LogInfo($"Enviando requisição para OpenAI...");
            if (debugMode)
            {
                LogInfo($"Prompt: {userPrompt}");
            }

            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonRequest);

            using (UnityWebRequest www = new UnityWebRequest(apiEndpoint, "POST"))
            {
                www.uploadHandler = new UploadHandlerRaw(bodyRaw);
                www.downloadHandler = new DownloadHandlerBuffer();
                www.SetRequestHeader("Content-Type", "application/json");
                www.SetRequestHeader("Authorization", $"Bearer {apiKey}");
                www.timeout = 30;

                var operation = www.SendWebRequest();
                
                while (!operation.isDone)
                {
                    await Task.Yield();
                }

                lastRequestTime = Time.realtimeSinceStartup;
                requestsThisHour++;

                if (www.result == UnityWebRequest.Result.Success)
                {
                    string responseText = www.downloadHandler.text;
                    ChatCompletionResponse response = JsonUtility.FromJson<ChatCompletionResponse>(responseText);

                    if (response.choices != null && response.choices.Length > 0)
                    {
                        string content = response.choices[0].message.content;
                        LogInfo("✓ Resposta recebida da OpenAI");
                        
                        if (debugMode)
                        {
                            LogInfo($"Resposta: {content}");
                        }

                        return content.Trim();
                    }
                    else
                    {
                        throw new Exception("Resposta vazia da API");
                    }
                }
                else
                {
                    string error = $"Erro na requisição: {www.error}\n{www.downloadHandler.text}";
                    throw new Exception(error);
                }
            }
        }
        #endregion

        #region Prompt Building
        private string BuildMeditationPrompt(string userMood, int durationMinutes, string meditationType)
        {
            return $@"
Crie um script de meditação guiada com as seguintes características:

Humor do usuário: {userMood}
Duração: {durationMinutes} minutos
Tipo: {meditationType}

Requisitos:
1. Estruture o script em 3 partes: Introdução (15%), Prática Principal (70%), Encerramento (15%)
2. Use linguagem calma e acolhedora
3. Inclua pausas apropriadas [PAUSA 3s] [PAUSA 5s]
4. Adapte o tom ao humor relatado
5. Seja específico com as instruções de respiração ou técnica

Forneça APENAS o script, sem explicações adicionais.";
        }
        #endregion

        #region Rate Limiting
        private bool CanMakeRequest()
        {
            if (string.IsNullOrEmpty(apiKey))
            {
                LogWarning("API Key não configurada");
                return false;
            }

            if (requestsThisHour >= maxRequestsPerHour)
            {
                LogWarning($"Limite de requisições atingido ({maxRequestsPerHour}/hora)");
                return false;
            }

            if (Time.realtimeSinceStartup - lastRequestTime < requestCooldown)
            {
                LogInfo("Aguardando cooldown...");
                return false;
            }

            return true;
        }
        #endregion

        #region Caching
        private string GenerateCacheKey(string mood, int duration, string type)
        {
            return $"{mood}_{duration}_{type}".ToLower();
        }

        private bool TryGetCachedResponse(string key, out string response)
        {
            if (responseCache.TryGetValue(key, out CachedResponse cached))
            {
                TimeSpan age = DateTime.UtcNow - cached.timestamp;
                if (age.TotalHours < cacheExpirationHours)
                {
                    response = cached.content;
                    return true;
                }
                else
                {
                    // Cache expirado
                    responseCache.Remove(key);
                }
            }

            response = null;
            return false;
        }

        private void CacheResponse(string key, string content)
        {
            responseCache[key] = new CachedResponse
            {
                content = content,
                timestamp = DateTime.UtcNow
            };

            // Limitar tamanho do cache
            if (responseCache.Count > 50)
            {
                ClearOldCache();
            }
        }

        private void ClearOldCache()
        {
            List<string> keysToRemove = new List<string>();
            DateTime cutoffTime = DateTime.UtcNow.AddHours(-cacheExpirationHours);

            foreach (var kvp in responseCache)
            {
                if (kvp.Value.timestamp < cutoffTime)
                {
                    keysToRemove.Add(kvp.Key);
                }
            }

            foreach (string key in keysToRemove)
            {
                responseCache.Remove(key);
            }

            LogInfo($"Cache limpo: {keysToRemove.Count} entradas removidas");
        }
        #endregion

        #region Fallback Responses
        private string GetFallbackScript(string type, int duration)
        {
            // Scripts pré-definidos como fallback
            Dictionary<string, string> fallbackScripts = new Dictionary<string, string>
            {
                ["GuidedMeditation"] = @"Bem-vindo a esta sessão de meditação. [PAUSA 2s]
                
Encontre uma posição confortável e feche suavemente os olhos. [PAUSA 3s]

Comece trazendo sua atenção para a respiração natural do seu corpo. [PAUSA 5s]

Observe o ar entrando e saindo, sem tentar controlar. [PAUSA 5s]

Se sua mente vagar, gentilmente traga sua atenção de volta à respiração. [PAUSA 10s]

Continue respirando naturalmente, cultivando presença no momento presente. [PAUSA 30s]

Aos poucos, comece a trazer movimento para os dedos e mãos. [PAUSA 3s]

Quando estiver pronto, abra suavemente os olhos. [PAUSA 2s]

Parabéns por dedicar este tempo para si mesmo.",

                ["BreathingExercise"] = @"Vamos praticar a respiração consciente. [PAUSA 2s]

Inspire profundamente pelo nariz contando até 4... [PAUSA 5s]

Segure o ar contando até 4... [PAUSA 5s]

Expire lentamente pela boca contando até 6... [PAUSA 7s]

Vamos repetir este ciclo. Continue no seu ritmo. [PAUSA 30s]

Sinta a calma se espalhando pelo seu corpo. [PAUSA 3s]

Retorne gradualmente à respiração natural.",

                ["Mindfulness"] = @"Vamos praticar a atenção plena neste momento. [PAUSA 3s]

Observe os sons ao seu redor, sem julgá-los. [PAUSA 10s]

Note as sensações no seu corpo, da cabeça aos pés. [PAUSA 10s]

Perceba os pensamentos surgindo e passando como nuvens. [PAUSA 10s]

Simplesmente esteja presente, aqui e agora. [PAUSA 20s]

Gentilmente retorne sua atenção ao ambiente ao seu redor."
            };

            return fallbackScripts.ContainsKey(type) 
                ? fallbackScripts[type] 
                : fallbackScripts["GuidedMeditation"];
        }

        private string GetFallbackSuggestion(string mood)
        {
            Dictionary<string, string> suggestions = new Dictionary<string, string>
            {
                ["ansioso"] = "Recomendo uma sessão de respiração profunda para acalmar o sistema nervoso.",
                ["estressado"] = "Sugiro um body scan de 10 minutos para relaxar tensões físicas.",
                ["triste"] = "Uma meditação de autocompaixão pode ajudar a acolher suas emoções.",
                ["cansado"] = "Experimente uma meditação guiada suave focada em relaxamento profundo.",
                ["neutro"] = "Uma prática de mindfulness geral seria ideal para começar."
            };

            string moodLower = mood.ToLower();
            foreach (var kvp in suggestions)
            {
                if (moodLower.Contains(kvp.Key))
                {
                    return kvp.Value;
                }
            }

            return suggestions["neutro"];
        }

        private string GetGenericProgressFeedback(int sessions, int streak)
        {
            if (sessions < 5)
            {
                return "Você está no começo de uma jornada transformadora! Continue praticando regularmente.";
            }
            else if (sessions < 20)
            {
                return $"Parabéns por completar {sessions} sessões! Você está construindo um hábito saudável.";
            }
            else if (streak >= 7)
            {
                return $"Incrível! {streak} dias consecutivos de prática. Sua dedicação é inspiradora!";
            }
            else
            {
                return $"{sessions} sessões completadas! Você está fazendo progresso real no seu caminho de bem-estar.";
            }
        }
        #endregion

        #region Logging
        private void LogInfo(string message)
        {
            if (debugMode)
            {
                Debug.Log($"[OpenAI] {message}");
            }
        }

        private void LogWarning(string message)
        {
            Debug.LogWarning($"[OpenAI] {message}");
        }

        private void LogError(string message)
        {
            Debug.LogError($"[OpenAI] {message}");
        }
        #endregion
    }

    #region Data Structures
    [Serializable]
    public class ChatCompletionRequest
    {
        public string model;
        public List<ChatMessage> messages;
        public int max_tokens;
        public float temperature;
    }

    [Serializable]
    public class ChatMessage
    {
        public string role; // "system", "user", "assistant"
        public string content;
    }

    [Serializable]
    public class ChatCompletionResponse
    {
        public string id;
        public string @object;
        public long created;
        public string model;
        public Choice[] choices;
        public Usage usage;
    }

    [Serializable]
    public class Choice
    {
        public int index;
        public ChatMessage message;
        public string finish_reason;
    }

    [Serializable]
    public class Usage
    {
        public int prompt_tokens;
        public int completion_tokens;
        public int total_tokens;
    }

    [Serializable]
    public class CachedResponse
    {
        public string content;
        public DateTime timestamp;
    }
    #endregion
}
