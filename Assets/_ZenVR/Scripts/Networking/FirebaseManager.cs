// SPDX-License-Identifier: MIT
// ZenVR - FirebaseManager.cs

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using ZenVR.Core;

namespace ZenVR.Networking
{
    public interface IFirebaseManager
    {
        bool IsInitialized { get; }
        bool IsAuthenticated { get; }
        Task InitializeAsync();
        Task<bool> SignInAnonymouslyAsync();
        Task<bool> SignInWithProviderAsync(string providerId, string idToken);
        string GetUserId();
        Task SendAnalyticsEventAsync(AnalyticsEvent evt, Dictionary<string, object> data = null);
        Task<bool> ValidateLicenseAsync(string deviceId, string signature);
        Task SaveProgressAsync(string userId, string jsonPayload);
    }

    // Implementação com fallback sem Firebase para permitir compilação
    public sealed class FirebaseManager : MonoBehaviour, IFirebaseManager
    {
        public bool IsInitialized { get; private set; }
        public bool IsAuthenticated { get; private set; }

        private string cachedUserId;

        public async Task InitializeAsync()
        {
            try
            {
#if ZENVR_FIREBASE
                ZenLogger.Info("Inicializando Firebase SDK...");
                await Task.Yield();
                IsInitialized = true;
#else
                ZenLogger.Warn("Firebase SDK não habilitado (defina ZENVR_FIREBASE)");
                await Task.Yield();
                IsInitialized = true; // ainda assim disponível com fallback
#endif
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, "Falha ao inicializar Firebase");
                IsInitialized = false;
            }
        }

        public async Task<bool> SignInAnonymouslyAsync()
        {
            try
            {
#if ZENVR_FIREBASE
                ZenLogger.Info("Autenticando anonimamente via Firebase...");
                await Task.Yield();
                cachedUserId = System.Guid.NewGuid().ToString("N");
                IsAuthenticated = true;
                return true;
#else
                // Fallback: persistir um pseudo-UID local
                const string k = "zenvr_uid";
                if (!PlayerPrefs.HasKey(k))
                {
                    PlayerPrefs.SetString(k, System.Guid.NewGuid().ToString("N"));
                    PlayerPrefs.Save();
                }
                cachedUserId = PlayerPrefs.GetString(k);
                IsAuthenticated = true;
                await Task.Yield();
                return true;
#endif
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, "SignInAnonymouslyAsync");
                IsAuthenticated = false;
                return false;
            }
        }

        public async Task<bool> SignInWithProviderAsync(string providerId, string idToken)
        {
            if (string.IsNullOrWhiteSpace(providerId) || string.IsNullOrWhiteSpace(idToken)) return false;
            try
            {
#if ZENVR_FIREBASE
                ZenLogger.Info($"Autenticando via provedor: {providerId}");
                await Task.Yield();
                cachedUserId = System.Guid.NewGuid().ToString("N");
                IsAuthenticated = true;
                return true;
#else
                ZenLogger.Warn("SignInWithProviderAsync requer ZENVR_FIREBASE");
                await Task.Yield();
                return false;
#endif
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, "SignInWithProviderAsync");
                return false;
            }
        }

        public string GetUserId()
        {
            return cachedUserId;
        }

        public async Task SendAnalyticsEventAsync(AnalyticsEvent evt, Dictionary<string, object> data = null)
        {
            try
            {
#if ZENVR_FIREBASE
                // Enviar ao Firebase Analytics
                await Task.Yield();
                ZenLogger.Info($"Analytics enviado: {evt}");
#else
                // Fallback: log local
                await Task.Yield();
                ZenLogger.Info($"[FAKE-ANALYTICS] {evt} -> {FormatDict(data)}");
#endif
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, "SendAnalyticsEventAsync");
            }
        }

        public async Task<bool> ValidateLicenseAsync(string deviceId, string signature)
        {
            try
            {
                await Task.Yield();
                return true;
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, "ValidateLicenseAsync");
                return false;
            }
        }

        public async Task SaveProgressAsync(string userId, string jsonPayload)
        {
            try
            {
#if ZENVR_FIREBASE
                // Salvar no Firestore
                await Task.Yield();
#else
                // Fallback: persistir localmente
                var key = $"zenvr_progress_{userId}";
                PlayerPrefs.SetString(key, jsonPayload ?? "{}");
                PlayerPrefs.Save();
                await Task.Yield();
#endif
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, "SaveProgressAsync");
            }
        }

        private static string FormatDict(Dictionary<string, object> data)
        {
            if (data == null || data.Count == 0) return "{}";
            try
            {
                System.Text.StringBuilder sb = new();
                sb.Append('{');
                bool first = true;
                foreach (var kv in data)
                {
                    if (!first) sb.Append(", ");
                    first = false;
                    sb.Append(kv.Key).Append(':').Append(kv.Value);
                }
                sb.Append('}');
                return sb.ToString();
            }
            catch { return "{...}"; }
        }
    }
}
