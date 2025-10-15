// SPDX-License-Identifier: MIT
// ZenVR - MeditationSession.cs

using System;
using System.Collections.Generic;
using UnityEngine;
using ZenVR.Core;

namespace ZenVR.Meditation
{
    public enum MeditationType
    {
        Breathwork,
        BodyScan,
        Mindfulness,
        Custom
    }

    public enum UserMood
    {
        Neutral,
        Calm,
        Anxious,
        Sad,
        Energetic
    }

    public interface IMeditationSession
    {
        void StartSession();
        void PauseSession();
        void EndSession();
        void TrackBreathing(float intensity01);
        void UpdateProgress(float deltaTime);
        void SendAnalyticsData();
        bool IsCompleted { get; }
        float ElapsedSeconds { get; }
    }

    public sealed class MeditationSession : MonoBehaviour, IMeditationSession
    {
        [Header("Session Config")]
        public MeditationType type = MeditationType.Mindfulness;
        [Tooltip("Duração em minutos")] public float duration = 10f;
        public AudioClip backgroundMusic;

        [Header("AI Integration")]
        public string aiPersonalizationPrompt = "";
        public bool useVoiceNarration = true;

        [Header("Runtime State (readonly)")]
        [SerializeField] private bool isRunning;
        [SerializeField] private bool isPaused;
        [SerializeField] private float elapsedSeconds;
        [SerializeField] private int earnedXp;
        [SerializeField] private int streakDelta;

        private AudioSource musicSource;

        public bool IsCompleted => elapsedSeconds >= (duration * 60f) - 0.01f;
        public float ElapsedSeconds => elapsedSeconds;

        private void Awake()
        {
            musicSource = gameObject.GetComponent<AudioSource>();
            if (musicSource == null) musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
        }

        private void Update()
        {
            if (!isRunning || isPaused) return;
            UpdateProgress(Time.deltaTime);
        }

        // Métodos obrigatórios
        public void StartSession()
        {
            if (isRunning) return;

            isRunning = true;
            isPaused = false;
            elapsedSeconds = 0f;
            earnedXp = 0;
            streakDelta = 0;

            if (backgroundMusic != null)
            {
                musicSource.clip = backgroundMusic;
                musicSource.volume = 0.6f;
                musicSource.Play();
            }

            ZenLogger.Info($"Sessão iniciada: {type} por {duration} min");
        }

        public void PauseSession()
        {
            if (!isRunning) return;
            isPaused = !isPaused;
            if (musicSource != null)
            {
                if (isPaused) musicSource.Pause(); else musicSource.UnPause();
            }
            ZenLogger.Info(isPaused ? "Sessão pausada" : "Sessão retomada");
        }

        public void EndSession()
        {
            if (!isRunning) return;
            isRunning = false;

            if (musicSource != null && musicSource.isPlaying)
            {
                musicSource.Stop();
            }

            // Cálculo simples de XP baseado no progresso
            float completion = Mathf.Clamp01(elapsedSeconds / Mathf.Max(1f, duration * 60f));
            earnedXp = Mathf.RoundToInt(50 * completion + (useVoiceNarration ? 5 : 0));
            streakDelta = completion >= 0.9f ? 1 : 0;

            SendAnalyticsData();
            ZenLogger.Info($"Sessão finalizada. XP: {earnedXp}, Streak+{streakDelta}");
        }

        public void TrackBreathing(float intensity01)
        {
            // intensity01 deve variar entre 0 e 1 conforme o ciclo respiratório
            intensity01 = Mathf.Clamp01(intensity01);
            // Ex.: poderíamos ajustar o volume/mix conforme respiração
            if (musicSource != null)
            {
                musicSource.volume = Mathf.Lerp(0.45f, 0.75f, intensity01);
            }
        }

        public void UpdateProgress(float deltaTime)
        {
            elapsedSeconds += Mathf.Max(0f, deltaTime);
            if (IsCompleted)
            {
                EndSession();
            }
        }

        public void SendAnalyticsData()
        {
            try
            {
                var payload = new Dictionary<string, object>
                {
                    {"type", type.ToString()},
                    {"durationMin", duration},
                    {"elapsedSec", Mathf.FloorToInt(elapsedSeconds)},
                    {"xp", earnedXp},
                    {"streakDelta", streakDelta},
                };
                GameManager.Instance.SendAnalytics(IsCompleted ? AnalyticsEvent.SessionCompleted : AnalyticsEvent.SessionAbandoned, payload);
            }
            catch (Exception ex)
            {
                ZenLogger.Exception(ex, "Falha ao enviar analytics da sessão");
            }
        }
    }
}
