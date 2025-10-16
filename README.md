# 🧘 ZenVR - Meditação Imersiva com IA

![Unity Version](https://img.shields.io/badge/Unity-2023.3%20LTS-blue)
![Platform](https://img.shields.io/badge/Platform-Meta%20Quest%202%2F3%2FPro-green)
![License](https://img.shields.io/badge/License-Proprietary-red)
![Status](https://img.shields.io/badge/Status-In%20Development-yellow)

> Aplicativo de meditação em VR com personalização por IA, desenvolvido para Meta Quest 2/3/Pro

## 📋 Índice

- [Visão Geral](#visão-geral)
- [Características Principais](#características-principais)
- [Requisitos do Sistema](#requisitos-do-sistema)
- [Instalação e Setup](#instalação-e-setup)
- [Arquitetura do Projeto](#arquitetura-do-projeto)
- [Configuração de APIs](#configuração-de-apis)
- [Build e Deploy](#build-e-deploy)
- [Testes](#testes)
- [Troubleshooting](#troubleshooting)
- [Contribuindo](#contribuindo)
- [Roadmap](#roadmap)
- [Licença](#licença)

## 🎯 Visão Geral

**ZenVR** é um aplicativo de meditação imersiva em realidade virtual que combina ambientes 3D deslumbrantes, narração guiada personalizada por IA (GPT-4), e tracking de bem-estar para proporcionar uma experiência transformadora de meditação.

### Público-Alvo
- Adultos entre 25-45 anos
- Interessados em bem-estar e saúde mental
- Usuários de Meta Quest 2/3/Pro
- Mercados: Brasil (primário), América Latina, EUA

### Data de Lançamento Prevista
**Q1 2026** (Março 2026)

## ✨ Características Principais

### 🌳 Ambientes Imersivos 3D
- **Floresta Zen**: Sons da natureza, chuva suave, animais
- **Praia Cósmica**: Ondas do mar, galáxias, aurora boreal
- **Montanha Sagrada**: Templo tibetano, sinos, vista panorâmica
- **Espaço Interior**: Geometria fractal, música binaural

### 🤖 Personalização por IA
- Análise de humor em tempo real
- Scripts de meditação gerados por GPT-4
- Narração sintetizada via ElevenLabs
- Adaptação de duração e técnicas

### 📊 Tracking de Progresso
- Detecção de respiração via controladores VR
- Sistema de XP e levels (Iniciante → Zen Master)
- Streak de dias consecutivos
- Métricas de calma e bem-estar

### 👥 Recursos Sociais
- Sessões de meditação em grupo (até 32 pessoas)
- Salas privadas e públicas
- Chat de voz durante sessões

### 🔐 Sistema de Segurança Multicamadas
- Meta Platform Integrity API
- Validação de licença server-side
- Verificação de APK signature
- Heartbeat contínuo durante uso
- Proteção anti-root/debugging

## 💻 Requisitos do Sistema

### Desenvolvimento
- **Unity**: 2023.3.x LTS ou superior
- **IDE**: Visual Studio 2022 ou JetBrains Rider
- **Sistema Operacional**: Windows 10/11 (64-bit)
- **RAM**: Mínimo 16GB
- **GPU**: NVIDIA GTX 1060 ou equivalente
- **Espaço em Disco**: 20GB livres

### SDKs Necessários
```
Unity XR Interaction Toolkit: 3.0+
Meta XR SDK: v60+
OpenXR Plugin: Latest
Firebase SDK: 11.x
Mirror Networking: 2024.x
Newtonsoft.Json: 13.x
```

### Hardware de Teste
- **Meta Quest 2** (mínimo)
- **Meta Quest 3** ou **Quest Pro** (recomendado)
- Cabo Link ou Air Link configurado

## 🚀 Instalação e Setup

### 1. Clonar o Repositório
```bash
git clone https://github.com/your-org/zenvr.git
cd zenvr
```

### 2. Abrir no Unity
1. Abra o **Unity Hub**
2. Clique em **Add** > **Add project from disk**
3. Navegue até a pasta do projeto
4. Certifique-se de usar Unity 2023.3 LTS

### 3. Instalar Dependências

#### Meta XR SDK
1. Acesse [Meta Developer Downloads](https://developer.oculus.com/downloads/package/unity-integration/)
2. Baixe a versão mais recente do Meta XR All-in-One SDK
3. Importe via **Assets > Import Package > Custom Package**

#### Firebase SDK
1. Baixe [Firebase Unity SDK](https://firebase.google.com/download/unity)
2. Importe os seguintes pacotes:
   - `FirebaseAuth.unitypackage`
   - `FirebaseFirestore.unitypackage`
   - `FirebaseAnalytics.unitypackage`
   - `FirebaseRemoteConfig.unitypackage`

#### XR Interaction Toolkit
```
Window > Package Manager > Unity Registry
Instalar: XR Interaction Toolkit (3.0+)
Instalar: XR Plugin Management
```

### 4. Configurar Firebase

1. Acesse [Firebase Console](https://console.firebase.google.com/)
2. Crie um novo projeto: **ZenVR-Production**
3. Adicione um app Android com package name: `com.zenvr.meditation`
4. Baixe `google-services.json`
5. Coloque em `Assets/Plugins/Android/`

### 5. Configurar API Keys

Crie o arquivo `Assets/_ZenVR/Config/api_keys.json`:

```json
{
  "openai_api_key": "sk-your-key-here",
  "elevenlabs_api_key": "your-key-here",
  "firebase_web_api_key": "your-key-here"
}
```

⚠️ **IMPORTANTE**: Nunca commite este arquivo no Git!

### 6. Configurar Build Settings

1. **File > Build Settings**
2. Selecione **Android**
3. Clique em **Switch Platform**
4. Configure:
   - **Texture Compression**: ASTC
   - **Minimum API Level**: Android 10.0 (API Level 29)
   - **Target API Level**: Android 13.0 (API Level 33)
   - **Scripting Backend**: IL2CPP
   - **Target Architectures**: ARM64

### 7. Configurar XR

1. **Edit > Project Settings > XR Plug-in Management**
2. Aba **Android**:
   - ☑️ Oculus
   - ☑️ OpenXR
3. **OpenXR Settings**:
   - Interaction Profile: Oculus Touch Controller Profile
   - Render Mode: Multi-pass

## 🏗️ Arquitetura do Projeto

### Estrutura de Pastas

```
Assets/
├── _ZenVR/                          # Root do projeto
│   ├── Scripts/
│   │   ├── Core/                    # Sistemas centrais
│   │   │   ├── GameManager.cs      # ⭐ Gerenciador principal
│   │   │   ├── SceneManager.cs
│   │   │   └── AudioManager.cs     # ⭐ Sistema de áudio
│   │   ├── VR/                      # Sistemas VR
│   │   │   ├── VRSetup.cs          # ⭐ Setup e config VR
│   │   │   ├── HandTracking.cs
│   │   │   └── TeleportSystem.cs
│   │   ├── Meditation/              # Lógica de meditação
│   │   │   ├── MeditationSession.cs # ⭐ Controle de sessões
│   │   │   ├── BreathingTracker.cs # ⭐ Tracking respiração
│   │   │   └── MoodDetector.cs
│   │   ├── AI/                      # Integração IA
│   │   │   ├── OpenAIController.cs  # ⭐ GPT-4 integration
│   │   │   ├── PersonalizationEngine.cs
│   │   │   └── VoiceNarrator.cs
│   │   ├── Security/                # Anti-pirataria
│   │   │   ├── LicenseValidator.cs
│   │   │   ├── MetaIntegrityCheck.cs
│   │   │   └── AntiPiracyManager.cs # ⭐ Sistema de segurança
│   │   ├── UI/                      # Interface VR
│   │   │   ├── MainMenuVR.cs       # ⭐ Menu principal
│   │   │   ├── ProgressUI.cs
│   │   │   └── SettingsPanel.cs
│   │   └── Networking/              # Backend
│   │       ├── FirebaseManager.cs   # ⭐ Firebase integration
│   │       ├── UserProfile.cs
│   │       └── SocialFeatures.cs
│   ├── Scenes/
│   │   ├── MainMenu.unity
│   │   ├── MeditationSpace.unity
│   │   ├── ForestAmbient.unity
│   │   ├── BeachAmbient.unity
│   │   └── MountainAmbient.unity
│   ├── Prefabs/
│   ├── Materials/
│   ├── Audio/
│   ├── Textures/
│   └── Config/                      # Configurações JSON
│       ├── meditation_sessions.json # ⭐ Definição de sessões
│       ├── ai_prompts.json          # ⭐ Prompts da IA
│       └── monetization_config.json # ⭐ Config de monetização
```

⭐ = Arquivos críticos já implementados

### Diagrama de Arquitetura

```
┌─────────────────────────────────────────────────────────┐
│                     GameManager                         │
│           (Singleton, Orquestra todo o app)             │
└────────┬──────────┬──────────┬──────────┬──────────────┘
         │          │          │          │
    ┌────▼────┐ ┌──▼────┐ ┌───▼────┐ ┌───▼─────────┐
    │ VRSetup │ │ Audio │ │Firebase│ │AntiPiracy   │
    │         │ │Manager│ │Manager │ │Manager      │
    └────┬────┘ └───────┘ └───┬────┘ └─────────────┘
         │                    │
    ┌────▼──────────┐    ┌───▼────────────┐
    │ MeditationSession│  │  OpenAI        │
    │                  │  │  Controller    │
    └──────────────────┘  └────────────────┘
```

### Padrões de Design Utilizados

- **Singleton**: GameManager, AudioManager
- **Observer**: Eventos para comunicação entre sistemas
- **Factory**: Criação de sessões de meditação
- **Strategy**: Diferentes tipos de meditação
- **State Machine**: Estados de sessão

## 🔑 Configuração de APIs

### OpenAI GPT-4

1. Crie uma conta em [platform.openai.com](https://platform.openai.com/)
2. Gere uma API Key em **API Keys**
3. Configure limites de uso (recomendado: $50/mês)
4. Adicione a key em `api_keys.json`

**Uso esperado**: ~10,000 requisições/mês (usuários ativos)

### ElevenLabs (Text-to-Speech)

1. Crie conta em [elevenlabs.io](https://elevenlabs.io/)
2. Escolha um plano Creator ($22/mês) ou Pro ($99/mês)
3. Gere API Key em **Profile > API Keys**
4. Adicione em `api_keys.json`

**Uso esperado**: ~100,000 caracteres/mês

### Firebase

Siga a documentação em `FIREBASE_SETUP.md` (a ser criado)

## 🏗️ Build e Deploy

### Build para Meta Quest (Android)

```bash
# Via Unity Editor
File > Build Settings > Build

# Via Command Line
unity -quit -batchmode -projectPath . -executeMethod BuildScript.BuildAndroid
```

### Configurações de Build de Produção

```csharp
// BuildSettings
{
    "il2cpp": true,
    "strippingLevel": "High",
    "compressionMethod": "LZ4HC",
    "targetArchitectures": "ARM64",
    "debugBuild": false,
    "developmentBuild": false
}
```

### Upload para Meta Store

1. Crie conta de desenvolvedor em [developer.oculus.com](https://developer.oculus.com/)
2. Configure app no Meta Quest Store
3. Upload via **Release Channel > Alpha**
4. Submeta para revisão

**Taxa de aprovação média**: 7-14 dias

## 🧪 Testes

### Testes Unitários

```bash
# Rodar todos os testes
Window > General > Test Runner
```

### Testes em Device

1. Habilite **Developer Mode** no Quest:
   - App Oculus no celular > Headset Settings > Developer Mode
2. Conecte via USB-C
3. Build and Run no Unity

### Checklist de QA

- [ ] Todas as sessões de meditação carregam
- [ ] IA gera scripts personalizados
- [ ] Audio toca sem problemas
- [ ] Tracking de respiração funciona
- [ ] Sistema de segurança valida corretamente
- [ ] FPS mantém 72+ no Quest 2
- [ ] Sem vazamento de memória após 30min
- [ ] Hand tracking alterna com controllers

## 🐛 Troubleshooting

Consulte `TROUBLESHOOTING.md` para problemas comuns e soluções.

## 🤝 Contribuindo

Este é um projeto privado. Para contribuir:

1. Crie uma branch: `git checkout -b feature/nova-feature`
2. Commit suas mudanças: `git commit -m 'Add nova feature'`
3. Push para a branch: `git push origin feature/nova-feature`
4. Abra um Pull Request

### Padrões de Código

- **Nomenclatura**: PascalCase para classes, camelCase para métodos
- **Comentários**: Em português, XML docs para métodos públicos
- **Formatação**: Use .editorconfig incluído

## 📅 Roadmap

### Fase 1: MVP (Dezembro 2025)
- [x] Arquitetura base
- [x] Sistema de meditação core
- [x] Integração IA
- [ ] 3 ambientes completos
- [ ] Sistema de segurança

### Fase 2: Beta (Janeiro 2026)
- [ ] Sessões em grupo
- [ ] 50+ meditações
- [ ] Conquistas e gamificação
- [ ] Modo offline

### Fase 3: Lançamento (Março 2026)
- [ ] Aprovação Meta Store
- [ ] Marketing e ASO
- [ ] Onboarding de usuários
- [ ] Suporte 24/7

### Pós-Lançamento
- [ ] Apple Vision Pro port
- [ ] PSVR 2 port
- [ ] Meditações ao vivo
- [ ] Professores famosos

## 📊 KPIs de Sucesso

- **DAU/MAU Ratio**: >30%
- **D1 Retention**: >40%
- **D7 Retention**: >20%
- **Free to Paid**: >5%
- **Churn Rate**: <10%/mês
- **Session Completion**: >80%

## 📄 Licença

Copyright © 2025 ZenVR. Todos os direitos reservados.

Este é um software proprietário. Uso não autorizado é estritamente proibido.

## 📞 Contato

- **Email**: dev@zenvr.app
- **Discord**: [ZenVR Community](https://discord.gg/zenvr)
- **Twitter**: [@ZenVR_Official](https://twitter.com/zenvr_official)

---

**Desenvolvido com 💙 para transformar o bem-estar mental através da VR**
