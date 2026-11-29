# Ecos de Baía Cinzenta — o jogo

Adaptação jogável de [*Ecos de Baía Cinzenta*](https://github.com/juninmd/ecos-de-baia-cinzenta), thriller noir cyberpunk. Você é **Gabriel "Gabo" Moretti**, detetive da Divisão de Casos Esquecidos, investigando sob chuva perpétua numa cidade dominada pela **Aeterna Corp**.

Gênero: aventura de investigação em terceira pessoa. Primeiro alvo jogável: **Parte I · A Chuva (caps. 1–4)** — o corpo com lentes no lugar dos olhos e o pendrive com a Aria.

## Requisitos

- Unity **6000.0 LTS** (projeto criado para `6000.0.30f1`; qualquer 6000.0.x serve)
- Binários (texturas, modelos, áudio) vão direto no Git, sem LFS — ver `docs/ASSETS.md`

## Primeiros passos

1. Clone e abra a pasta no Unity Hub (**Add project from disk**).
2. Se o Unity perguntar sobre o novo Input System, aceite (reinicia o editor).
3. Menu **Ecos ▸ Criar cena protótipo (Cap. 1 · A Chuva)** — configura o URP e gera a cena `Assets/_Project/Scenes/Cap01_AChuva.unity`.
4. Aperte **Play**.
5. Faça commit dos `.meta` e `ProjectSettings/` que o Unity gerou na primeira abertura.

Controles: **WASD/analógico** anda · **Shift** corre · **mouse/analógico direito** câmera · **E/A** examina · **Esc/Start** pausa.

## Estrutura

```
Assets/_Project/
  Scripts/
    Core/           GameManager (estado, pausa), GameInput (teclado + gamepad)
    Player/         PlayerController (CharacterController, relativo à câmera)
    Camera/         ThirdPersonCamera (órbita com colisão)
    Investigation/  ClueData (ScriptableObject), ClueObject, CaseFile (dossiê), Interactor
    Editor/         PrototypeSceneBuilder (menu Ecos)
  Scenes/  Prefabs/  Materials/  Art/  Audio/  Data/Clues/  Settings/
Packages/manifest.json   URP, Input System, Cinemachine, Timeline, uGUI
```

Código no namespace `Ecos.*`, em dois assemblies (`EcosDeBaiaCinzenta` e `.Editor`).

## Próximos passos

Ver [docs/ROADMAP.md](docs/ROADMAP.md).
