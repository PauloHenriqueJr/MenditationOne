# 📚 API Documentation - ZenVR

> Documentação completa das integrações de API externas do ZenVR

## Índice

1. [OpenAI GPT-4 API](#openai-gpt-4-api)
2. [ElevenLabs Text-to-Speech API](#elevenlabs-text-to-speech-api)
3. [Firebase Services](#firebase-services)
4. [Meta Platform Integrity API](#meta-platform-integrity-api)
5. [Mirror Networking](#mirror-networking)
6. [Limites e Quotas](#limites-e-quotas)

---

## 🤖 OpenAI GPT-4 API

### Visão Geral

Usada para gerar scripts de meditação personalizados baseados no humor e contexto do usuário.

### Configuração

```csharp
// OpenAIController.cs
private string apiKey = "sk-your-key-here";
private string apiEndpoint = "https://api.openai.com/v1/chat/completions";
private string model = "gpt-4";
```

### Endpoints Utilizados

#### 1. Chat Completions

**Endpoint**: `POST https://api.openai.com/v1/chat/completions`

**Headers**:
```http
Content-Type: application/json
Authorization: Bearer {API_KEY}
```

**Request Body**:
```json
{
  "model": "gpt-4",
  "messages": [
    {
      "role": "system",
      "content": "Você é um instrutor de meditação experiente..."
    },
    {
      "role": "user",
      "content": "Crie uma meditação de 10 minutos para ansiedade"
    }
  ],
  "max_tokens": 500,
  "temperature": 0.7
}
```

**Response**:
```json
{
  "id": "chatcmpl-123",
  "object": "chat.completion",
  "created": 1677652288,
  "model": "gpt-4",
  "choices": [{
    "index": 0,
    "message": {
      "role": "assistant",
      "content": "Bem-vindo a esta sessão de meditação..."
    },
    "finish_reason": "stop"
  }],
  "usage": {
    "prompt_tokens": 56,
    "completion_tokens": 423,
    "total_tokens": 479
  }
}
```

### Implementação no Código

```csharp
public async Task<string> GeneratePersonalizedScript(
    string userMood, 
    int durationMinutes, 
    string meditationType)
{
    var request = new ChatCompletionRequest
    {
        model = "gpt-4",
        messages = new List<ChatMessage>
        {
            new ChatMessage 
            { 
                role = "system", 
                content = systemPrompt 
            },
            new ChatMessage 
            { 
                role = "user", 
                content = BuildMeditationPrompt(userMood, durationMinutes, meditationType)
            }
        },
        max_tokens = 500,
        temperature = 0.7f
    };

    string jsonRequest = JsonUtility.ToJson(request);
    byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonRequest);

    using (UnityWebRequest www = new UnityWebRequest(apiEndpoint, "POST"))
    {
        www.uploadHandler = new UploadHandlerRaw(bodyRaw);
        www.downloadHandler = new DownloadHandlerBuffer();
        www.SetRequestHeader("Content-Type", "application/json");
        www.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        
        await www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            ChatCompletionResponse response = JsonUtility.FromJson<ChatCompletionResponse>(www.downloadHandler.text);
            return response.choices[0].message.content;
        }
        else
        {
            throw new Exception($"Erro: {www.error}");
        }
    }
}
```

### Rate Limits

- **RPM** (Requests per Minute): 3,500
- **TPM** (Tokens per Minute): 90,000
- **Timeout**: 30 segundos

### Custos Estimados

| Model | Input (1K tokens) | Output (1K tokens) |
|-------|-------------------|---------------------|
| GPT-4 | $0.03 | $0.06 |

**Estimativa mensal** (1,000 usuários ativos):
- Requisições/mês: ~10,000
- Tokens médios/requisição: 500
- **Custo total**: ~$450/mês

### Error Handling

```csharp
try
{
    string script = await GeneratePersonalizedScript(mood, duration, type);
}
catch (RateLimitException)
{
    // Usar fallback local
    return GetFallbackScript(type, duration);
}
catch (APIException e)
{
    LogError($"OpenAI Error: {e.Message}");
    return GetFallbackScript(type, duration);
}
```

---

## 🎤 ElevenLabs Text-to-Speech API

### Visão Geral

Converte scripts de texto em narração de áudio de alta qualidade.

### Configuração

```csharp
private string apiKey = "your-elevenlabs-key";
private string baseUrl = "https://api.elevenlabs.io/v1";
private string defaultVoiceId = "21m00Tcm4TlvDq8ikWAM"; // Rachel
```

### Endpoints Utilizados

#### 1. Text-to-Speech

**Endpoint**: `POST https://api.elevenlabs.io/v1/text-to-speech/{voice_id}`

**Headers**:
```http
Content-Type: application/json
xi-api-key: {API_KEY}
```

**Request Body**:
```json
{
  "text": "Bem-vindo a esta sessão de meditação...",
  "model_id": "eleven_multilingual_v2",
  "voice_settings": {
    "stability": 0.75,
    "similarity_boost": 0.8,
    "style": 0.5,
    "use_speaker_boost": true
  }
}
```

**Response**: Binary audio data (MP3)

### Implementação

```csharp
public async Task<AudioClip> GenerateNarration(string text, string voiceId = null)
{
    if (string.IsNullOrEmpty(voiceId))
        voiceId = defaultVoiceId;

    string url = $"{baseUrl}/text-to-speech/{voiceId}";

    var requestBody = new
    {
        text = text,
        model_id = "eleven_multilingual_v2",
        voice_settings = new
        {
            stability = 0.75f,
            similarity_boost = 0.8f,
            style = 0.5f,
            use_speaker_boost = true
        }
    };

    string json = JsonUtility.ToJson(requestBody);
    byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

    using (UnityWebRequest www = new UnityWebRequest(url, "POST"))
    {
        www.uploadHandler = new UploadHandlerRaw(bodyRaw);
        www.downloadHandler = new DownloadHandlerAudioClip(url, AudioType.MPEG);
        www.SetRequestHeader("Content-Type", "application/json");
        www.SetRequestHeader("xi-api-key", apiKey);

        await www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            return DownloadHandlerAudioClip.GetContent(www);
        }
        else
        {
            throw new Exception($"ElevenLabs Error: {www.error}");
        }
    }
}
```

### Vozes Disponíveis (Português)

| Voice ID | Nome | Descrição |
|----------|------|-----------|
| `21m00Tcm4TlvDq8ikWAM` | Rachel | Voz feminina calma |
| `AZnzlk1XvdvUeBnXmlld` | Domi | Voz feminina suave |
| `EXAVITQu4vr4xnSDxMaL` | Bella | Voz feminina energética |
| `ErXwobaYiN019PkySvjV` | Antoni | Voz masculina profunda |
| `VR6AewLTigWG4xSOukaG` | Arnold | Voz masculina forte |

### Rate Limits

**Tier Creator ($22/mês)**:
- Caracteres/mês: 100,000
- Concurrent requests: 2

**Tier Pro ($99/mês)**:
- Caracteres/mês: 500,000
- Concurrent requests: 5

### Custos

| Plan | Caracteres/mês | Preço |
|------|----------------|-------|
| Creator | 100,000 | $22 |
| Pro | 500,000 | $99 |
| Scale | 2,000,000 | $330 |

**Estimativa**: Script médio = 2,000 caracteres  
**100k chars** = ~50 narrações completas

### Caching Strategy

```csharp
private Dictionary<string, AudioClip> narrationCache = new Dictionary<string, AudioClip>();

public async Task<AudioClip> GetNarration(string text, string voiceId)
{
    string cacheKey = $"{text.GetHashCode()}_{voiceId}";
    
    if (narrationCache.ContainsKey(cacheKey))
    {
        return narrationCache[cacheKey];
    }

    AudioClip clip = await GenerateNarration(text, voiceId);
    narrationCache[cacheKey] = clip;
    
    return clip;
}
```

---

## 🔥 Firebase Services

### Serviços Utilizados

1. **Authentication** - Login de usuários
2. **Firestore** - Banco de dados NoSQL
3. **Cloud Functions** - Validação server-side
4. **Remote Config** - Feature flags
5. **Analytics** - Tracking de eventos
6. **Crashlytics** - Relatórios de crash

### Firebase Authentication

#### Métodos Suportados

```csharp
// Login Anônimo
await FirebaseAuth.DefaultInstance.SignInAnonymouslyAsync();

// Google Sign-In
GoogleSignInConfiguration config = new GoogleSignInConfiguration
{
    WebClientId = "your-web-client-id",
    RequestIdToken = true
};
await GoogleSignIn.DefaultInstance.SignIn();

// Email/Password
await FirebaseAuth.DefaultInstance.SignInWithEmailAndPasswordAsync(email, password);
```

### Firestore Database

#### Estrutura de Coleções

```
users/
  ├── {userId}/
  │   ├── profile (document)
  │   ├── sessions/ (subcollection)
  │   │   └── {sessionId} (document)
  │   ├── achievements/ (subcollection)
  │   └── settings/ (document)
  │
meditation_sessions/
  └── {sessionId}/ (document)
  
leaderboards/
  ├── daily/ (document)
  ├── weekly/ (document)
  └── all_time/ (document)
```

#### Operações Principais

```csharp
// Salvar perfil do usuário
public async Task SaveUserProfile(UserProfile profile)
{
    DocumentReference docRef = firestore
        .Collection("users")
        .Document(profile.userId);
    
    await docRef.SetAsync(profile);
}

// Carregar sessões do usuário
public async Task<List<SessionMetrics>> LoadUserSessions(string userId)
{
    QuerySnapshot snapshot = await firestore
        .Collection("users")
        .Document(userId)
        .Collection("sessions")
        .OrderByDescending("timestamp")
        .Limit(50)
        .GetSnapshotAsync();
    
    return snapshot.Documents
        .Select(doc => doc.ConvertTo<SessionMetrics>())
        .ToList();
}
```

### Cloud Functions

#### Validação de Licença

**Endpoint**: `https://us-central1-zenvr.cloudfunctions.net/validateLicense`

```javascript
// functions/validateLicense.js
exports.validateLicense = functions.https.onCall(async (data, context) => {
  const { deviceId, appChecksum } = data;
  
  // Verificar no banco de dados
  const licenseDoc = await admin.firestore()
    .collection('licenses')
    .doc(deviceId)
    .get();
  
  if (!licenseDoc.exists) {
    return { valid: false, reason: 'license_not_found' };
  }
  
  const license = licenseDoc.data();
  
  // Validar checksum
  if (license.appChecksum !== appChecksum) {
    return { valid: false, reason: 'checksum_mismatch' };
  }
  
  // Verificar expiração
  if (license.expiresAt < Date.now()) {
    return { valid: false, reason: 'license_expired' };
  }
  
  return { 
    valid: true, 
    isPremium: license.isPremium,
    expiresAt: license.expiresAt
  };
});
```

**Chamada no Unity**:

```csharp
var function = FirebaseFunctions.DefaultInstance.GetHttpsCallable("validateLicense");

var data = new Dictionary<string, object>
{
    { "deviceId", deviceFingerprint },
    { "appChecksum", appChecksum }
};

var result = await function.CallAsync(data);
var response = result.Data as Dictionary<string, object>;

bool isValid = (bool)response["valid"];
```

### Remote Config

#### Parâmetros Configuráveis

```json
{
  "premium_price_brl": 19.99,
  "premium_price_usd": 4.99,
  "free_session_limit": 3,
  "enable_ai_features": true,
  "maintenance_mode": false,
  "min_app_version": "1.0.0",
  "featured_session_id": "forest_intro",
  "max_group_size": 8
}
```

**Fetch no Unity**:

```csharp
await FirebaseRemoteConfig.DefaultInstance.FetchAsync(TimeSpan.FromHours(1));
await FirebaseRemoteConfig.DefaultInstance.ActivateAsync();

decimal price = (decimal)FirebaseRemoteConfig.DefaultInstance
    .GetValue("premium_price_brl")
    .DoubleValue;
```

### Analytics

#### Eventos Tracked

```csharp
// Session Started
FirebaseAnalytics.LogEvent("session_started", new Parameter[]
{
    new Parameter("session_type", "guided_meditation"),
    new Parameter("duration_planned", 600),
    new Parameter("environment", "forest")
});

// Session Completed
FirebaseAnalytics.LogEvent("session_completed", new Parameter[]
{
    new Parameter("session_id", sessionId),
    new Parameter("duration_actual", 580),
    new Parameter("completion_rate", 96.7f),
    new Parameter("xp_earned", 75)
});

// Premium Conversion
FirebaseAnalytics.LogEvent("purchase", new Parameter[]
{
    new Parameter(FirebaseAnalytics.ParameterValue, 19.99),
    new Parameter(FirebaseAnalytics.ParameterCurrency, "BRL"),
    new Parameter("item_id", "premium_monthly")
});
```

---

## 🛡️ Meta Platform Integrity API

### Visão Geral

Valida que o app está rodando em um dispositivo Meta Quest legítimo e não foi modificado.

### Implementação (Meta XR SDK)

```csharp
using Oculus.Platform;
using Oculus.Platform.Models;

public IEnumerator ValidateMetaPlatformIntegrity()
{
    // Gerar nonce
    string nonce = GenerateNonce();
    
    // Solicitar token de integridade
    Request<string> request = Platform.GetPlatformIntegrityToken(nonce);
    
    yield return new WaitUntil(() => request.IsCompleted);
    
    if (request.IsError)
    {
        LogError($"Meta Integrity Error: {request.GetError().Message}");
        isValidated = false;
        yield break;
    }
    
    string integrityToken = request.GetResult();
    
    // Enviar para servidor para validação
    yield return ValidateTokenOnServer(integrityToken, nonce);
}

private string GenerateNonce()
{
    byte[] nonceBytes = new byte[32];
    using (var rng = new RNGCryptoServiceProvider())
    {
        rng.GetBytes(nonceBytes);
    }
    return Convert.ToBase64String(nonceBytes);
}
```

### Validação Server-Side

```python
# server/validate_integrity.py
import requests
from cryptography.hazmat.primitives import serialization
from cryptography.hazmat.primitives.asymmetric import padding
from cryptography.hazmat.primitives import hashes

def validate_meta_integrity_token(token, nonce):
    # Decodificar token JWT
    header, payload, signature = token.split('.')
    
    # Obter chave pública da Meta
    meta_public_key = get_meta_public_key()
    
    # Verificar assinatura
    is_valid = verify_signature(header + '.' + payload, signature, meta_public_key)
    
    if not is_valid:
        return False
    
    # Verificar nonce
    decoded_payload = base64.b64decode(payload)
    payload_data = json.loads(decoded_payload)
    
    if payload_data['nonce'] != nonce:
        return False
    
    # Verificar timestamp
    if payload_data['exp'] < time.time():
        return False
    
    return True
```

### Fluxo Completo

```
Client (Unity)              Meta Platform           Your Server
     │                           │                       │
     ├──GenerateNonce()──────────┤                       │
     │                           │                       │
     ├──GetPlatformIntegrity()──>│                       │
     │                           │                       │
     │<──────IntegrityToken───────┤                       │
     │                           │                       │
     ├───────────────────────────────ValidateToken()────>│
     │                           │                       │
     │<─────────────────────────────Valid/Invalid────────┤
```

---

## 🌐 Mirror Networking

### Visão Geral

Framework de networking para sessões de meditação em grupo.

### Configuração

```csharp
using Mirror;

public class MeditationNetworkManager : NetworkManager
{
    [Header("Meditation Room")]
    public int maxPlayers = 8;
    public GameObject meditationRoomPrefab;
    
    public override void OnServerAddPlayer(NetworkConnectionToClient conn)
    {
        GameObject player = Instantiate(playerPrefab);
        NetworkServer.AddPlayerForConnection(conn, player);
        
        // Sincronizar estado da sala
        SyncRoomState(conn);
    }
}
```

### Sincronização de Estado

```csharp
public class MeditationRoomState : NetworkBehaviour
{
    [SyncVar]
    public string sessionId;
    
    [SyncVar]
    public float sessionProgress;
    
    [SyncVar]
    public int participantCount;
    
    private SyncList<PlayerData> participants = new SyncList<PlayerData>();
    
    [Command]
    public void CmdJoinSession(string playerId, string playerName)
    {
        participants.Add(new PlayerData 
        { 
            id = playerId, 
            name = playerName 
        });
        
        participantCount = participants.Count;
        RpcPlayerJoined(playerName);
    }
    
    [ClientRpc]
    public void RpcPlayerJoined(string playerName)
    {
        Debug.Log($"{playerName} entrou na sessão");
    }
}
```

---

## ⚠️ Limites e Quotas

### Resumo de Custos Mensais

| Serviço | Plano | Custo/Mês | Limite |
|---------|-------|-----------|---------|
| OpenAI GPT-4 | Pay-as-you-go | ~$450 | 10k req |
| ElevenLabs | Creator | $22 | 100k chars |
| Firebase | Spark (Free) | $0 | 50k reads/day |
| Meta Platform | Free | $0 | Ilimitado |
| Hosting | AWS t3.medium | $30 | - |
| **TOTAL** | | **~$502/mês** | |

### Escalabilidade

**Para 10,000 usuários ativos**:
- OpenAI: ~$4,500/mês
- ElevenLabs: $330/mês (Scale)
- Firebase: ~$200/mês (Blaze)
- Hosting: ~$200/mês
- **Total**: ~$5,230/mês

---

## 🔒 Segurança

### API Keys Management

**NUNCA** hardcode API keys no código!

```csharp
// ❌ ERRADO
private string apiKey = "sk-abc123...";

// ✅ CORRETO
private string apiKey;

private void LoadAPIKey()
{
    // Carregar de Remote Config
    apiKey = FirebaseRemoteConfig.DefaultInstance
        .GetValue("openai_api_key")
        .StringValue;
}
```

### Rate Limiting Client-Side

```csharp
private int requestsThisHour = 0;
private DateTime hourStartTime;

private bool CanMakeRequest()
{
    if ((DateTime.UtcNow - hourStartTime).TotalHours >= 1)
    {
        requestsThisHour = 0;
        hourStartTime = DateTime.UtcNow;
    }
    
    if (requestsThisHour >= maxRequestsPerHour)
    {
        return false;
    }
    
    return true;
}
```

---

**Última atualização**: 15/10/2025  
**Versão da API**: 1.0.0
