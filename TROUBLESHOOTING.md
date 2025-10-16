# 🔧 Troubleshooting Guide - ZenVR

> Guia de resolução de problemas comuns

## Índice Rápido

- [Build & Deploy](#build--deploy)
- [VR Setup](#vr-setup)
- [Performance](#performance)
- [Networking](#networking)
- [APIs Externas](#apis-externas)
- [Segurança](#segurança)
- [Audio](#audio)

---

## 🏗️ Build & Deploy

### Problema: Build falha com erro "IL2CPP error"

**Sintoma**:
```
IL2CPP error for method 'System.Void Firebase.FirebaseApp::LogHeartbeat()'
```

**Solução**:
1. Delete a pasta `Library/Il2cppBuildCache/`
2. **Edit > Project Settings > Player > Other Settings**
3. Defina **API Compatibility Level**: `.NET Standard 2.1`
4. Rebuild

### Problema: APK muito grande (>1GB)

**Soluções**:

```csharp
// 1. Habilitar Split APKs
PlayerSettings.Android.buildApkPerCpuArchitecture = true;

// 2. Usar App Bundle ao invés de APK
// Build Settings > Build App Bundle (Google Play)

// 3. Configurar compressão
PlayerSettings.Android.useAPKExpansionFiles = true;
```

### Problema: "Keystore password incorrect"

**Solução**:
```bash
# Resetar keystore (CUIDADO: irá gerar nova assinatura!)
keytool -genkeypair -v -keystore zenvr-release.keystore -alias zenvr -keyalg RSA -keysize 2048 -validity 10000

# Ou recuperar senha do keystore existente
# Verifique em: Edit > Project Settings > Player > Publishing Settings
```

---

## 🥽 VR Setup

### Problema: "XR Plugin Management" não aparece

**Solução**:
1. **Window > Package Manager**
2. Instale: `XR Plugin Management`
3. Instale: `Oculus XR Plugin`
4. Reinicie Unity

### Problema: App não roda no Quest (tela preta)

**Checklist**:

- [ ] Developer Mode habilitado no Quest?
  - App Oculus (celular) > Devices > Headset Settings > Developer Mode
  
- [ ] Permissões de armazenamento concedidas?
  ```bash
  adb shell pm grant com.zenvr.meditation android.permission.READ_EXTERNAL_STORAGE
  ```

- [ ] Build Settings corretos?
  - Platform: Android
  - Texture Compression: ASTC
  - Minimum API Level: 29

### Problema: Controladores não respondem

**Solução**:

```csharp
// Verificar se Input System está configurado
// Edit > Project Settings > Player > Active Input Handling
// Deve estar: Both (legacy and new)

// Debugar inputs:
void Update()
{
    var devices = new List<UnityEngine.XR.InputDevice>();
    UnityEngine.XR.InputDevices.GetDevices(devices);
    
    foreach (var device in devices)
    {
        Debug.Log($"Device: {device.name} ({device.characteristics})");
    }
}
```

### Problema: Hand Tracking não funciona

**Causas Comuns**:

1. **Meta XR SDK não instalado**
   - Baixe de [developer.oculus.com](https://developer.oculus.com/downloads/package/unity-integration/)

2. **Permissões não concedidas**
   ```xml
   <!-- AndroidManifest.xml -->
   <uses-permission android:name="com.oculus.permission.HAND_TRACKING"/>
   <uses-feature android:name="oculus.software.handtracking" android:required="false"/>
   ```

3. **Hand Tracking desabilitado no Quest**
   - Settings > Device > Hands and Controllers > Hand Tracking

---

## ⚡ Performance

### Problema: FPS abaixo de 72

**Diagnóstico**:

```csharp
// Adicione ao GameManager para monitorar
void Update()
{
    float fps = 1.0f / Time.deltaTime;
    
    if (fps < 72)
    {
        Debug.LogWarning($"Low FPS: {fps:F1}");
        
        // Identificar culpados
        Debug.Log($"Draw Calls: {UnityEngine.Rendering.FrameDebugger.GetFrameEventCount()}");
        Debug.Log($"Tris: {UnityStats.triangles}");
        Debug.Log($"Verts: {UnityStats.vertices}");
    }
}
```

**Soluções**:

1. **Reduzir Draw Calls**
   ```csharp
   // Combinar meshes estáticas
   StaticBatchingUtility.Combine(gameObject);
   
   // Usar GPU Instancing
   material.enableInstancing = true;
   ```

2. **Otimizar Texturas**
   - Compressão ASTC para todas texturas
   - Mipmaps habilitados
   - Max Size: 2048x2048 (Quest 2)

3. **LOD (Level of Detail)**
   ```csharp
   LODGroup lodGroup = GetComponent<LODGroup>();
   LOD[] lods = new LOD[3];
   lods[0] = new LOD(0.6f, highDetailRenderers);
   lods[1] = new LOD(0.3f, mediumDetailRenderers);
   lods[2] = new LOD(0.1f, lowDetailRenderers);
   lodGroup.SetLODs(lods);
   ```

### Problema: Vazamento de memória

**Sintoma**: App fica lento após 20-30 minutos

**Diagnóstico**:
```csharp
// Memory Profiler
Window > Analysis > Memory Profiler

// Ou via código:
long totalMemory = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong();
Debug.Log($"Memory: {totalMemory / 1024 / 1024} MB");
```

**Soluções Comuns**:

1. **Limpar AudioClips**
   ```csharp
   if (audioClip != null)
   {
       audioClip.UnloadAudioData();
       Resources.UnloadAsset(audioClip);
   }
   ```

2. **Pooling de objetos**
   ```csharp
   // Ao invés de Instantiate/Destroy contínuo
   ObjectPooler.Instance.SpawnFromPool("SoundEffect", position);
   ```

3. **Garbage Collection manual**
   ```csharp
   // Após trocar de cena
   Resources.UnloadUnusedAssets();
   System.GC.Collect();
   ```

---

## 🌐 Networking

### Problema: Mirror "Server Not Responding"

**Checklist**:

- [ ] Firewall bloqueando porta?
  ```bash
  # Windows: Abrir porta 7777
  netsh advfirewall firewall add rule name="ZenVR" dir=in action=allow protocol=TCP localport=7777
  ```

- [ ] NetworkManager configurado?
  ```csharp
  // Verificar Transport
  NetworkManager.singleton.transport // Deve estar KCP ou Telepathy
  ```

- [ ] IP correto?
  ```csharp
  // Para testes locais
  NetworkManager.singleton.networkAddress = "localhost";
  
  // Para rede
  NetworkManager.singleton.networkAddress = "192.168.1.100";
  ```

### Problema: Alta latência em sessões de grupo

**Soluções**:

1. **Reduzir frequência de sync**
   ```csharp
   [SyncVar(hook = nameof(OnPositionChanged))]
   private Vector3 syncedPosition;
   
   [SerializeField] private float syncInterval = 0.1f; // 10 FPS ao invés de 72
   
   private float lastSyncTime;
   
   void Update()
   {
       if (isServer && Time.time - lastSyncTime > syncInterval)
       {
           syncedPosition = transform.position;
           lastSyncTime = Time.time;
       }
   }
   ```

2. **Usar Snapshot Interpolation**
   ```csharp
   NetworkTransform.clientAuthority = false;
   NetworkTransform.syncInterval = 0.1f;
   ```

---

## 🔌 APIs Externas

### Problema: OpenAI retorna 429 (Too Many Requests)

**Solução**:

```csharp
// Implementar backoff exponencial
private async Task<string> CallOpenAIWithRetry(string prompt, int maxRetries = 3)
{
    for (int i = 0; i < maxRetries; i++)
    {
        try
        {
            return await GeneratePersonalizedScript(prompt);
        }
        catch (RateLimitException)
        {
            int delayMs = (int)Math.Pow(2, i) * 1000; // 1s, 2s, 4s
            await Task.Delay(delayMs);
        }
    }
    
    // Fallback após todas tentativas
    return GetFallbackScript();
}
```

### Problema: Firebase "Network Error"

**Diagnóstico**:

```csharp
FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task =>
{
    var dependencyStatus = task.Result;
    
    if (dependencyStatus != DependencyStatus.Available)
    {
        Debug.LogError($"Firebase dependencies error: {dependencyStatus}");
        
        // Possíveis causas:
        // 1. google-services.json missing
        // 2. API keys incorretas
        // 3. App não registrado no Firebase Console
    }
});
```

**Soluções**:

1. **Verificar google-services.json**
   - Deve estar em `Assets/Plugins/Android/`
   - Package name deve corresponder exatamente

2. **Verificar conexão**
   ```csharp
   if (Application.internetReachability == NetworkReachability.NotReachable)
   {
       Debug.LogError("No internet connection");
       // Ativar modo offline
   }
   ```

3. **Limpar cache do Firebase**
   ```bash
   # Delete pastas:
   Library/Firebase/
   obj/
   Temp/
   
   # Reimporte SDK
   ```

---

## 🔐 Segurança

### Problema: AntiPiracyManager bloqueia build de desenvolvimento

**Solução**:

```csharp
#if UNITY_EDITOR
private void Awake()
{
    bypassValidation = true;
    Debug.LogWarning("⚠️ Security bypassed for Editor");
}
#endif
```

### Problema: "Meta Integrity Token failed"

**Causas**:

1. **App não aprovado pela Meta**
   - Apenas apps aprovados podem usar Platform Integrity API
   - Em desenvolvimento, usar modo de teste

2. **Implementação**:
   ```csharp
   #if UNITY_EDITOR || DEVELOPMENT_BUILD
   // Usar token mockado
   private IEnumerator ValidateMetaPlatformIntegrity()
   {
       Debug.Log("Using mock integrity token");
       isValidated = true;
       yield break;
   }
   #else
   // Código real de produção
   #endif
   ```

---

## 🔊 Audio

### Problema: Música não toca no Quest

**Checklist**:

- [ ] AudioClip importado corretamente?
  - Inspector > Load Type: `Compressed In Memory`
  - Compression Format: `Vorbis`

- [ ] AudioSource configurado?
  ```csharp
  AudioSource source = gameObject.AddComponent<AudioSource>();
  source.playOnAwake = false;
  source.spatialBlend = 0f; // 0 = 2D, 1 = 3D
  source.volume = 0.5f;
  ```

- [ ] Permissões de áudio?
  ```xml
  <!-- AndroidManifest.xml -->
  <uses-permission android:name="android.permission.RECORD_AUDIO"/>
  ```

### Problema: Audio crackling/popping

**Soluções**:

1. **Aumentar buffer size**
   ```csharp
   // Edit > Project Settings > Audio
   // DSP Buffer Size: Best Latency → Best Performance
   ```

2. **Usar Audio Mixer**
   ```csharp
   // Criar Audio Mixer Asset
   // Assets > Create > Audio Mixer
   
   // Aplicar ao AudioSource
   audioSource.outputAudioMixerGroup = mixerGroup;
   ```

3. **Pré-carregar clips**
   ```csharp
   void Start()
   {
       audioClip.LoadAudioData(); // Pré-carrega
   }
   ```

---

## 🆘 Suporte

### Logs Úteis

```bash
# Android Logcat (Unity logs)
adb logcat -s Unity

# Crash logs
adb pull /sdcard/Android/data/com.zenvr.meditation/files/crash.log

# Firebase Crashlytics
# Ver em: Firebase Console > Crashlytics
```

### Ferramentas de Debug

1. **Remote Debug (WiFi)**
   ```bash
   adb tcpip 5555
   adb connect QUEST_IP:5555
   ```

2. **Performance Profiler**
   ```
   Window > Analysis > Profiler
   # Conectar ao device via WiFi
   ```

3. **OVR Metrics Tool** (Meta)
   - Baixar de developer.oculus.com
   - Mostra FPS, CPU, GPU em tempo real no headset

### Contato

Se o problema persistir:

- 📧 Email: support@zenvr.app
- 💬 Discord: [ZenVR Community](https://discord.gg/zenvr)
- 📝 GitHub Issues: [github.com/zenvr/issues](https://github.com/zenvr/issues)

---

**Última Atualização**: 15/10/2025
