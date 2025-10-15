// SPDX-License-Identifier: MIT
// ZenVR - VRSetup.cs

using System.Threading.Tasks;
using UnityEngine;
using ZenVR.Core;

namespace ZenVR.VR
{
    public interface IVRSetup
    {
        Task<bool> InitializeXRAsync();
        void ConfigureInteraction();
        void EnableHandTracking(bool enable);
        void SetupTeleportation(bool enable);
        bool IsInitialized { get; }
    }

    // Configuração de XR, Hand Tracking e Teleporte com fallback seguro
    public sealed class VRSetup : MonoBehaviour, IVRSetup
    {
        public bool IsInitialized { get; private set; }

        [Header("VR Options")]
        [SerializeField] private bool enableHandTrackingAtStart = true;
        [SerializeField] private bool enableTeleportAtStart = true;

        private async void Start()
        {
            await InitializeXRAsync();
            ConfigureInteraction();
            EnableHandTracking(enableHandTrackingAtStart);
            SetupTeleportation(enableTeleportAtStart);
        }

        public async Task<bool> InitializeXRAsync()
        {
            try
            {
#if ZENVR_XR
                // Exemplifica inicialização; detalhes reais dependem do XR Plugin Management
                ZenLogger.Info("Inicializando XR (ZENVR_XR)");
                await Task.Yield();
                IsInitialized = true;
#else
                ZenLogger.Warn("XR não habilitado (defina ZENVR_XR nos símbolos de compilação)");
                await Task.Yield();
                IsInitialized = false;
#endif
                return IsInitialized;
            }
            catch (System.Exception ex)
            {
                ZenLogger.Exception(ex, "Falha ao inicializar XR");
                IsInitialized = false;
                return false;
            }
        }

        public void ConfigureInteraction()
        {
#if ZENVR_XR
            // Configure o XR Interaction Toolkit (grabbables, ray interactors, UI input)
            ZenLogger.Info("Configurando interações de XR");
#else
            ZenLogger.Warn("XR Interaction Toolkit indisponível (ZENVR_XR)");
#endif
        }

        public void EnableHandTracking(bool enable)
        {
#if ZENVR_META_XR
            ZenLogger.Info($"Hand Tracking: {(enable ? "ON" : "OFF")} (Meta XR)");
            // Implementação real via Meta XR Hands SDK
#else
            ZenLogger.Warn("Hand Tracking indisponível (ZENVR_META_XR)");
#endif
        }

        public void SetupTeleportation(bool enable)
        {
#if ZENVR_XR
            ZenLogger.Info($"Teleportation: {(enable ? "ON" : "OFF")} ");
            // Ativar/Desativar providers de teleporte (snap turn, locomotion providers)
#else
            ZenLogger.Warn("Teleportation indisponível (ZENVR_XR)");
#endif
        }
    }
}
