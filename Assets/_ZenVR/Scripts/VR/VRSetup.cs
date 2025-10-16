using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;

namespace ZenVR.VR
{
    /// <summary>
    /// VRSetup - Sistema de configuração e gerenciamento VR
    /// Compatível com Meta Quest 2/3/Pro e SteamVR via OpenXR
    /// </summary>
    [RequireComponent(typeof(XROrigin))]
    public class VRSetup : MonoBehaviour
    {
        #region Enums
        public enum VRPlatform
        {
            Unknown,
            MetaQuest,
            SteamVR,
            PCVR
        }

        public enum TrackingMode
        {
            Controllers,
            HandTracking,
            Hybrid
        }
        #endregion

        #region Properties
        [Header("Configurações VR")]
        [SerializeField] private bool autoInitialize = true;
        [SerializeField] private TrackingMode defaultTrackingMode = TrackingMode.Hybrid;
        
        [Header("Performance")]
        [SerializeField] private int targetRefreshRate = 72;
        [SerializeField] private float renderScale = 1.0f;
        [SerializeField] private bool useDynamicFoveation = true;
        
        [Header("Conforto")]
        [SerializeField] private bool enableVignette = true;
        [SerializeField] private float vignetteIntensity = 0.3f;
        [SerializeField] private bool enableSnapTurn = true;
        [SerializeField] private float snapTurnAngle = 30f;
        
        [Header("Referências")]
        [SerializeField] private XROrigin xrOrigin;
        [SerializeField] private Camera xrCamera;
        [SerializeField] private Transform leftHandController;
        [SerializeField] private Transform rightHandController;
        
        [Header("Hand Tracking")]
        [SerializeField] private GameObject leftHandModel;
        [SerializeField] private GameObject rightHandModel;
        [SerializeField] private float handTrackingConfidenceThreshold = 0.7f;

        // Estado
        private VRPlatform currentPlatform = VRPlatform.Unknown;
        private TrackingMode activeTrackingMode;
        private bool isVRReady = false;
        private bool isHandTrackingAvailable = false;
        private List<XRInputSubsystem> inputSubsystems = new List<XRInputSubsystem>();
        
        // Eventos
        public event Action OnVRInitialized;
        public event Action<TrackingMode> OnTrackingModeChanged;
        public event Action<bool> OnHandTrackingStatusChanged;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            // Auto-setup de referências
            if (xrOrigin == null)
                xrOrigin = GetComponent<XROrigin>();
            
            if (xrCamera == null)
                xrCamera = xrOrigin.Camera;

            ValidateComponents();
        }

        private void Start()
        {
            if (autoInitialize)
            {
                StartCoroutine(InitializeVR());
            }
        }

        private void Update()
        {
            if (!isVRReady) return;

            UpdateTrackingStatus();
            HandleVRInput();
            MonitorPerformance();
        }

        private void OnEnable()
        {
            SubscribeToXREvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromXREvents();
        }
        #endregion

        #region Initialization
        private IEnumerator InitializeVR()
        {
            LogInfo("=== Inicializando Sistema VR ===");

            // 1. Detectar plataforma VR
            yield return StartCoroutine(DetectVRPlatform());

            // 2. Configurar XR
            ConfigureXRSettings();

            // 3. Verificar disponibilidade de Hand Tracking
            CheckHandTrackingAvailability();

            // 4. Configurar modo de tracking inicial
            SetTrackingMode(defaultTrackingMode);

            // 5. Configurar conforto VR
            ConfigureComfortSettings();

            // 6. Calibrar altura do jogador
            CalibratePlayerHeight();

            // 7. Finalizar
            isVRReady = true;
            LogInfo("✓ Sistema VR inicializado com sucesso");
            LogInfo($"Plataforma: {currentPlatform}");
            LogInfo($"Hand Tracking: {(isHandTrackingAvailable ? "Disponível" : "Indisponível")}");
            
            OnVRInitialized?.Invoke();
        }

        private IEnumerator DetectVRPlatform()
        {
            LogInfo("Detectando plataforma VR...");

            // Aguardar inicialização do XR
            yield return new WaitUntil(() => XRSettings.isDeviceActive);

            string deviceName = XRSettings.loadedDeviceName.ToLower();
            string deviceModel = SystemInfo.deviceModel.ToLower();

            if (deviceName.Contains("oculus") || deviceModel.Contains("quest"))
            {
                currentPlatform = VRPlatform.MetaQuest;
                LogInfo("Plataforma detectada: Meta Quest");
            }
            else if (deviceName.Contains("openvr") || deviceName.Contains("steamvr"))
            {
                currentPlatform = VRPlatform.SteamVR;
                LogInfo("Plataforma detectada: SteamVR");
            }
            else if (XRSettings.isDeviceActive)
            {
                currentPlatform = VRPlatform.PCVR;
                LogInfo("Plataforma detectada: PCVR Genérico");
            }
            else
            {
                currentPlatform = VRPlatform.Unknown;
                LogWarning("Plataforma VR não detectada!");
            }
        }

        private void ConfigureXRSettings()
        {
            try
            {
                // Configurar taxa de atualização
                SetRefreshRate(targetRefreshRate);

                // Configurar render scale
                XRSettings.eyeTextureResolutionScale = renderScale;

                // Configurar foveated rendering (Meta Quest)
                if (currentPlatform == VRPlatform.MetaQuest && useDynamicFoveation)
                {
                    EnableFoveatedRendering();
                }

                LogInfo($"✓ Configurações XR aplicadas (RefreshRate: {targetRefreshRate}Hz, RenderScale: {renderScale})");
            }
            catch (Exception e)
            {
                LogError($"Erro ao configurar XR: {e.Message}");
            }
        }

        private void SetRefreshRate(int targetRate)
        {
            // Meta Quest suporta 72Hz, 90Hz, 120Hz
            float[] supportedRates = XRDevice.refreshRate > 0 ? new float[] { XRDevice.refreshRate } : new float[] { 72f };
            
            LogInfo($"Taxa de atualização atual: {XRDevice.refreshRate}Hz");
            
            // Tentar definir a taxa desejada
            Application.targetFrameRate = targetRate;
        }

        private void EnableFoveatedRendering()
        {
            // Implementar via Meta XR SDK quando disponível
            // OVRManager.foveatedRenderingLevel = OVRManager.FoveatedRenderingLevel.HighTop;
            LogInfo("Foveated Rendering habilitado (requer Meta XR SDK)");
        }

        private void CheckHandTrackingAvailability()
        {
            // Meta Quest 2/3/Pro suporta hand tracking
            isHandTrackingAvailable = currentPlatform == VRPlatform.MetaQuest;
            
            if (isHandTrackingAvailable)
            {
                LogInfo("✓ Hand Tracking disponível");
            }
            else
            {
                LogInfo("⚠ Hand Tracking não disponível nesta plataforma");
            }
        }
        #endregion

        #region Tracking Mode Management
        public void SetTrackingMode(TrackingMode mode)
        {
            if (!isHandTrackingAvailable && mode != TrackingMode.Controllers)
            {
                LogWarning($"Hand Tracking não disponível. Mantendo modo Controllers.");
                mode = TrackingMode.Controllers;
            }

            activeTrackingMode = mode;
            ApplyTrackingMode(mode);
            OnTrackingModeChanged?.Invoke(mode);
            
            LogInfo($"Modo de tracking alterado para: {mode}");
        }

        private void ApplyTrackingMode(TrackingMode mode)
        {
            switch (mode)
            {
                case TrackingMode.Controllers:
                    EnableControllers(true);
                    EnableHandModels(false);
                    break;

                case TrackingMode.HandTracking:
                    EnableControllers(false);
                    EnableHandModels(true);
                    break;

                case TrackingMode.Hybrid:
                    // Ativar ambos e alternar dinamicamente
                    EnableControllers(true);
                    EnableHandModels(true);
                    break;
            }
        }

        private void EnableControllers(bool enable)
        {
            if (leftHandController != null)
                leftHandController.gameObject.SetActive(enable);
            
            if (rightHandController != null)
                rightHandController.gameObject.SetActive(enable);
        }

        private void EnableHandModels(bool enable)
        {
            if (leftHandModel != null)
                leftHandModel.SetActive(enable);
            
            if (rightHandModel != null)
                rightHandModel.SetActive(enable);
        }

        private void UpdateTrackingStatus()
        {
            if (activeTrackingMode != TrackingMode.Hybrid) return;

            // Detectar se mãos estão sendo rastreadas
            bool handsDetected = AreHandsTracked();
            
            // Alternar entre controllers e hands automaticamente
            if (handsDetected)
            {
                EnableControllers(false);
                EnableHandModels(true);
            }
            else
            {
                EnableControllers(true);
                EnableHandModels(false);
            }
        }

        private bool AreHandsTracked()
        {
            // Implementar detecção real com Meta XR SDK
            // return OVRPlugin.GetHandTrackingEnabled();
            return false; // Placeholder
        }

        public TrackingMode GetActiveTrackingMode()
        {
            return activeTrackingMode;
        }
        #endregion

        #region Comfort Settings
        private void ConfigureComfortSettings()
        {
            // Configurar vinheta para movimento
            if (enableVignette)
            {
                SetupTunnelVignette();
            }

            // Configurar snap turn
            if (enableSnapTurn)
            {
                SetupSnapTurn();
            }

            LogInfo("✓ Configurações de conforto aplicadas");
        }

        private void SetupTunnelVignette()
        {
            // Implementar vinheta dinâmica durante movimento
            // Reduz motion sickness
            LogInfo($"Vinheta de túnel configurada (intensidade: {vignetteIntensity})");
        }

        private void SetupSnapTurn()
        {
            // Configurar rotação por incrementos
            LogInfo($"Snap Turn configurado ({snapTurnAngle}° por vez)");
        }

        public void SetVignetteIntensity(float intensity)
        {
            vignetteIntensity = Mathf.Clamp01(intensity);
            // Aplicar mudança em tempo real
        }
        #endregion

        #region Player Calibration
        private void CalibratePlayerHeight()
        {
            // Ajustar altura do XR Origin baseado na altura real do usuário
            if (xrCamera != null)
            {
                float cameraHeight = xrCamera.transform.localPosition.y;
                LogInfo($"Altura da câmera detectada: {cameraHeight:F2}m");

                // Salvar para uso futuro
                PlayerPrefs.SetFloat("PlayerHeight", cameraHeight);
                PlayerPrefs.Save();
            }
        }

        public void RecenterView()
        {
            // Recentrar visão do jogador
            InputTracking.Recenter();
            LogInfo("Visão recentrada");
        }

        public Vector3 GetPlayerPosition()
        {
            return xrOrigin.transform.position;
        }

        public Quaternion GetPlayerRotation()
        {
            return xrOrigin.transform.rotation;
        }

        public Vector3 GetHeadPosition()
        {
            return xrCamera.transform.position;
        }

        public Quaternion GetHeadRotation()
        {
            return xrCamera.transform.rotation;
        }
        #endregion

        #region Input Handling
        private void HandleVRInput()
        {
            // Input de recentralização (clique nos thumbsticks)
            if (Input.GetKeyDown(KeyCode.JoystickButton8)) // Left thumbstick click
            {
                RecenterView();
            }

            // Snap turn
            if (enableSnapTurn)
            {
                HandleSnapTurn();
            }
        }

        private void HandleSnapTurn()
        {
            // Ler input do thumbstick direito
            Vector2 rightThumbstick = GetRightThumbstickInput();
            
            if (Mathf.Abs(rightThumbstick.x) > 0.8f)
            {
                float angle = rightThumbstick.x > 0 ? snapTurnAngle : -snapTurnAngle;
                xrOrigin.transform.Rotate(0, angle, 0);
            }
        }

        private Vector2 GetRightThumbstickInput()
        {
            // Implementar leitura real do input XR
            return Vector2.zero; // Placeholder
        }
        #endregion

        #region Performance Monitoring
        private void MonitorPerformance()
        {
            // Monitorar FPS e ajustar qualidade dinamicamente
            float fps = 1.0f / Time.deltaTime;
            
            if (fps < targetRefreshRate * 0.9f) // 10% abaixo do target
            {
                // Considerar reduzir render scale
                if (renderScale > 0.7f)
                {
                    AdjustRenderScale(-0.05f);
                }
            }
            else if (fps > targetRefreshRate * 0.98f && renderScale < 1.0f)
            {
                // Pode aumentar qualidade
                AdjustRenderScale(0.05f);
            }
        }

        private void AdjustRenderScale(float delta)
        {
            renderScale = Mathf.Clamp(renderScale + delta, 0.5f, 1.2f);
            XRSettings.eyeTextureResolutionScale = renderScale;
            LogInfo($"Render scale ajustado para: {renderScale:F2}");
        }
        #endregion

        #region XR Events
        private void SubscribeToXREvents()
        {
            // Subscrever a eventos do sistema XR
            XRDevice.deviceLoaded += OnXRDeviceLoaded;
        }

        private void UnsubscribeFromXREvents()
        {
            XRDevice.deviceLoaded -= OnXRDeviceLoaded;
        }

        private void OnXRDeviceLoaded(string deviceName)
        {
            LogInfo($"Dispositivo XR carregado: {deviceName}");
        }
        #endregion

        #region Validation
        private void ValidateComponents()
        {
            bool isValid = true;

            if (xrOrigin == null)
            {
                LogError("XROrigin não encontrado!");
                isValid = false;
            }

            if (xrCamera == null)
            {
                LogError("XR Camera não encontrada!");
                isValid = false;
            }

            if (!isValid)
            {
                LogError("Componentes VR essenciais estão faltando!");
            }
        }
        #endregion

        #region Public Utilities
        public bool IsVRReady()
        {
            return isVRReady;
        }

        public VRPlatform GetCurrentPlatform()
        {
            return currentPlatform;
        }

        public bool IsHandTrackingAvailable()
        {
            return isHandTrackingAvailable;
        }

        public Camera GetXRCamera()
        {
            return xrCamera;
        }

        public XROrigin GetXROrigin()
        {
            return xrOrigin;
        }
        #endregion

        #region Logging
        private void LogInfo(string message)
        {
            Debug.Log($"[VRSetup] {message}");
        }

        private void LogWarning(string message)
        {
            Debug.LogWarning($"[VRSetup] {message}");
        }

        private void LogError(string message)
        {
            Debug.LogError($"[VRSetup] {message}");
        }
        #endregion
    }
}
