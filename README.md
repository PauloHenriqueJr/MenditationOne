# ZenVR - Meditação Imersiva com IA

![ZenVR Banner](https://placehold.co/1200x300/000000/FFFFFF/png?text=ZenVR)

**ZenVR** é uma aplicação de meditação imersiva desenvolvida em Unity para as plataformas Meta Quest e Steam VR. O projeto combina ambientes 3D serenos com inteligência artificial para criar sessões de meditação guiada personalizadas, focadas no bem-estar de adultos entre 25 e 45 anos.

## 🚀 Visão Geral do Projeto

O objetivo do ZenVR é oferecer uma fuga do estresse diário através de experiências de meditação profundas e personalizadas. Utilizando o poder da IA, o aplicativo adapta o conteúdo, a duração e o tom da narração ao estado emocional do usuário, proporcionando uma jornada de autoconhecimento única e eficaz.

- **Plataforma Principal:** Meta Quest 2/3/Pro
- **Plataforma Secundária:** Steam VR
- **Público-Alvo:** Adultos (25-45 anos) interessados em bem-estar e mindfulness.
- **Lançamento Previsto:** Q1 2026

## 🛠️ Stack de Tecnologia

Este projeto utiliza tecnologias de ponta para garantir uma experiência de alta qualidade, segura e escalável.

| Categoria             | Tecnologia / SDK                               | Versão          | Propósito                                       |
| --------------------- | ---------------------------------------------- | --------------- | ----------------------------------------------- |
| **Engine**            | Unity                                          | 2023.3 LTS      | Engine principal de desenvolvimento             |
| **VR/XR**             | XR Interaction Toolkit (XRI)                   | 3.0+            | Interações VR cross-platform                    |
|                       | Meta XR SDK                                    | v60+            | Funcionalidades específicas do ecossistema Meta |
|                       | OpenXR                                         | -               | Padrão de compatibilidade para VR               |
| **Backend & Auth**    | Firebase SDK (Auth, Firestore, Analytics)      | 11.x+           | Autenticação, banco de dados e análise de dados |
| **Networking**        | Mirror Networking                              | 2024.x          | Sessões de meditação em grupo                   |
| **Inteligência Artificial** | OpenAI API (GPT-4)                             | -               | Geração de scripts de meditação personalizados  |
|                       | ElevenLabs API                                 | -               | Narração de voz neural para as meditações       |
| **Segurança**         | Meta Platform Integrity API                    | -               | Validação de autenticidade da plataforma (anti-pirataria) |
| **Linguagens**        | C# 11, JSON, HLSL                              | -               | Lógica, configuração e shaders customizados     |
| **Bibliotecas**       | Newtonsoft.Json                                | 13.x            | Serialização/Desserialização de dados JSON      |

## ⚙️ Instruções de Setup do Projeto

Siga os passos abaixo para configurar o ambiente de desenvolvimento e executar o projeto.

### Pré-requisitos

1. **Unity Hub** e **Unity 2023.3.x LTS** com os módulos de build para Android e Windows.
2. **Meta Quest Developer Hub (MQDH)** para facilitar o deploy e debugging no Quest.
3. **Conta de desenvolvedor Meta e Firebase** devidamente configuradas.
4. **Chaves de API** para:
   - OpenAI
   - ElevenLabs
   - Firebase (configuração `google-services.json`)

### Passos de Configuração

1. **Clonar o Repositório:**
   ```bash
   git clone https://github.com/your-username/zenvr-project.git
   cd zenvr-project
   ```

2. **Abrir no Unity:**
   - Adicione o projeto clonado ao Unity Hub.
   - Abra o projeto com a versão **Unity 2023.3.x LTS**. O Unity irá importar todos os assets e pacotes.

3. **Configurar o Firebase:**
   - Siga o [guia oficial do Firebase para Unity](https://firebase.google.com/docs/unity/setup).
   - Baixe o arquivo de configuração `google-services.json` (para Android) do seu projeto Firebase.
   - Coloque o arquivo em `Assets/_ZenVR/Config/`.

4. **Integrar os SDKs:**
   - Através do **Package Manager** do Unity, instale os seguintes pacotes:
     - `XR Interaction Toolkit` (versão 3.0 ou superior)
     - `Input System`
     - `TextMeshPro`
   - Importe o **Meta XR SDK v60+** e o **Mirror Networking** da Unity Asset Store ou via UPM.

5. **Configurar Chaves de API:**
   - No Unity Editor, localize o GameObject `[AI_CONTROLLER]` na cena `MainMenu`.
   - No `OpenAIController`, insira sua chave da API da OpenAI.
   - Faça o mesmo para o `VoiceNarrator` com a chave da ElevenLabs.
   > **Nota de Segurança:** Para produção, estas chaves devem ser gerenciadas de forma segura (ex: via server-side ou Azure Key Vault), e não hardcoded no cliente.

6. **Configurações de Build (Build Settings):**
   - Mude a plataforma para **Android**.
   - **Player Settings > Other Settings:**
     - **Scripting Backend:** IL2CPP
     - **API Compatibility Level:** .NET Framework
     - **Stripping Level:** High
     - **Target Architectures:** ARM64
     - **Minimum API Level:** 29 (Android 10)
   - **Player Settings > XR Plug-in Management:**
     - Habilite **OpenXR**.
     - Adicione os `Interaction Profiles` para Meta Touch, Oculus Touch, etc.
     - Configure o `Meta Quest Feature Group`.

7. **Executar o Projeto:**
   - Conecte seu Meta Quest via Link/AirLink ou use o Play mode no Editor para testar com o headset.

## 📚 Documentação do Projeto

Para manter o projeto organizado e facilitar a colaboração, a documentação está dividida em vários arquivos:

- **[USER_MANUAL.md](./USER_MANUAL.md):** Guia completo para o usuário final.
- **[API_DOCUMENTATION.md](./API_DOCUMENTATION.md):** Detalhes sobre a integração com APIs externas (OpenAI, Firebase, etc.).
- **[SECURITY_GUIDE.md](./SECURITY_GUIDE.md):** Checklist e estratégias de segurança e anti-pirataria.
- **[MONETIZATION_STRATEGY.md](./MONETIZATION_STRATEGY.md):** Detalhes sobre o modelo Freemium e KPIs.
- **[TROUBLESHOOTING.md](./TROUBLESHOOTING.md):** Guia para resolver problemas e bugs comuns.

## 🗓️ Cronograma de Implementação

O desenvolvimento está organizado em sprints de 2 semanas:

- **Sprint 1 (Semana 1-2):** Core VR + Menu básico
- **Sprint 2 (Semana 3-4):** Sistema de meditação + IA
- **Sprint 3 (Semana 5-6):** Segurança + monetização
- **Sprint 4 (Semana 7-8):** Polimento + testes

---
*Este README é um documento vivo e será atualizado conforme o projeto evolui.*