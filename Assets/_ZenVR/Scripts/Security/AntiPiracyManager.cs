using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ZenVR.Security
{
    /// <summary>
    /// AntiPiracyManager - Sistema multicamadas de proteção anti-pirataria
    /// Implementa validação contínua, integridade de app e verificação de licença
    /// </summary>
    public class AntiPiracyManager : MonoBehaviour
    {
        #region Configuration
        [Header("Configurações de Segurança")]
        [SerializeField] private bool enableValidation = true;
        [SerializeField] private float validationInterval = 300f; // 5 minutos
        [SerializeField] private float minValidationInterval = 180f; // Mínimo 3 min
        [SerializeField] private float maxValidationInterval = 600f; // Máximo 10 min
        
        [Header("Server Config")]
        [SerializeField] private string licenseServerUrl = "https://api.zenvr.app/validate";
        [SerializeField] private string integrityCheckUrl = "https://api.zenvr.app/integrity";
        [SerializeField] private int serverTimeout = 10;

        [Header("Tolerância de Falhas")]
        [SerializeField] private int maxConsecutiveFailures = 3;
        [SerializeField] private bool allowOfflineMode = false;
        [SerializeField] private int offlineGracePeriodHours = 24;

        [Header("Debug")]
        [SerializeField] private bool debugMode = false;
        [SerializeField] private bool bypassValidation = false; // APENAS PARA DEBUG!

        // Estado
        private bool isValidated = false;
        private bool isInitialized = false;
        private int consecutiveFailures = 0;
        private DateTime lastValidationTime;
        private DateTime lastOnlineValidation;
        private string deviceFingerprint;
        private string appChecksum;
        private Coroutine continuousValidationCoroutine;

        // Cache de validação
        private Dictionary<string, object> validationCache = new Dictionary<string, object>();
        
        // Eventos
        public event Action OnValidationSuccess;
        public event Action OnValidationFailure;
        public event Action OnPiracyDetected;
        #endregion

        #region Properties
        public bool IsValidated => isValidated;
        public bool IsInitialized => isInitialized;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            
            #if UNITY_EDITOR
            if (!debugMode)
            {
                bypassValidation = true;
                LogWarning("Running in Editor - Validation bypassed");
            }
            #endif
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (!pauseStatus)
            {
                // App retomado - revalidar
                LogInfo("App resumed - Triggering revalidation");
                StartCoroutine(ValidateOnResume());
            }
        }

        private void OnApplicationQuit()
        {
            // Limpar dados sensíveis
            ClearSecurityCache();
        }
        #endregion

        #region Initialization
        public IEnumerator InitialValidation()
        {
            LogInfo("=== Iniciando Validação de Segurança ===");
            isInitialized = false;

            #if UNITY_EDITOR
            if (bypassValidation)
            {
                LogWarning("⚠️ Validação bypassed (Editor Mode)");
                isValidated = true;
                isInitialized = true;
                yield break;
            }
            #endif

            // 1. Gerar fingerprint do dispositivo
            LogInfo("Fase 1: Gerando device fingerprint");
            deviceFingerprint = GenerateDeviceFingerprint();

            // 2. Calcular checksum do app
            LogInfo("Fase 2: Calculando app checksum");
            appChecksum = CalculateAppChecksum();

            // 3. Validar integridade do Meta Platform (se Quest)
            #if UNITY_ANDROID
            LogInfo("Fase 3: Validando Meta Platform Integrity");
            yield return StartCoroutine(ValidateMetaPlatformIntegrity());
            
            if (!isValidated)
            {
                LogError("✗ Falha na validação Meta Platform");
                HandleValidationFailure("meta_integrity_failed");
                yield break;
            }
            #endif

            // 4. Validar licença no servidor
            LogInfo("Fase 4: Validando licença no servidor");
            yield return StartCoroutine(ValidateServerLicense());

            if (!isValidated)
            {
                LogError("✗ Falha na validação de licença");
                HandleValidationFailure("license_validation_failed");
                yield break;
            }

            // 5. Verificar integridade do APK
            LogInfo("Fase 5: Verificando integridade do APK");
            yield return StartCoroutine(CheckAppIntegrity());

            if (!isValidated)
            {
                LogError("✗ Falha na verificação de integridade");
                HandleValidationFailure("integrity_check_failed");
                yield break;
            }

            // 6. Validar timestamp de sessão
            LogInfo("Fase 6: Validando session timestamp");
            ValidateSessionTimestamp();

            // 7. Iniciar validação contínua
            if (enableValidation)
            {
                StartContinuousValidation();
            }

            isInitialized = true;
            lastValidationTime = DateTime.UtcNow;
            lastOnlineValidation = DateTime.UtcNow;
            
            LogInfo("✓ Validação inicial completa");
            OnValidationSuccess?.Invoke();
        }

        public void StartContinuousValidation()
        {
            if (continuousValidationCoroutine != null)
            {
                StopCoroutine(continuousValidationCoroutine);
            }

            continuousValidationCoroutine = StartCoroutine(ContinuousValidation());
            LogInfo("Validação contínua iniciada");
        }
        #endregion

        #region Continuous Validation
        private IEnumerator ContinuousValidation()
        {
            while (enableValidation)
            {
                // Intervalo aleatório para dificultar bypass
                float waitTime = UnityEngine.Random.Range(minValidationInterval, maxValidationInterval);
                yield return new WaitForSeconds(waitTime);

                LogInfo("Executando validação contínua...");

                // 1. Verificar Meta Platform Integrity
                yield return StartCoroutine(ValidateMetaPlatformIntegrity());

                if (!isValidated)
                {
                    HandleValidationFailure("continuous_meta_validation_failed");
                    continue;
                }

                // 2. Validar licença no servidor
                yield return StartCoroutine(ValidateServerLicense());

                if (!isValidated)
                {
                    HandleValidationFailure("continuous_license_validation_failed");
                    continue;
                }

                // 3. Verificar modificações no APK
                yield return StartCoroutine(CheckAppIntegrity());

                if (!isValidated)
                {
                    HandleValidationFailure("continuous_integrity_check_failed");
                    continue;
                }

                // 4. Validar timestamp de sessão
                ValidateSessionTimestamp();

                // Reset de falhas consecutivas se validação bem-sucedida
                consecutiveFailures = 0;
                lastValidationTime = DateTime.UtcNow;
                
                LogInfo("✓ Validação contínua bem-sucedida");
            }
        }

        public IEnumerator ValidateOnResume()
        {
            LogInfo("Validando após retomada do app...");

            // Validação rápida ao retornar
            yield return StartCoroutine(ValidateServerLicense());
            
            if (!isValidated)
            {
                HandleValidationFailure("resume_validation_failed");
            }
        }

        public IEnumerator SessionHeartbeat()
        {
            // Heartbeat durante sessões de meditação
            while (true)
            {
                yield return new WaitForSeconds(300f); // 5 minutos

                yield return StartCoroutine(ValidateServerLicense());

                if (!isValidated)
                {
                    LogError("Heartbeat falhou - encerrando sessão");
                    HandlePiracyDetected();
                    yield break;
                }
            }
        }
        #endregion

        #region Meta Platform Integrity
        private IEnumerator ValidateMetaPlatformIntegrity()
        {
            #if !UNITY_ANDROID
            isValidated = true;
            yield break;
            #endif

            try
            {
                // Implementar validação real com Meta Platform Integrity API
                // Requer Meta XR SDK e configuração do App ID
                
                // PLACEHOLDER: Simular chamada à API Meta
                LogInfo("Solicitando token de integridade do Meta Platform...");
                
                yield return new WaitForSeconds(1f); // Simular latência de rede

                // Em produção, usar:
                // var nonce = GenerateNonce();
                // var integrityToken = await OVRPlatform.GetPlatformIntegrityToken(nonce);
                
                // Validar token no servidor
                bool integrityValid = true; // PLACEHOLDER

                if (integrityValid)
                {
                    LogInfo("✓ Meta Platform Integrity válida");
                    isValidated = true;
                    StoreValidationResult("meta_integrity", true);
                }
                else
                {
                    LogError("✗ Meta Platform Integrity inválida");
                    isValidated = false;
                    HandlePiracyDetected();
                }
            }
            catch (Exception e)
            {
                LogError($"Erro na validação Meta Platform: {e.Message}");
                isValidated = false;
            }
        }
        #endregion

        #region Server License Validation
        private IEnumerator ValidateServerLicense()
        {
            if (string.IsNullOrEmpty(licenseServerUrl))
            {
                LogError("URL do servidor de licença não configurada!");
                isValidated = false;
                yield break;
            }

            // Verificar se pode operar offline
            if (!Application.internetReachability.Equals(NetworkReachability.NotReachable) == false)
            {
                if (allowOfflineMode && CanUseOfflineMode())
                {
                    LogInfo("Modo offline permitido");
                    isValidated = true;
                    yield break;
                }
                else
                {
                    LogError("Sem conexão e modo offline não disponível");
                    isValidated = false;
                    yield break;
                }
            }

            // Preparar dados de validação
            LicenseValidationRequest request = new LicenseValidationRequest
            {
                deviceId = deviceFingerprint,
                appChecksum = appChecksum,
                timestamp = DateTime.UtcNow.Ticks,
                platform = Application.platform.ToString(),
                version = Application.version
            };

            string jsonData = JsonUtility.ToJson(request);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);

            // Criar requisição
            using (UnityWebRequest www = new UnityWebRequest(licenseServerUrl, "POST"))
            {
                www.uploadHandler = new UploadHandlerRaw(bodyRaw);
                www.downloadHandler = new DownloadHandlerBuffer();
                www.SetRequestHeader("Content-Type", "application/json");
                www.SetRequestHeader("X-App-Signature", GenerateRequestSignature(jsonData));
                www.timeout = serverTimeout;

                yield return www.SendWebRequest();

                if (www.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        LicenseValidationResponse response = JsonUtility.FromJson<LicenseValidationResponse>(www.downloadHandler.text);

                        if (response.valid)
                        {
                            LogInfo("✓ Licença válida");
                            isValidated = true;
                            consecutiveFailures = 0;
                            lastOnlineValidation = DateTime.UtcNow;
                            StoreValidationResult("license", true);
                            
                            // Cachear resposta
                            CacheLicenseValidation(response);
                        }
                        else
                        {
                            LogError($"✗ Licença inválida: {response.reason}");
                            isValidated = false;
                            HandlePiracyDetected();
                        }
                    }
                    catch (Exception e)
                    {
                        LogError($"Erro ao processar resposta do servidor: {e.Message}");
                        isValidated = false;
                    }
                }
                else
                {
                    LogError($"Erro na requisição: {www.error}");
                    consecutiveFailures++;

                    if (consecutiveFailures >= maxConsecutiveFailures)
                    {
                        LogError("Limite de falhas consecutivas atingido");
                        isValidated = false;
                    }
                    else
                    {
                        // Permitir continuar com cache se disponível
                        isValidated = HasValidCachedLicense();
                    }
                }
            }
        }

        private void CacheLicenseValidation(LicenseValidationResponse response)
        {
            PlayerPrefs.SetString("license_cache", JsonUtility.ToJson(response));
            PlayerPrefs.SetString("license_cache_time", DateTime.UtcNow.ToString("O"));
            PlayerPrefs.Save();
        }

        private bool HasValidCachedLicense()
        {
            if (!PlayerPrefs.HasKey("license_cache")) return false;

            string cacheTimeStr = PlayerPrefs.GetString("license_cache_time", "");
            if (string.IsNullOrEmpty(cacheTimeStr)) return false;

            DateTime cacheTime = DateTime.Parse(cacheTimeStr);
            TimeSpan elapsed = DateTime.UtcNow - cacheTime;

            // Cache válido por 24 horas
            return elapsed.TotalHours < 24;
        }
        #endregion

        #region App Integrity Check
        private IEnumerator CheckAppIntegrity()
        {
            LogInfo("Verificando integridade do aplicativo...");

            try
            {
                // 1. Verificar assinatura do APK (Android)
                #if UNITY_ANDROID
                bool signatureValid = ValidateAPKSignature();
                if (!signatureValid)
                {
                    LogError("✗ Assinatura do APK inválida!");
                    isValidated = false;
                    HandlePiracyDetected();
                    yield break;
                }
                #endif

                // 2. Verificar modificações em arquivos críticos
                bool filesIntact = ValidateCriticalFiles();
                if (!filesIntact)
                {
                    LogError("✗ Arquivos críticos modificados!");
                    isValidated = false;
                    HandlePiracyDetected();
                    yield break;
                }

                // 3. Verificar debugging/rooting
                if (IsDeviceCompromised())
                {
                    LogWarning("⚠️ Dispositivo comprometido detectado");
                    // Decidir se bloqueia ou apenas registra
                    if (!allowOfflineMode)
                    {
                        isValidated = false;
                        HandlePiracyDetected();
                        yield break;
                    }
                }

                LogInfo("✓ Integridade do app verificada");
                isValidated = true;
                StoreValidationResult("integrity", true);
            }
            catch (Exception e)
            {
                LogError($"Erro na verificação de integridade: {e.Message}");
                isValidated = false;
            }

            yield return null;
        }

        private bool ValidateAPKSignature()
        {
            #if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                // Obter assinatura do APK
                AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                AndroidJavaObject packageManager = currentActivity.Call<AndroidJavaObject>("getPackageManager");
                string packageName = currentActivity.Call<string>("getPackageName");

                AndroidJavaObject packageInfo = packageManager.Call<AndroidJavaObject>(
                    "getPackageInfo", packageName, 64); // GET_SIGNATURES

                AndroidJavaObject[] signatures = packageInfo.Get<AndroidJavaObject[]>("signatures");
                
                if (signatures != null && signatures.Length > 0)
                {
                    AndroidJavaObject signature = signatures[0];
                    byte[] signatureBytes = signature.Call<byte[]>("toByteArray");
                    string signatureHash = ComputeSHA256(signatureBytes);

                    // Comparar com hash esperado (configurar na build)
                    string expectedHash = "SEU_HASH_DE_ASSINATURA_AQUI";
                    
                    bool isValid = signatureHash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase);
                    
                    if (!isValid)
                    {
                        LogError($"Assinatura inválida! Esperado: {expectedHash}, Encontrado: {signatureHash}");
                    }
                    
                    return isValid;
                }
            }
            catch (Exception e)
            {
                LogError($"Erro ao validar assinatura: {e.Message}");
                return false;
            }
            #endif

            return true; // Em outras plataformas
        }

        private bool ValidateCriticalFiles()
        {
            // Lista de arquivos críticos para verificar
            string[] criticalFiles = new string[]
            {
                "Assembly-CSharp.dll",
                "UnityEngine.dll",
                // Adicionar outros assemblies críticos
            };

            foreach (string file in criticalFiles)
            {
                // Verificar existência e checksum
                // Em produção, comparar com checksums conhecidos
            }

            return true; // PLACEHOLDER
        }

        private bool IsDeviceCompromised()
        {
            #if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                // Verificar root
                bool isRooted = CheckForRoot();
                if (isRooted)
                {
                    LogWarning("Dispositivo com root detectado");
                    return true;
                }

                // Verificar debugger
                if (Debug.isDebugBuild)
                {
                    LogWarning("Debug build detectado");
                    return true;
                }

                // Verificar emulador
                bool isEmulator = CheckForEmulator();
                if (isEmulator)
                {
                    LogWarning("Emulador detectado");
                    return true;
                }
            }
            catch (Exception e)
            {
                LogError($"Erro ao verificar comprometimento: {e.Message}");
            }
            #endif

            return false;
        }

        private bool CheckForRoot()
        {
            // Verificar arquivos/apps comuns de root
            string[] rootIndicators = new string[]
            {
                "/system/app/Superuser.apk",
                "/system/xbin/su",
                "/system/bin/su",
                "/data/local/xbin/su",
                "/data/local/bin/su"
            };

            foreach (string path in rootIndicators)
            {
                if (System.IO.File.Exists(path))
                {
                    return true;
                }
            }

            return false;
        }

        private bool CheckForEmulator()
        {
            #if UNITY_ANDROID
            string model = SystemInfo.deviceModel.ToLower();
            return model.Contains("generic") || 
                   model.Contains("emulator") || 
                   model.Contains("sdk");
            #else
            return false;
            #endif
        }
        #endregion

        #region Session Timestamp Validation
        private void ValidateSessionTimestamp()
        {
            // Verificar se o timestamp do sistema não foi manipulado
            long currentTimestamp = DateTime.UtcNow.Ticks;
            
            if (PlayerPrefs.HasKey("last_session_timestamp"))
            {
                long lastTimestamp = long.Parse(PlayerPrefs.GetString("last_session_timestamp", "0"));
                
                if (currentTimestamp < lastTimestamp)
                {
                    LogError("✗ Timestamp do sistema foi revertido - possível manipulação!");
                    isValidated = false;
                    HandlePiracyDetected();
                    return;
                }
            }

            PlayerPrefs.SetString("last_session_timestamp", currentTimestamp.ToString());
            PlayerPrefs.Save();

            LogInfo("✓ Session timestamp válido");
        }
        #endregion

        #region Device Fingerprinting
        private string GenerateDeviceFingerprint()
        {
            StringBuilder fingerprint = new StringBuilder();

            fingerprint.Append(SystemInfo.deviceUniqueIdentifier);
            fingerprint.Append("|");
            fingerprint.Append(SystemInfo.deviceModel);
            fingerprint.Append("|");
            fingerprint.Append(SystemInfo.operatingSystem);
            fingerprint.Append("|");
            fingerprint.Append(Application.identifier);

            string hash = ComputeSHA256(Encoding.UTF8.GetBytes(fingerprint.ToString()));
            
            LogInfo($"Device fingerprint: {hash.Substring(0, 16)}...");
            
            return hash;
        }

        private string CalculateAppChecksum()
        {
            // Calcular checksum baseado em assemblies principais
            StringBuilder checksumData = new StringBuilder();
            
            checksumData.Append(Application.version);
            checksumData.Append(Application.buildGUID);
            checksumData.Append(Application.identifier);

            string checksum = ComputeSHA256(Encoding.UTF8.GetBytes(checksumData.ToString()));
            
            LogInfo($"App checksum: {checksum.Substring(0, 16)}...");
            
            return checksum;
        }
        #endregion

        #region Cryptography
        private string ComputeSHA256(byte[] data)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hashBytes = sha256.ComputeHash(data);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }

        private string GenerateRequestSignature(string data)
        {
            // Gerar assinatura HMAC da requisição
            string secretKey = "SUA_CHAVE_SECRETA_AQUI"; // Armazenar de forma segura!
            
            using (HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secretKey)))
            {
                byte[] hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
                return Convert.ToBase64String(hashBytes);
            }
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
        #endregion

        #region Offline Mode
        private bool CanUseOfflineMode()
        {
            if (!PlayerPrefs.HasKey("last_online_validation"))
                return false;

            string lastValidationStr = PlayerPrefs.GetString("last_online_validation", "");
            DateTime lastValidation = DateTime.Parse(lastValidationStr);
            
            TimeSpan elapsed = DateTime.UtcNow - lastValidation;
            
            return elapsed.TotalHours < offlineGracePeriodHours;
        }
        #endregion

        #region Failure Handling
        private void HandleValidationFailure(string reason)
        {
            consecutiveFailures++;
            LogError($"Validação falhou: {reason} (Tentativa {consecutiveFailures}/{maxConsecutiveFailures})");

            OnValidationFailure?.Invoke();

            if (consecutiveFailures >= maxConsecutiveFailures)
            {
                HandlePiracyDetected();
            }
        }

        private void HandlePiracyDetected()
        {
            LogError("🚨 PIRATARIA DETECTADA 🚨");
            
            OnPiracyDetected?.Invoke();

            // Registrar evento
            RecordPiracyAttempt();

            // Bloquear funcionalidades
            StartCoroutine(ShowPiracyMessage());
        }

        private IEnumerator ShowPiracyMessage()
        {
            // Mostrar mensagem ao usuário
            Debug.LogError("⚠️⚠️⚠️ CÓPIA NÃO AUTORIZADA DETECTADA ⚠️⚠️⚠️");
            Debug.LogError("Por favor, adquira o ZenVR na loja oficial.");
            
            yield return new WaitForSeconds(5f);
            
            // Encerrar aplicativo
            Application.Quit();
            
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #endif
        }

        private void RecordPiracyAttempt()
        {
            // Enviar telemetria para o servidor (sem identificar usuário)
            Dictionary<string, object> data = new Dictionary<string, object>
            {
                { "device_fingerprint", deviceFingerprint },
                { "timestamp", DateTime.UtcNow.ToString("O") },
                { "reason", "validation_failed" }
            };

            // TODO: Enviar para analytics
            LogError("Tentativa de pirataria registrada");
        }
        #endregion

        #region Cache Management
        private void StoreValidationResult(string key, bool result)
        {
            validationCache[key] = result;
            validationCache[$"{key}_timestamp"] = DateTime.UtcNow;
        }

        private void ClearSecurityCache()
        {
            validationCache.Clear();
        }
        #endregion

        #region Logging
        private void LogInfo(string message)
        {
            if (debugMode)
            {
                Debug.Log($"[AntiPiracy] {message}");
            }
        }

        private void LogWarning(string message)
        {
            Debug.LogWarning($"[AntiPiracy] {message}");
        }

        private void LogError(string message)
        {
            Debug.LogError($"[AntiPiracy] {message}");
        }
        #endregion
    }

    #region Data Structures
    [Serializable]
    public class LicenseValidationRequest
    {
        public string deviceId;
        public string appChecksum;
        public long timestamp;
        public string platform;
        public string version;
    }

    [Serializable]
    public class LicenseValidationResponse
    {
        public bool valid;
        public string reason;
        public long expirationDate;
        public bool isPremium;
    }
    #endregion
}
