using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR;

namespace ZenVR.Meditation
{
    /// <summary>
    /// BreathingTracker - Detecta e rastreia padrões de respiração
    /// Usa movimento dos controladores VR como proxy para respiração
    /// </summary>
    public class BreathingTracker : MonoBehaviour
    {
        #region Configuration
        [Header("Tracking Settings")]
        [SerializeField] private bool useControllerTracking = true;
        [SerializeField] private bool useHandTracking = false;
        [SerializeField] private float breathDetectionThreshold = 0.005f;
        [SerializeField] private float smoothingFactor = 0.3f;

        [Header("Breath Guide")]
        [SerializeField] private bool enableVisualGuide = true;
        [SerializeField] private bool enableHapticFeedback = true;
        [SerializeField] private float inhaleSeconds = 4f;
        [SerializeField] private float holdSeconds = 2f;
        [SerializeField] private float exhaleSeconds = 6f;

        [Header("Calibration")]
        [SerializeField] private float calibrationDuration = 10f;
        [SerializeField] private bool autoCalibrate = true;

        // Estado
        private bool isTracking = false;
        private bool isCalibrated = false;
        private Vector3 baselinePosition;
        private float baselineMovement;
        private Vector3 lastPosition;
        private float currentBreathRate;
        private int breathCycleCount = 0;

        // Detecção de ciclo
        private bool isInhaling = false;
        private float cycleStartTime;
        private float inhaleDuration;
        private float exhaleDuration;

        // Controllers/Hands
        private InputDevice rightController;
        private InputDevice leftController;

        // Eventos
        public event Action<float> OnBreathCycleCompleted;
        public event Action OnInhaleStart;
        public event Action OnExhaleStart;
        #endregion

        #region Unity Lifecycle
        private void Start()
        {
            InitializeDevices();
        }

        private void Update()
        {
            if (!isTracking) return;

            if (useControllerTracking)
            {
                TrackControllerMovement();
            }

            if (enableVisualGuide)
            {
                UpdateBreathGuide();
            }
        }
        #endregion

        #region Initialization
        private void InitializeDevices()
        {
            // Obter controladores VR
            var rightHandDevices = new List<InputDevice>();
            InputDevices.GetDevicesAtXRNode(XRNode.RightHand, rightHandDevices);
            if (rightHandDevices.Count > 0)
            {
                rightController = rightHandDevices[0];
            }

            var leftHandDevices = new List<InputDevice>();
            InputDevices.GetDevicesAtXRNode(XRNode.LeftHand, leftHandDevices);
            if (leftHandDevices.Count > 0)
            {
                leftController = leftHandDevices[0];
            }

            if (rightController.isValid || leftController.isValid)
            {
                LogInfo("Controladores VR detectados");
            }
        }
        #endregion

        #region Tracking Control
        public void StartTracking(float breathGuideRate)
        {
            if (isTracking)
            {
                LogWarning("Tracking já está ativo");
                return;
            }

            inhaleSeconds = breathGuideRate * 0.4f;
            holdSeconds = breathGuideRate * 0.2f;
            exhaleSeconds = breathGuideRate * 0.4f;

            LogInfo($"Iniciando tracking de respiração (taxa: {breathGuideRate}s)");

            if (autoCalibrate && !isCalibrated)
            {
                StartCoroutine(CalibrateBaseline());
            }
            else
            {
                isTracking = true;
                cycleStartTime = Time.time;
            }
        }

        public void StopTracking()
        {
            isTracking = false;
            LogInfo($"Tracking parado. Ciclos completados: {breathCycleCount}");
        }

        public void ResetTracking()
        {
            breathCycleCount = 0;
            isCalibrated = false;
            LogInfo("Tracking resetado");
        }
        #endregion

        #region Calibration
        private IEnumerator CalibrateBaseline()
        {
            LogInfo("Iniciando calibração... Respire normalmente.");

            float elapsedTime = 0f;
            Vector3 totalMovement = Vector3.zero;
            int samples = 0;

            // Obter posição inicial
            if (rightController.isValid)
            {
                rightController.TryGetFeatureValue(CommonUsages.devicePosition, out lastPosition);
            }

            while (elapsedTime < calibrationDuration)
            {
                Vector3 currentPosition = Vector3.zero;
                
                if (rightController.isValid)
                {
                    rightController.TryGetFeatureValue(CommonUsages.devicePosition, out currentPosition);
                    float movement = Vector3.Distance(currentPosition, lastPosition);
                    totalMovement.y += movement;
                    lastPosition = currentPosition;
                    samples++;
                }

                elapsedTime += Time.deltaTime;
                yield return null;
            }

            // Calcular baseline
            if (samples > 0)
            {
                baselineMovement = totalMovement.y / samples;
                baselinePosition = lastPosition;
                isCalibrated = true;
                LogInfo($"✓ Calibração completa. Baseline: {baselineMovement:F4}");
            }

            isTracking = true;
            cycleStartTime = Time.time;
        }
        #endregion

        #region Movement Tracking
        private void TrackControllerMovement()
        {
            if (!rightController.isValid) return;

            Vector3 currentPosition;
            if (rightController.TryGetFeatureValue(CommonUsages.devicePosition, out currentPosition))
            {
                // Calcular movimento vertical (proxy para respiração)
                float verticalMovement = currentPosition.y - lastPosition.y;
                
                // Aplicar suavização
                float smoothedMovement = Mathf.Lerp(0f, verticalMovement, smoothingFactor);

                // Detectar inalação/exalação
                if (Mathf.Abs(smoothedMovement) > breathDetectionThreshold)
                {
                    if (smoothedMovement > 0 && !isInhaling)
                    {
                        // Começou a inalar
                        StartInhale();
                    }
                    else if (smoothedMovement < 0 && isInhaling)
                    {
                        // Começou a exalar
                        StartExhale();
                    }
                }

                lastPosition = currentPosition;
            }
        }

        private void StartInhale()
        {
            if (!isInhaling)
            {
                isInhaling = true;
                inhaleDuration = Time.time - cycleStartTime;
                OnInhaleStart?.Invoke();

                if (enableHapticFeedback)
                {
                    TriggerHapticPulse(0.1f, 0.1f);
                }

                LogInfo("→ Inalação");
            }
        }

        private void StartExhale()
        {
            if (isInhaling)
            {
                isInhaling = false;
                exhaleDuration = Time.time - cycleStartTime - inhaleDuration;
                
                // Ciclo completo
                CompleteBreathCycle();

                OnExhaleStart?.Invoke();

                if (enableHapticFeedback)
                {
                    TriggerHapticPulse(0.1f, 0.1f);
                }

                LogInfo("← Exalação");
            }
        }

        private void CompleteBreathCycle()
        {
            float cycleTime = Time.time - cycleStartTime;
            currentBreathRate = cycleTime;
            breathCycleCount++;

            LogInfo($"✓ Ciclo {breathCycleCount} completo ({cycleTime:F2}s)");

            OnBreathCycleCompleted?.Invoke(cycleTime);

            // Reset para próximo ciclo
            cycleStartTime = Time.time;
        }
        #endregion

        #region Breath Guide
        private void UpdateBreathGuide()
        {
            float timeSinceCycleStart = Time.time - cycleStartTime;
            float totalCycleTime = inhaleSeconds + holdSeconds + exhaleSeconds;
            float cycleProgress = timeSinceCycleStart % totalCycleTime;

            // Determinar fase atual
            if (cycleProgress < inhaleSeconds)
            {
                // Fase de inalação
                float inhaleProgress = cycleProgress / inhaleSeconds;
                UpdateVisualGuide("INSPIRE", inhaleProgress);
            }
            else if (cycleProgress < inhaleSeconds + holdSeconds)
            {
                // Fase de pausa
                UpdateVisualGuide("SEGURE", 1f);
            }
            else
            {
                // Fase de exalação
                float exhaleProgress = (cycleProgress - inhaleSeconds - holdSeconds) / exhaleSeconds;
                UpdateVisualGuide("EXPIRE", 1f - exhaleProgress);
            }
        }

        private void UpdateVisualGuide(string phase, float progress)
        {
            // TODO: Atualizar UI visual ou objeto 3D que representa o guia de respiração
            // Por exemplo: esfera que expande/contrai
        }
        #endregion

        #region Haptic Feedback
        private void TriggerHapticPulse(float amplitude, float duration)
        {
            if (!enableHapticFeedback) return;

            if (rightController.isValid)
            {
                rightController.SendHapticImpulse(0, amplitude, duration);
            }

            if (leftController.isValid)
            {
                leftController.SendHapticImpulse(0, amplitude, duration);
            }
        }
        #endregion

        #region Public Getters
        public bool IsTracking() => isTracking;
        public bool IsCalibrated() => isCalibrated;
        public float GetCurrentBreathRate() => currentBreathRate;
        public int GetBreathCycleCount() => breathCycleCount;
        public bool IsCurrentlyInhaling() => isInhaling;
        #endregion

        #region Logging
        private void LogInfo(string message)
        {
            Debug.Log($"[BreathingTracker] {message}");
        }

        private void LogWarning(string message)
        {
            Debug.LogWarning($"[BreathingTracker] {message}");
        }
        #endregion
    }
}
