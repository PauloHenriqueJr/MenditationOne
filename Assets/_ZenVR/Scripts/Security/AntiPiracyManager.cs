// SPDX-License-Identifier: MIT
// ZenVR - AntiPiracyManager.cs

using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using ZenVR.Core;
using ZenVR.Networking;

namespace ZenVR.Security
{
    public interface IAntiPiracyManager
    {
        Task<bool> ValidateNowAsync();
    }

    public sealed class AntiPiracyManager : MonoBehaviour, IAntiPiracyManager
    {
        [Header("Anti-Pirataria")]
        [Tooltip("Endpoint de validação de licença (Cloud Functions)")]
        [SerializeField] private string licenseEndpointObfuscated = ObfuscationUtility.Obfuscate("https://yourserver.example.com/api/license/validate");

        [Tooltip("Intervalo mínimo (s) para verificação")] [SerializeField]
        private float minIntervalSeconds = 300f; // 5 min
        [Tooltip("Intervalo máximo (s) para verificação")] [SerializeField]
        private float maxIntervalSeconds = 600f; // 10 min

        private IFirebaseManager firebase;
        private bool isValid = true;

        private void Start()
        {
            StartCoroutine(ContinuousValidation());
        }

        private void OnEnable()
        {
            if (firebase == null)
            {
                firebase = FindFirstObjectByType<MonoBehaviour>(FindObjectsInactive.Include) as IFirebaseManager;
            }
        }

        public IEnumerator ContinuousValidation()
        {
            while (true)
            {
                yield return ValidateMetaIntegrity();
                yield return ValidateServerLicense();
                yield return CheckAppIntegrity();
                yield return ValidateSessionTime();

                var delay = UnityEngine.Random.Range(minIntervalSeconds, maxIntervalSeconds);
                yield return new WaitForSeconds(delay);
            }
        }

        public async Task<bool> ValidateNowAsync()
        {
            try
            {
                bool a = await ValidateMetaIntegrityAsync();
                bool b = await ValidateServerLicenseAsync();
                bool c = await CheckAppIntegrityAsync();
                bool d = await ValidateSessionTimeAsync();
                isValid = a && b && c && d;
                return isValid;
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, "ValidateNowAsync falhou");
                return false;
            }
        }

        // 1) Meta Platform Integrity
        private IEnumerator ValidateMetaIntegrity()
        {
            var t = ValidateMetaIntegrityAsync();
            yield return new WaitUntil(() => t.IsCompleted);
        }

        private async Task<bool> ValidateMetaIntegrityAsync()
        {
#if ZENVR_META_XR
            try
            {
                ZenLogger.Info("Verificando Meta Platform Integrity...");
                await Task.Yield();
                // Chamada real ao SDK Meta para obter token de atestação
                // e validá-lo no servidor.
                return true;
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, "MetaIntegrity falhou");
                return false;
            }
#else
            ZenLogger.Warn("Meta Integrity API não disponível (ZENVR_META_XR)");
            await Task.Yield();
            return true; // fallback permissivo, mas registre métricas
#endif
        }

        // 2) Validação de licença no servidor
        private IEnumerator ValidateServerLicense()
        {
            var t = ValidateServerLicenseAsync();
            yield return new WaitUntil(() => t.IsCompleted);
        }

        private async Task<bool> ValidateServerLicenseAsync()
        {
            try
            {
                if (firebase == null)
                {
                    firebase = FindFirstObjectByType<MonoBehaviour>(FindObjectsInactive.Include) as IFirebaseManager;
                }

                if (firebase == null || !firebase.IsAuthenticated)
                {
                    ZenLogger.Warn("Usuário não autenticado durante validação de licença");
                    return false;
                }

                string uid = firebase.GetUserId();
                string deviceId = SystemInfo.deviceUniqueIdentifier;
                string signature = ComputeSignature(uid, deviceId);
                string url = ObfuscationUtility.Deobfuscate(licenseEndpointObfuscated);

                var form = new WWWForm();
                form.AddField("uid", uid);
                form.AddField("deviceId", deviceId);
                form.AddField("signature", signature);

                using var req = UnityWebRequest.Post(url, form);
                req.timeout = 20;
                await req.SendWebRequestAsync();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    ZenLogger.Warn($"Falha na validação de licença: {req.error}");
                    return false;
                }

                var text = req.downloadHandler.text;
                bool ok = text != null && text.IndexOf("valid", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!ok)
                {
                    ZenLogger.Warn("Licença inválida detectada");
                    GameManager.Instance?.SendAnalytics(AnalyticsEvent.PiracyAttemptDetected);
                }
                return ok;
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, "ValidateServerLicenseAsync");
                return false;
            }
        }

        // 3) Verificar integridade do app/APK (heurística + genuinidade)
        private IEnumerator CheckAppIntegrity()
        {
            var t = CheckAppIntegrityAsync();
            yield return new WaitUntil(() => t.IsCompleted);
        }

        private async Task<bool> CheckAppIntegrityAsync()
        {
            try
            {
                await Task.Yield();
#if UNITY_ANDROID
                // Heurística: use Application.genuine quando suportado
                if (Application.genuineCheckAvailable && !Application.genuine)
                {
                    ZenLogger.Warn("Aplicativo não genuíno detectado");
                    return false;
                }
#endif
                // Hash simples do identificador + versão como sentinela
                string sentinel = Application.identifier + "|" + Application.version;
                using var sha = SHA256.Create();
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(sentinel));
                bool looksValid = hash != null && hash.Length == 32; // sempre verdade, usado como exemplo
                if (!looksValid)
                {
                    ZenLogger.Warn("Integridade do app suspeita");
                }
                return looksValid;
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, "CheckAppIntegrityAsync");
                return false;
            }
        }

        // 4) Validar timestamp de sessão (clock skew & NTP-like)
        private IEnumerator ValidateSessionTime()
        {
            var t = ValidateSessionTimeAsync();
            yield return new WaitUntil(() => t.IsCompleted);
        }

        private async Task<bool> ValidateSessionTimeAsync()
        {
            try
            {
                DateTime deviceNow = DateTime.UtcNow;
                DateTime? netNow = await TryGetNetworkUtcNowAsync();
                if (netNow.HasValue)
                {
                    double skewMinutes = Math.Abs((netNow.Value - deviceNow).TotalMinutes);
                    if (skewMinutes > 10)
                    {
                        ZenLogger.Warn($"Desvio de relógio detectado: {skewMinutes:F1} min");
                        return false;
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, "ValidateSessionTimeAsync");
                return false;
            }
        }

        private static string ComputeSignature(string uid, string deviceId)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(deviceId));
            byte[] mac = hmac.ComputeHash(Encoding.UTF8.GetBytes(uid));
            return Convert.ToBase64String(mac);
        }

        private static async Task<DateTime?> TryGetNetworkUtcNowAsync()
        {
            try
            {
                using var req = UnityWebRequest.Get("https://www.google.com");
                req.method = UnityWebRequest.kHttpVerbHEAD; // HEAD
                req.timeout = 10;
                await req.SendWebRequestAsync();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    return null;
                }
                if (req.GetResponseHeaders() != null && req.GetResponseHeaders().TryGetValue("DATE", out string dateStr))
                {
                    if (System.DateTime.TryParse(dateStr, out var parsed))
                    {
                        return parsed.ToUniversalTime();
                    }
                }
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, "TryGetNetworkUtcNowAsync");
            }
            return null;
        }
    }

    // Utilitário simples de ofuscação de strings (XOR+Base64)
    internal static class ObfuscationUtility
    {
        private const string key = "zenvr-key-01";

        public static string Obfuscate(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return plain;
            var bytes = Encoding.UTF8.GetBytes(plain);
            for (int i = 0; i < bytes.Length; i++) bytes[i] ^= (byte)key[i % key.Length];
            return Convert.ToBase64String(bytes);
        }

        public static string Deobfuscate(string obf)
        {
            if (string.IsNullOrEmpty(obf)) return obf;
            var bytes = Convert.FromBase64String(obf);
            for (int i = 0; i < bytes.Length; i++) bytes[i] ^= (byte)key[i % key.Length];
            return Encoding.UTF8.GetString(bytes);
        }
    }

    // Extensão para await de UnityWebRequest sem pacotes externos
    internal static class UnityWebRequestAwaiter
    {
        public static Task SendWebRequestAsync(this UnityWebRequest request)
        {
            var tcs = new TaskCompletionSource<bool>();
            var op = request.SendWebRequest();
            op.completed += _ => tcs.TrySetResult(true);
            return tcs.Task;
        }
    }
}
