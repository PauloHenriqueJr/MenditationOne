# 🔐 Security Guide - ZenVR

> Guia completo de segurança e proteção anti-pirataria

## Índice

1. [Visão Geral](#visão-geral)
2. [Camadas de Proteção](#camadas-de-proteção)
3. [Implementação Anti-Pirataria](#implementação-anti-pirataria)
4. [Validação de Licença](#validação-de-licença)
5. [Checklist de Segurança](#checklist-de-segurança)
6. [Resposta a Incidentes](#resposta-a-incidentes)
7. [Compliance e Privacidade](#compliance-e-privacidade)

---

## 🛡️ Visão Geral

O ZenVR implementa um sistema de segurança **multicamadas** para proteger contra:

- ✅ Pirataria e cópias não autorizadas
- ✅ Modificação do APK
- ✅ Dispositivos rooteados/comprometidos
- ✅ Emuladores e ambientes de teste
- ✅ Ataques man-in-the-middle
- ✅ Engenharia reversa

### Princípios de Segurança

1. **Defense in Depth**: Múltiplas camadas independentes
2. **Fail Secure**: Falha de forma segura, bloqueando acesso
3. **Least Privilege**: Acesso mínimo necessário
4. **Continuous Validation**: Verificações durante todo o uso
5. **Server Authority**: Servidor tem a palavra final

---

## 🔒 Camadas de Proteção

### Camada 1: Meta Platform Integrity

**Objetivo**: Validar que o app roda em dispositivo Meta Quest legítimo

```csharp
// AntiPiracyManager.cs
private IEnumerator ValidateMetaPlatformIntegrity()
{
    // 1. Gerar nonce único
    string nonce = GenerateNonce();
    
    // 2. Solicitar token de integridade da Meta
    string integrityToken = await OVRPlatform.GetPlatformIntegrityToken(nonce);
    
    // 3. Enviar para servidor para validação
    bool isValid = await ValidateTokenOnServer(integrityToken, nonce);
    
    if (!isValid)
    {
        HandlePiracyDetected();
    }
}
```

**Frequência**: A cada 10 minutos durante uso

**Bypass Difficulty**: ⭐⭐⭐⭐⭐ (Muito Difícil)

### Camada 2: Validação de Licença Server-Side

**Objetivo**: Verificar que a licença do usuário é válida

```csharp
private IEnumerator ValidateServerLicense()
{
    LicenseValidationRequest request = new LicenseValidationRequest
    {
        deviceId = deviceFingerprint,
        appChecksum = appChecksum,
        timestamp = DateTime.UtcNow.Ticks,
        platform = Application.platform.ToString(),
        version = Application.version
    };

    string signature = GenerateHMAC(request);
    
    // Enviar para servidor
    UnityWebRequest www = UnityWebRequest.Post(licenseServerUrl, JsonUtility.ToJson(request));
    www.SetRequestHeader("X-App-Signature", signature);
    
    yield return www.SendWebRequest();
    
    // Processar resposta
    LicenseValidationResponse response = JsonUtility.FromJson<LicenseValidationResponse>(www.downloadHandler.text);
    
    isValidated = response.valid;
}
```

**Frequência**: 
- Inicial: No startup
- Contínua: A cada 5-10 minutos (aleatório)
- Retomada: Quando app volta do background

**Bypass Difficulty**: ⭐⭐⭐⭐ (Difícil)

### Camada 3: Verificação de Integridade do APK

**Objetivo**: Detectar modificações no pacote do app

#### 3.1 Signature Validation

```csharp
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
        byte[] signatureBytes = signatures[0].Call<byte[]>("toByteArray");
        string signatureHash = ComputeSHA256(signatureBytes);

        // Comparar com hash esperado
        string expectedHash = "YOUR_RELEASE_SIGNATURE_HASH_HERE";
        return signatureHash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase);
    }
    catch (Exception e)
    {
        LogError($"Signature validation failed: {e.Message}");
        return false;
    }
    #endif

    return true; // Outras plataformas
}
```

**Hash da Assinatura de Release**: 
```
SHA-256: A1:B2:C3:D4:E5:F6:...
```
*Substituir pelo hash real após geração de keystore*

#### 3.2 Critical Files Checksum

```csharp
private bool ValidateCriticalFiles()
{
    Dictionary<string, string> expectedChecksums = new Dictionary<string, string>
    {
        { "Assembly-CSharp.dll", "abc123..." },
        { "UnityEngine.dll", "def456..." },
        { "ZenVR.Core.dll", "ghi789..." }
    };

    foreach (var file in expectedChecksums)
    {
        byte[] fileBytes = File.ReadAllBytes(file.Key);
        string actualChecksum = ComputeSHA256(fileBytes);
        
        if (actualChecksum != file.Value)
        {
            LogError($"File modified: {file.Key}");
            return false;
        }
    }

    return true;
}
```

**Frequência**: No startup e a cada 15 minutos

**Bypass Difficulty**: ⭐⭐⭐⭐ (Difícil)

### Camada 4: Device Environment Checks

**Objetivo**: Detectar ambientes comprometidos

#### 4.1 Root Detection

```csharp
private bool CheckForRoot()
{
    string[] rootIndicators = new string[]
    {
        "/system/app/Superuser.apk",
        "/system/xbin/su",
        "/system/bin/su",
        "/data/local/xbin/su",
        "/data/local/bin/su",
        "/system/sd/xbin/su",
        "/system/bin/failsafe/su",
        "/sbin/su"
    };

    foreach (string path in rootIndicators)
    {
        if (File.Exists(path))
        {
            LogWarning($"Root detected: {path}");
            return true;
        }
    }

    // Verificar comandos SU
    try
    {
        Process process = new Process();
        process.StartInfo.FileName = "su";
        process.StartInfo.UseShellExecute = false;
        process.StartInfo.RedirectStandardOutput = true;
        process.Start();
        
        return true; // Se conseguiu executar, device está rooteado
    }
    catch
    {
        return false;
    }
}
```

#### 4.2 Emulator Detection

```csharp
private bool CheckForEmulator()
{
    #if UNITY_ANDROID
    string model = SystemInfo.deviceModel.ToLower();
    string device = SystemInfo.deviceName.ToLower();
    
    string[] emulatorIndicators = new string[]
    {
        "generic", "emulator", "sdk", "google_sdk", "vbox", "genymotion"
    };

    foreach (string indicator in emulatorIndicators)
    {
        if (model.Contains(indicator) || device.Contains(indicator))
        {
            LogWarning($"Emulator detected: {model} / {device}");
            return true;
        }
    }
    #endif

    return false;
}
```

**Ação**: 
- Root: ⚠️ Warning (permitir mas registrar)
- Emulator: 🚫 Block (não permitir)

**Bypass Difficulty**: ⭐⭐⭐ (Médio)

### Camada 5: Heartbeat de Sessão

**Objetivo**: Manter validação contínua durante uso

```csharp
public IEnumerator SessionHeartbeat()
{
    while (GameManager.Instance.GetCurrentState() == GameState.InSession)
    {
        // Esperar 5 minutos
        yield return new WaitForSeconds(300f);

        // Validar licença
        yield return StartCoroutine(ValidateServerLicense());

        if (!isValidated)
        {
            LogError("Heartbeat validation failed - Ending session");
            HandlePiracyDetected();
            yield break;
        }

        // Enviar telemetria
        SendHeartbeat();
    }
}

private void SendHeartbeat()
{
    Dictionary<string, object> data = new Dictionary<string, object>
    {
        { "device_id", deviceFingerprint },
        { "session_duration", Time.time },
        { "timestamp", DateTime.UtcNow.ToString("O") }
    };

    // Enviar para analytics (Firebase)
    FirebaseAnalytics.LogEvent("session_heartbeat", data);
}
```

**Frequência**: A cada 5 minutos durante sessão

**Bypass Difficulty**: ⭐⭐⭐⭐ (Difícil)

### Camada 6: Code Obfuscation

**Objetivo**: Dificultar engenharia reversa

#### Build Settings

```csharp
// Build/BuildSettings.cs
public class BuildSettings
{
    public static void ConfigureSecuritySettings()
    {
        // IL2CPP (mais seguro que Mono)
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        
        // Stripping Level máximo
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        
        // Code protection
        PlayerSettings.Android.useCustomKeystore = true;
        
        // ProGuard/R8 (Android)
        PlayerSettings.Android.minifyRelease = true;
        PlayerSettings.Android.minifyWithR8 = true;
    }
}
```

#### String Encryption

```csharp
// Encriptar strings sensíveis
public static class SecureStrings
{
    private static string key = "YOUR_ENCRYPTION_KEY";
    
    public static string GetAPIEndpoint()
    {
        // String encriptada em base64
        string encrypted = "ZmlyZWJhc2UuY29tL2FwaS92MS8=";
        return Decrypt(encrypted, key);
    }
    
    private static string Decrypt(string cipherText, string key)
    {
        byte[] cipherBytes = Convert.FromBase64String(cipherText);
        byte[] keyBytes = Encoding.UTF8.GetBytes(key);
        
        using (Aes aes = Aes.Create())
        {
            aes.Key = keyBytes;
            // ... implementar decriptação
        }
    }
}
```

**Bypass Difficulty**: ⭐⭐⭐⭐⭐ (Muito Difícil)

---

## 🔑 Validação de Licença

### Fluxo Completo

```
┌─────────────────────────────────────────────────────────┐
│                   App Startup                           │
└────────────────────┬────────────────────────────────────┘
                     │
     ┌───────────────▼───────────────┐
     │  1. Generate Device Fingerprint │
     └───────────────┬───────────────┘
                     │
     ┌───────────────▼───────────────┐
     │  2. Calculate App Checksum     │
     └───────────────┬───────────────┘
                     │
     ┌───────────────▼───────────────┐
     │  3. Meta Integrity Check       │
     └───────────────┬───────────────┘
                     │
          ┌──────────▼──────────┐
          │  Valid?             │
          └──┬──────────────┬───┘
             │              │
            Yes            No
             │              │
     ┌───────▼──────┐  ┌───▼────────────┐
     │  4. Server   │  │  Block Access  │
     │  Validation  │  │  & Report      │
     └───────┬──────┘  └────────────────┘
             │
     ┌───────▼───────┐
     │  5. Start App │
     └───────┬───────┘
             │
     ┌───────▼────────────────┐
     │  6. Continuous         │
     │  Validation (5-10min)  │
     └────────────────────────┘
```

### Device Fingerprinting

```csharp
private string GenerateDeviceFingerprint()
{
    StringBuilder fingerprint = new StringBuilder();

    // 1. Device Unique Identifier
    fingerprint.Append(SystemInfo.deviceUniqueIdentifier);
    fingerprint.Append("|");
    
    // 2. Device Model
    fingerprint.Append(SystemInfo.deviceModel);
    fingerprint.Append("|");
    
    // 3. Operating System
    fingerprint.Append(SystemInfo.operatingSystem);
    fingerprint.Append("|");
    
    // 4. App Identifier
    fingerprint.Append(Application.identifier);
    fingerprint.Append("|");
    
    // 5. Processor Info
    fingerprint.Append(SystemInfo.processorType);
    
    // Hash final
    string hash = ComputeSHA256(Encoding.UTF8.GetBytes(fingerprint.ToString()));
    
    return hash;
}
```

**Nota**: Device fingerprint é usado como identificador único e anônimo do dispositivo.

### Server-Side Validation

#### Endpoint: `/api/v1/validate-license`

**Request**:
```json
{
  "device_id": "a1b2c3d4e5f6...",
  "app_checksum": "9876543210...",
  "timestamp": 1679123456789,
  "platform": "Android",
  "version": "1.0.0",
  "signature": "HMAC-SHA256..."
}
```

**Response (Valid)**:
```json
{
  "valid": true,
  "is_premium": false,
  "expiration_date": 1710659456789,
  "features": ["basic_sessions", "3_environments"]
}
```

**Response (Invalid)**:
```json
{
  "valid": false,
  "reason": "license_expired",
  "message": "Sua licença expirou. Por favor, renove."
}
```

#### Python Implementation (Flask)

```python
# server/validate.py
from flask import Flask, request, jsonify
import hmac
import hashlib
import time
from database import get_license

app = Flask(__name__)
SECRET_KEY = "YOUR_SECRET_KEY_HERE"

@app.route('/api/v1/validate-license', methods=['POST'])
def validate_license():
    data = request.get_json()
    
    # 1. Verificar assinatura HMAC
    signature = data.pop('signature')
    expected_sig = generate_hmac(data, SECRET_KEY)
    
    if not hmac.compare_digest(signature, expected_sig):
        return jsonify({
            'valid': False,
            'reason': 'invalid_signature'
        }), 403
    
    # 2. Verificar timestamp (prevenir replay attacks)
    timestamp = data['timestamp']
    if abs(time.time() * 1000 - timestamp) > 60000:  # 1 minuto
        return jsonify({
            'valid': False,
            'reason': 'timestamp_expired'
        }), 403
    
    # 3. Buscar licença no banco
    license = get_license(data['device_id'])
    
    if not license:
        return jsonify({
            'valid': False,
            'reason': 'license_not_found'
        }), 404
    
    # 4. Verificar checksum
    if license['app_checksum'] != data['app_checksum']:
        # App foi modificado!
        log_piracy_attempt(data['device_id'], 'checksum_mismatch')
        return jsonify({
            'valid': False,
            'reason': 'app_modified'
        }), 403
    
    # 5. Verificar expiração
    if license['expires_at'] < time.time() * 1000:
        return jsonify({
            'valid': False,
            'reason': 'license_expired'
        }), 403
    
    # 6. Tudo OK!
    return jsonify({
        'valid': True,
        'is_premium': license['is_premium'],
        'expiration_date': license['expires_at'],
        'features': license['features']
    }), 200

def generate_hmac(data, key):
    message = json.dumps(data, sort_keys=True)
    return hmac.new(
        key.encode(),
        message.encode(),
        hashlib.sha256
    ).hexdigest()
```

---

## ✅ Checklist de Segurança

### Pré-Build

- [ ] API Keys movidas para Remote Config
- [ ] Strings sensíveis encriptadas
- [ ] IL2CPP habilitado
- [ ] Stripping Level = High
- [ ] ProGuard/R8 configurado
- [ ] Keystore de release gerado
- [ ] Hash da assinatura documentado

### Build

- [ ] Build em modo Release (não Development)
- [ ] Debug symbols removidos
- [ ] Compression habilitada (LZ4HC)
- [ ] Split APKs por arquitetura
- [ ] App Bundle gerado (.aab)

### Pós-Build

- [ ] APK assinado com keystore de release
- [ ] Checksum do APK documentado
- [ ] Teste em device real (não emulador)
- [ ] Validação de licença funcionando
- [ ] Meta Integrity funcionando
- [ ] Heartbeat funcionando

### Servidor

- [ ] HTTPS habilitado (TLS 1.3)
- [ ] Rate limiting configurado
- [ ] Firewall configurado (Cloudflare)
- [ ] Database backups agendados
- [ ] Logs de segurança ativos
- [ ] Monitoramento de tentativas de pirataria

---

## 🚨 Resposta a Incidentes

### Detecção de Pirataria

Quando pirataria é detectada:

```csharp
private void HandlePiracyDetected()
{
    // 1. Registrar tentativa
    RecordPiracyAttempt();
    
    // 2. Notificar servidor
    SendPiracyReport();
    
    // 3. Mostrar mensagem ao usuário
    ShowPiracyMessage();
    
    // 4. Bloquear funcionalidades
    DisableApp();
}

private void RecordPiracyAttempt()
{
    Dictionary<string, object> data = new Dictionary<string, object>
    {
        { "device_fingerprint", deviceFingerprint },
        { "timestamp", DateTime.UtcNow.ToString("O") },
        { "reason", "validation_failed" },
        { "app_version", Application.version },
        { "device_model", SystemInfo.deviceModel }
    };

    // Enviar para Firebase Analytics
    FirebaseAnalytics.LogEvent("piracy_detected", data);
    
    // Salvar localmente para análise
    PlayerPrefs.SetString("piracy_log", JsonUtility.ToJson(data));
}

private void ShowPiracyMessage()
{
    Debug.LogError("⚠️⚠️⚠️ CÓPIA NÃO AUTORIZADA DETECTADA ⚠️⚠️⚠️");
    Debug.LogError("Por favor, adquira o ZenVR na Meta Quest Store oficial.");
    Debug.LogError("https://www.oculus.com/experiences/quest/zenvr");
    
    // TODO: Mostrar UI modal bloqueante
}

private void DisableApp()
{
    // Aguardar 5 segundos
    StartCoroutine(QuitApplicationDelayed(5f));
}
```

### Dashboard de Monitoramento

Métricas a monitorar:

- **Piracy Attempt Rate**: % de tentativas detectadas
- **License Validation Success Rate**: % de validações bem-sucedidas
- **Geographic Distribution**: Onde estão os piratas?
- **Modified APK Signatures**: Quais versões modificadas circulam?

### Ação Corretiva

1. **Curto Prazo** (Imediato):
   - Bloquear device fingerprints suspeitos
   - Revogar licenças comprometidas
   - Atualizar checksums de validação

2. **Médio Prazo** (1-7 dias):
   - Lançar hotfix com nova proteção
   - Reportar sites de pirataria
   - Enviar DMCA takedowns

3. **Longo Prazo** (Após análise):
   - Fortalecer camadas bypassed
   - Implementar novas validações
   - Melhorar ofuscação de código

---

## 🔒 Compliance e Privacidade

### LGPD (Lei Geral de Proteção de Dados)

**Dados Coletados**:
- ✅ Device fingerprint (anonimizado)
- ✅ Métricas de uso
- ✅ Tentativas de pirataria

**Dados NÃO Coletados**:
- ❌ Informações pessoais identificáveis
- ❌ Localização precisa
- ❌ Contatos
- ❌ Dados biométricos

### Transparência

Incluir na **Política de Privacidade**:

```
O ZenVR coleta dados anonimizados do dispositivo para validar 
licenças e prevenir uso não autorizado. Nenhuma informação 
pessoal é coletada sem consentimento explícito.
```

### Retention Policy

- **Logs de validação**: 90 dias
- **Tentativas de pirataria**: 1 ano
- **Perfis de usuário**: Até exclusão da conta

---

## 📊 Métricas de Sucesso

### KPIs de Segurança

| Métrica | Meta | Atual |
|---------|------|-------|
| Taxa de Pirataria | <5% | TBD |
| Validações Bem-Sucedidas | >95% | TBD |
| False Positives | <1% | TBD |
| Tempo de Response | <2h | TBD |

### ROI de Segurança

**Investimento**:
- Desenvolvimento: ~80 horas
- Manutenção servidor: $30/mês
- Monitoramento: 5 horas/semana

**Retorno Esperado**:
- Redução de pirataria em 70-80%
- Proteção de ~$50k/ano em receita

---

## 📚 Recursos Adicionais

- [Meta Platform Integrity Docs](https://developer.oculus.com/documentation/unity/ps-platform-integrity/)
- [OWASP Mobile Security](https://owasp.org/www-project-mobile-security/)
- [Android Security Best Practices](https://developer.android.com/topic/security/best-practices)

---

**Última Revisão**: 15/10/2025  
**Próxima Revisão**: 15/01/2026  
**Responsável**: Security Team
