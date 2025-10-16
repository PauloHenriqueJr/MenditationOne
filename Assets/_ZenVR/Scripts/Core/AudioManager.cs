using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ZenVR.Core
{
    /// <summary>
    /// AudioManager - Gerencia todo o áudio do aplicativo
    /// Música de fundo, narração, efeitos sonoros e mixagem
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        #region Audio Sources
        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource narrationSource;
        [SerializeField] private AudioSource ambientSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Volume Settings")]
        [SerializeField][Range(0f, 1f)] private float masterVolume = 1f;
        [SerializeField][Range(0f, 1f)] private float musicVolume = 0.5f;
        [SerializeField][Range(0f, 1f)] private float narrationVolume = 0.8f;
        [SerializeField][Range(0f, 1f)] private float ambientVolume = 0.6f;
        [SerializeField][Range(0f, 1f)] private float sfxVolume = 0.7f;

        [Header("Spatial Audio")]
        [SerializeField] private bool enableSpatialAudio = true;
        [SerializeField] private float spatialBlend = 1f;

        [Header("Audio Pools")]
        [SerializeField] private int audioSourcePoolSize = 10;

        // Pool de AudioSources para efeitos sonoros
        private Queue<AudioSource> audioSourcePool = new Queue<AudioSource>();
        private List<AudioSource> activeAudioSources = new List<AudioSource>();

        // Estado
        private bool isMusicPlaying = false;
        private bool isMusicPaused = false;
        private Coroutine fadeCoroutine;

        // Eventos
        public event System.Action<AudioClip> OnMusicStarted;
        public event System.Action OnMusicStopped;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            InitializeAudioSources();
            InitializeAudioPool();
            LoadVolumeSettings();
        }

        private void Start()
        {
            ApplyVolumeSettings();
        }
        #endregion

        #region Initialization
        private void InitializeAudioSources()
        {
            // Criar AudioSources se não existirem
            if (musicSource == null)
            {
                GameObject musicObj = new GameObject("MusicSource");
                musicObj.transform.SetParent(transform);
                musicSource = musicObj.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
            }

            if (narrationSource == null)
            {
                GameObject narrationObj = new GameObject("NarrationSource");
                narrationObj.transform.SetParent(transform);
                narrationSource = narrationObj.AddComponent<AudioSource>();
                narrationSource.loop = false;
                narrationSource.playOnAwake = false;
            }

            if (ambientSource == null)
            {
                GameObject ambientObj = new GameObject("AmbientSource");
                ambientObj.transform.SetParent(transform);
                ambientSource = ambientObj.AddComponent<AudioSource>();
                ambientSource.loop = true;
                ambientSource.playOnAwake = false;
            }

            if (sfxSource == null)
            {
                GameObject sfxObj = new GameObject("SFXSource");
                sfxObj.transform.SetParent(transform);
                sfxSource = sfxObj.AddComponent<AudioSource>();
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
            }

            // Configurar spatial audio
            if (enableSpatialAudio)
            {
                ConfigureSpatialAudio(musicSource);
                ConfigureSpatialAudio(ambientSource);
            }
        }

        private void ConfigureSpatialAudio(AudioSource source)
        {
            source.spatialBlend = spatialBlend;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.maxDistance = 50f;
            source.dopplerLevel = 0f;
        }

        private void InitializeAudioPool()
        {
            for (int i = 0; i < audioSourcePoolSize; i++)
            {
                GameObject poolObj = new GameObject($"PooledAudioSource_{i}");
                poolObj.transform.SetParent(transform);
                AudioSource poolSource = poolObj.AddComponent<AudioSource>();
                poolSource.playOnAwake = false;
                poolObj.SetActive(false);
                audioSourcePool.Enqueue(poolSource);
            }
        }

        private void LoadVolumeSettings()
        {
            masterVolume = PlayerPrefs.GetFloat("MasterVolume", 1f);
            musicVolume = PlayerPrefs.GetFloat("MusicVolume", 0.5f);
            narrationVolume = PlayerPrefs.GetFloat("NarrationVolume", 0.8f);
            ambientVolume = PlayerPrefs.GetFloat("AmbientVolume", 0.6f);
            sfxVolume = PlayerPrefs.GetFloat("SFXVolume", 0.7f);
        }

        private void ApplyVolumeSettings()
        {
            musicSource.volume = musicVolume * masterVolume;
            narrationSource.volume = narrationVolume * masterVolume;
            ambientSource.volume = ambientVolume * masterVolume;
            sfxSource.volume = sfxVolume * masterVolume;
        }
        #endregion

        #region Music Control
        public void PlayMusic(AudioClip clip, float volume = -1f, bool loop = true, bool fade = true)
        {
            if (clip == null)
            {
                Debug.LogWarning("[AudioManager] Clip de música é nulo");
                return;
            }

            if (isMusicPlaying && musicSource.clip == clip)
            {
                return; // Já está tocando
            }

            float targetVolume = volume >= 0 ? volume : musicVolume;

            if (fade && isMusicPlaying)
            {
                StartCoroutine(CrossfadeMusic(clip, targetVolume, loop));
            }
            else
            {
                musicSource.clip = clip;
                musicSource.volume = targetVolume * masterVolume;
                musicSource.loop = loop;
                musicSource.Play();
                isMusicPlaying = true;
                isMusicPaused = false;
                
                OnMusicStarted?.Invoke(clip);
            }
        }

        public void StopMusic(bool fade = true)
        {
            if (!isMusicPlaying) return;

            if (fade)
            {
                FadeOutMusic(1f);
            }
            else
            {
                musicSource.Stop();
                isMusicPlaying = false;
                OnMusicStopped?.Invoke();
            }
        }

        public void PauseMusic()
        {
            if (isMusicPlaying && !isMusicPaused)
            {
                musicSource.Pause();
                isMusicPaused = true;
            }
        }

        public void ResumeMusic()
        {
            if (isMusicPlaying && isMusicPaused)
            {
                musicSource.UnPause();
                isMusicPaused = false;
            }
        }

        public void SetMusicVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            musicSource.volume = musicVolume * masterVolume;
            SaveVolumeSettings();
        }

        private IEnumerator CrossfadeMusic(AudioClip newClip, float targetVolume, bool loop)
        {
            // Fade out da música atual
            float startVolume = musicSource.volume;
            float elapsed = 0f;
            float fadeDuration = 1f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                musicSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / fadeDuration);
                yield return null;
            }

            // Trocar clip
            musicSource.clip = newClip;
            musicSource.loop = loop;
            musicSource.Play();

            // Fade in da nova música
            elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                musicSource.volume = Mathf.Lerp(0f, targetVolume * masterVolume, elapsed / fadeDuration);
                yield return null;
            }

            musicSource.volume = targetVolume * masterVolume;
            OnMusicStarted?.Invoke(newClip);
        }
        #endregion

        #region Narration Control
        public void PlayNarration(AudioClip clip, float volume = -1f)
        {
            if (clip == null)
            {
                Debug.LogWarning("[AudioManager] Clip de narração é nulo");
                return;
            }

            float targetVolume = volume >= 0 ? volume : narrationVolume;

            // Reduzir música durante narração
            if (isMusicPlaying)
            {
                StartCoroutine(DuckMusicForNarration(clip.length));
            }

            narrationSource.clip = clip;
            narrationSource.volume = targetVolume * masterVolume;
            narrationSource.Play();
        }

        public void StopNarration()
        {
            narrationSource.Stop();
        }

        public void SetNarrationVolume(float volume)
        {
            narrationVolume = Mathf.Clamp01(volume);
            narrationSource.volume = narrationVolume * masterVolume;
            SaveVolumeSettings();
        }

        private IEnumerator DuckMusicForNarration(float duration)
        {
            float originalVolume = musicSource.volume;
            float duckedVolume = originalVolume * 0.3f; // Reduzir para 30%
            float fadeTime = 0.5f;

            // Fade down
            float elapsed = 0f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                musicSource.volume = Mathf.Lerp(originalVolume, duckedVolume, elapsed / fadeTime);
                yield return null;
            }

            // Esperar narração
            yield return new WaitForSeconds(duration - fadeTime);

            // Fade up
            elapsed = 0f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                musicSource.volume = Mathf.Lerp(duckedVolume, originalVolume, elapsed / fadeTime);
                yield return null;
            }

            musicSource.volume = originalVolume;
        }
        #endregion

        #region Ambient Sound Control
        public void PlayAmbient(AudioClip clip, float volume = -1f, bool loop = true)
        {
            if (clip == null)
            {
                Debug.LogWarning("[AudioManager] Clip de ambiente é nulo");
                return;
            }

            float targetVolume = volume >= 0 ? volume : ambientVolume;

            ambientSource.clip = clip;
            ambientSource.volume = targetVolume * masterVolume;
            ambientSource.loop = loop;
            ambientSource.Play();
        }

        public void StopAmbient(bool fade = true)
        {
            if (fade)
            {
                StartCoroutine(FadeOutSource(ambientSource, 1f));
            }
            else
            {
                ambientSource.Stop();
            }
        }

        public void SetAmbientVolume(float volume)
        {
            ambientVolume = Mathf.Clamp01(volume);
            ambientSource.volume = ambientVolume * masterVolume;
            SaveVolumeSettings();
        }
        #endregion

        #region SFX Control
        public void PlaySFX(AudioClip clip, float volume = -1f, Vector3? position = null)
        {
            if (clip == null)
            {
                Debug.LogWarning("[AudioManager] Clip de SFX é nulo");
                return;
            }

            float targetVolume = volume >= 0 ? volume : sfxVolume;

            if (position.HasValue)
            {
                // Usar AudioSource da pool para som 3D
                AudioSource pooledSource = GetPooledAudioSource();
                if (pooledSource != null)
                {
                    pooledSource.transform.position = position.Value;
                    pooledSource.spatialBlend = 1f;
                    pooledSource.volume = targetVolume * masterVolume;
                    pooledSource.PlayOneShot(clip);
                    StartCoroutine(ReturnToPoolAfterPlay(pooledSource, clip.length));
                }
            }
            else
            {
                // Som 2D simples
                sfxSource.PlayOneShot(clip, targetVolume * masterVolume);
            }
        }

        public void SetSFXVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
            sfxSource.volume = sfxVolume * masterVolume;
            SaveVolumeSettings();
        }

        private AudioSource GetPooledAudioSource()
        {
            if (audioSourcePool.Count > 0)
            {
                AudioSource source = audioSourcePool.Dequeue();
                source.gameObject.SetActive(true);
                activeAudioSources.Add(source);
                return source;
            }

            // Pool está vazio, criar novo temporariamente
            GameObject tempObj = new GameObject("TempAudioSource");
            tempObj.transform.SetParent(transform);
            AudioSource tempSource = tempObj.AddComponent<AudioSource>();
            tempSource.playOnAwake = false;
            activeAudioSources.Add(tempSource);
            return tempSource;
        }

        private IEnumerator ReturnToPoolAfterPlay(AudioSource source, float delay)
        {
            yield return new WaitForSeconds(delay);

            if (activeAudioSources.Contains(source))
            {
                activeAudioSources.Remove(source);
            }

            source.Stop();
            source.clip = null;
            source.gameObject.SetActive(false);
            audioSourcePool.Enqueue(source);
        }
        #endregion

        #region Fade Effects
        public void FadeOutMusic(float duration)
        {
            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
            }
            fadeCoroutine = StartCoroutine(FadeOutSource(musicSource, duration));
        }

        public void FadeInMusic(float duration)
        {
            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
            }
            fadeCoroutine = StartCoroutine(FadeInSource(musicSource, musicVolume * masterVolume, duration));
        }

        private IEnumerator FadeOutSource(AudioSource source, float duration)
        {
            float startVolume = source.volume;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                source.volume = Mathf.Lerp(startVolume, 0f, elapsed / duration);
                yield return null;
            }

            source.volume = 0f;
            source.Stop();
            
            if (source == musicSource)
            {
                isMusicPlaying = false;
                OnMusicStopped?.Invoke();
            }
        }

        private IEnumerator FadeInSource(AudioSource source, float targetVolume, float duration)
        {
            source.volume = 0f;
            if (!source.isPlaying)
            {
                source.Play();
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                source.volume = Mathf.Lerp(0f, targetVolume, elapsed / duration);
                yield return null;
            }

            source.volume = targetVolume;
        }
        #endregion

        #region Master Volume Control
        public void SetMasterVolume(float volume)
        {
            masterVolume = Mathf.Clamp01(volume);
            ApplyVolumeSettings();
            SaveVolumeSettings();
        }

        public float GetMasterVolume()
        {
            return masterVolume;
        }
        #endregion

        #region Persistence
        private void SaveVolumeSettings()
        {
            PlayerPrefs.SetFloat("MasterVolume", masterVolume);
            PlayerPrefs.SetFloat("MusicVolume", musicVolume);
            PlayerPrefs.SetFloat("NarrationVolume", narrationVolume);
            PlayerPrefs.SetFloat("AmbientVolume", ambientVolume);
            PlayerPrefs.SetFloat("SFXVolume", sfxVolume);
            PlayerPrefs.Save();
        }
        #endregion

        #region Public Getters
        public bool IsMusicPlaying() => isMusicPlaying;
        public bool IsMusicPaused() => isMusicPaused;
        public AudioClip GetCurrentMusic() => musicSource.clip;
        #endregion
    }
}
