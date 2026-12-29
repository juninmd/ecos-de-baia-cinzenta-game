# Arquitetura e protótipo jogável

Base jogável (vertical slice) do *Ecos de Baía Cinzenta*: terceira pessoa sobre o ombro, noir chuvoso,
investigação com luta, tiro pontual e bullet time. Este documento responde ao pedido de arquitetura:
estrutura de pastas, checklist de setup, plano em etapas e onde mora cada sistema.

## 1. Pedido → onde está no código

| Pedido | No projeto | Estado |
| --- | --- | --- |
| `BulletTimeController` (timeScale + fixedDeltaTime + recurso) | `Core/TimeController` (dono único do `Time.timeScale`, ajusta `fixedDeltaTime`), `Combat/FocusAbility` + `FocusMeter` (barra: recarrega devagar e a cada golpe) | pronto |
| Shootdodge | `Combat/MeleeCombat.Dodge` + `Player/PlayerController.StartDive` + `Player/DiveMath` (esquiva mirando vira mergulho) | pronto (seção 10) |
| Efeito do bullet time na tela | `Fx/FocusVolumeDriver` (Volume URP) | pronto; pitch no AudioMixer pendente |
| `HealthAndHealingSystem` | `Combat/Health` + `HealthPool` (vida de jogador e inimigos), `Items/FirstAid` (regras) + `Items/FirstAidKit` (analgésico, curativo, sangramento) | pronto |
| `IInteractable` + `PlayerInteractor` | `Investigation/IInteractable` + `Investigation/Interactor` (proximidade, aviso `[E]` no HUD) | pronto |
| Pistas e dossiê | `Investigation/ClueData` (ScriptableObject), `ClueObject`, `CaseFile` | pronto |
| Conversa com NPC e exame de pista (retrato + caixa de texto) | `Dialogue/DialogueRunner` + `DialogueCursor` (regras), caixa em `UI/PrototypeHud.Dialogue`, retrato canônico do Gabo em `Art/Sprites/Portrait_Gabo.png` | pronto (retrato do Gabo canônico; demais NPCs com inicial) |
| HUD que orienta | `UI/PrototypeHud.Guidance`: marcador do objetivo com distância, lista de pistas da cena, aviso de contra-ataque / esquiva, aviso de progresso salvo | pronto |
| Coletar itens | `Items/Pickup` (analgésico e curativo) | pronto; munição pendente |
| Câmera sobre o ombro com mira | `Camera/CameraTargetRig` (Cinemachine 3 `ThirdPersonFollow`, uma câmera só que afasta em combate) + `LookMath` (giro igual em qualquer FPS) | pronto |
| Controle estilo Max Payne (corpo segue a câmera, modelo encara o passo; recua só com alvo travado) | `Player/PlayerController` + `LocomotionMath`; opções em `Core/GameSettings` (pausa) | pronto |
| Movimento com peso (gruda no chão, rampa íngreme, inércia, inclinação na curva, agachar, deslize, vault/escalada, dano de queda) | `Player/PlayerController` + `Player/MovementMath`; fontes e licenças em `THIRD_PARTY_NOTICES.md` (seção 17) | pronto, sem playtest |
| Arma com raycast, empurrão em Rigidbody, faísca | `Combat/Pistol` + `Magazine`, `Fx/Impacts` | pronto (1 arma) |
| Ragdoll ao zerar a vida | `Characters/RagdollRig` (skill `personagens-fisica`) | pronto |
| Último recurso (last man standing do Max Payne 3) | `Combat/LastStand` + `LastStandMath` (regras puras), aviso em `UI/PrototypeHud.LastStand` | pronto (seção 9) |
| Efeitos de tiro e ambiente (impacto por material, sangue, cápsulas, cano, bala lenta, explosão, chuva reativa, relâmpago, sons sintetizados) | `Effects/*` com `EffectsDirector` como entrada; regras puras em `SurfaceMath`, `EffectsMath`, `SfxSynth`. Lista numerada em `docs/EFEITOS.md` | pronto, não testado no editor |
| Cena de teste noir | `Editor/PrototypeSceneBuilder` (gera `Cap01_AChuva`) | pronto |
| Cenário, clima e trilha noir reutilizáveis | `Level/*` (plantas + `NoirKit` + `BlueprintRules`), `Atmosphere/*` (clima por zona), `Audio/NoirScore` e `CityAmbience`; montagem em `Editor/PrototypeSceneBuilder.Blueprint` e `Editor/LevelTemplates`. Guia em `docs/AMBIENTE.md` | pronto, não testado no editor |
| Armas em `ScriptableObject` (3 armas, recuo, decals), decals, IA com NavMesh | `Combat/Arsenal` + `Combat/WeaponData` + `Combat/WeaponStats`: pistola, escopeta e submetralhadora, reserva por arma, dispersão e recuo. `Combat/EnemyGunner`: capanga armado com rajada e flanco. Mecânicas de arma, armas brancas e skins em `Weapons/` (ver `docs/ARMAS.md`). Decals e NavMesh ainda pendentes | seções 11, 12 e 18 |

Os nomes do pedido não foram criados como classes novas: os sistemas já existiam com outro nome e
duplicar daria dois donos para a mesma regra.

## 2. Estrutura de pastas

```
Assets/_Project/
  Scripts/                 namespace Ecos.*, um módulo por pasta
    Core/                  estado do jogo, tempo, input
    Player/  Camera/       movimento e câmera
    Combat/                vida, luta, pistola, Foco, IA dos inimigos
    Items/                 primeiros socorros e itens do cenário
    Investigation/         interação, pistas, dossiê
    Dialogue/              conversas e exame de pistas
    Characters/            ragdoll, IK, reação a golpe
    Chapter/  Cinematics/  roteiro do capítulo e cutscenes
    Save/  UI/  Fx/  Audio/  Tools/
    Level/                 plantas dos níveis (só dados), kit de peças noir e regras
    Atmosphere/            clima por zona: névoa, luz, chuva e pós de interior
    Effects/               efeitos por material, sangue, cápsulas, bullet time visual, sons sintetizados
    Editor/                geradores de cena, prefabs e build
    Tests/EditMode/        testes das regras puras
  Scenes/  Prefabs/  Data/  Materials/  Settings/
  Art/  Audio/             assets de terceiros (CC0), separados por origem
vendor/                    skills oficiais da Unity (não é código do jogo)
tools/typecheck/           confere o C# sem abrir a Unity (ver seção 7)
```

Não existe pasta `ThirdParty/`: o repositório é público e só entra asset redistribuível. O que vem de
fora fica em `Art/` e `Audio/`, em subpastas com o nome da origem (`PolyHaven`, `Quaternius_UAL`,
`ambientCG`), com crédito em `CREDITS.md`.

## 3. Checklist de setup

1. Unity Hub: instalar exatamente a versão de `ProjectSettings/ProjectVersion.txt`.
2. Abrir a pasta do projeto. Os pacotes vêm de `Packages/manifest.json`: URP, Input System,
   Cinemachine 3, Timeline, glTFast, Test Framework. Não é preciso instalar nada à mão.
3. Aceitar o novo Input System se o editor perguntar (ele reinicia).
4. Menu **Ecos ▸ Criar cena protótipo**: configura o URP e gera a cena. Ao abrir o projeto com a
   cena desatualizada, isso roda sozinho.
5. Play. Testes: **Window ▸ General ▸ Test Runner ▸ EditMode**.
6. Opcional, para agente de IA: o pacote MCP for Unity já vem no manifest (pin `#v10.3.0`). Abra o editor
   e confira **Window ▸ MCP for Unity** conectado; o servidor está em `opencode.json` e precisa de `uv`
   (`uvx`). Sem editor aberto, a ferramenta responde vazio.

Pacotes do pedido que ficaram de fora, e por quê:

| Sugerido | Decisão |
| --- | --- |
| Starter Assets (Third Person) | não: `PlayerController` próprio já cobre pulo, esquiva, mira e lock-on |
| ProBuilder | não: a cena é gerada por código, sem edição manual para versionar |
| AI Navigation | ainda não: os inimigos andam com `CharacterController` e desvio por `Steer`. NavMesh entra quando a geometria do capítulo fechar (seção 12) |
| Ink / Yarn Spinner | não: as falas ficam no próprio objeto da cena, escritas pelo gerador (`PrototypeSceneBuilder.Dialogue`) |
| Mixamo, Asset Store, Unity Particle Pack | proibidos aqui (licença não permite redistribuir em repositório público). Em uso: Quaternius (personagem e animações Humanoid), Poly Haven (props), ambientCG (materiais), Kenney (som) |

## 4. Etapas

| # | Etapa | Como testar | Estado |
| --- | --- | --- | --- |
| 1 | Cena noir + jogador + Cinemachine | andar, pular e mirar no beco com chuva | feito |
| 2 | Pistola + raycast + ragdoll | atirar em capanga e em caixote; o corpo cai com física | feito |
| 3 | Bullet time + cura | Tab desacelera o mundo; C cura aos poucos; o golpe forte do chefe faz sangrar e B estanca | feito |
| 4 | `IInteractable` + pistas + itens | E examina, fala com o Silva e pega analgésico e curativo | feito |
| 5 | Armas em `ScriptableObject` (escopeta, submetralhadora), reserva de munição, recuo, decals | trocar de arma; munição acaba e é coletada | feito (decals pendentes) |
| 6 | IA com NavMesh: patrulha, visão e tiro | inimigo contorna obstáculo e perde o jogador de vista | feito sem NavMesh (seção 12) |
| 7 | Diálogo com retrato e caixa de texto | E no Silva e nas pistas abre a conversa; E avança | feito (retrato provisório) |
| 8 | AudioMixer com pitch no bullet time | o som fica grave junto com a câmera lenta | a fazer |

## 5. Decisão: módulo `Items` (primeiros socorros)

**Contexto.** O pedido traz analgésico (cura gradual) e curativo (estanca sangramento).

**Decisão.** Módulo novo `Scripts/Items`, em três peças:
- `FirstAid`: regras puras (bolso, cura pendente, sangramento) sobre um `HealthPool`. Sem `MonoBehaviour`.
- `FirstAidKit`: componente do jogador. Lê input, avança o tempo, ouve `Health.Damaged` e `Health.Revived`.
- `Pickup`: `IInteractable` que entrega itens ao `FirstAidKit`.

**Regras de jogo.**
- Analgésico (C / ←): +35 de vida a 9 por segundo. Não é gasto se não fizer diferença.
- Golpe que não dá para defender (forte ou imbloqueável), ou que tira 18 ou mais de vida, abre
  sangramento: 1,5 de vida por segundo, por 10 s.
- Sangrar nunca leva abaixo de 12 de vida e para sozinho: quem derruba o Gabo é o golpe.
- Curativo (B / →): estanca na hora e cura 10.
- Limite do bolso: 8 analgésicos e 5 curativos. Começa com 2 e 1.
- Pausa e cutscene congelam cura e sangramento. O bullet time desacelera os dois junto com o mundo.

**Trocas.**
- O sangramento tira vida direto do `HealthPool`, sem passar por `Health.TakeDamage`. Assim não
  dispara tremor de câmera, reação a golpe nem invencibilidade a cada quadro.
- `Items` depende de `Combat` (vida) e de `Investigation` (interação). O contrário não acontece.
- O bolso não vai para o save: o capítulo recomeça do início e a volta ao checkpoint não recarrega
  a cena. Quando houver mais de um capítulo, `SaveData` ganha os dois contadores.
- Os números são constantes em `FirstAid`. Viram `ScriptableObject` se uma segunda dificuldade existir.

## 6. Decisão: módulo `Dialogue`

**Contexto.** Examinar uma pista só mostrava um aviso. Faltava a parte de investigação do capítulo:
o Gabo observar, o Silva responder.

**Decisão.** `DialogueRunner` toca uma conversa por vez e põe o jogo em `GameState.Dialogue`.
`DialogueCursor` guarda as regras (letra a letra; o primeiro toque completa a fala, o segundo passa).
`ClueObject` ganhou falas opcionais: com elas, a pista só entra no dossiê no fim da conversa.

**Trocas.**
- `GameState.Dialogue` agora congela o mundo (IA, sangramento) e mantém o cursor preso: a conversa
  avança por E, Enter, Espaço, clique ou A.
- A conversa fecha um quadro depois do último toque, para o mesmo E não reabrir a interação.
- As falas ficam serializadas na cena, não em `ScriptableObject`: há três conversas, todas escritas
  pelo gerador. Vira asset quando o texto precisar de tradução.
- O tour de prints liga `DialogueRunner.Instant` para não ficar preso esperando um botão.

## 7. Conferir o código sem a Unity

`tools/typecheck/check.sh` (precisa do .NET SDK 8 e do Python 3) faz três coisas, nesta ordem:

1. Roda com NUnit os testes de regras puras de `Tests/EditMode/`. Usa só pacotes do nuget.org.
   Os poucos testes que ainda dependem do motor estão em `ONLY_IN_UNITY`, no `hygiene.py`, cada um com o motivo.
2. Confere a higiene do projeto (`hygiene.py`), inclusive se algum teste novo ficou fora do passo 1.
3. Compila todo o runtime (`Scripts/` menos `Editor/` e `Tests/`) contra as assemblies de referência
   da Unity 6000.6.6 e do Input System 1.5.0 (o projeto usa 6000.6.11 e 1.20.1: próximas, não idênticas).
   Cinemachine e Volume entram como stubs mínimos. É o único passo que precisa do feed `nuget.bepinex.dev`.

Limites: o código de `Editor/` não é conferido (não há `UnityEditor` de referência), nada é executado
dentro do motor e os stubs só provam o que eles declaram. As assemblies de referência vêm do feed
público `nuget.bepinex.dev` (só assinaturas, sem código); não entram no jogo nem no repositório.
Cada pacote está preso à sua fonte (`packageSourceMapping`) e às versões de `packages.lock.json`.
O script inteiro não está ligado ao CI: é uma decisão do dono depender desse feed em todo PR.

## 8. Referências de design

Os handbooks de game feel, 3C e revisão do [OpenGame](https://github.com/nexu-io/opengame)
(Apache-2.0) serviram de checklist. O kit em si é para jogos de navegador (HTML5/Three.js) e não foi
instalado nem copiado. O que entrou daqui:

- Retorno em níveis: pegar e usar item é nível leve (som curto, sem tremor); tremor e hit-stop
  ficam para golpes.
- Cores diferentes para coisas diferentes: pista brilha âmbar, item brilha verde, sangramento é vermelho.
- Avisos transitórios com fundo escuro; interface em tempo real, mesmo com o mundo lento.
- Números de ajuste em constantes nomeadas, não espalhados.

## 9. Decisão: Último Recurso (last man standing)

**Contexto.** O Capítulo 1 precisa da assinatura do Max Payne 3: o tiro que mataria abre uma última
chance em câmera lenta. Sem ela, morrer é só recarregar o checkpoint — e o combate perde tensão.

**Decisão.** `Combat/LastStand` no jogador, com as contas em `LastStandMath` (testável):
`Health.LethalGuard` é consultado **antes** de aplicar um dano que zeraria a vida; devolvendo verdadeiro,
a vida fica em 1 e a queda começa. O jogador não anda nem golpeia, mas mira e atira; o mundo vai a 22%;
o HUD mostra quem precisa cair e uma barra de 3,2 s em **tempo real**.

**Trocas.**
- O guarda mora em `Health`, não num `Modifier`: `Modifier` transforma dano, e cortar o dano para 1
  deixaria a vida cheia de efeitos (sangramento, tremor) por um golpe que não aconteceu.
- Nenhum `GameState` novo: o jogo continua `Exploring` para o jogador poder atirar. Quem trava o
  movimento é `PlayerController.Downed`, separado de `MovementLocked` para o corpo a corpo não
  sobrescrever a trava a cada quadro.
- A janela corre em tempo real (`unscaledDeltaTime`): encolher junto com a câmera lenta daria 1 s de
  chance a quem já está no chão.
- Uma queda por vida: depois de levantar, o próximo tiro fatal mata. Com 2 analgésicos no bolso ainda
  dá para cair, levantar e cair de novo — cada queda gasta um.
- A câmera desce (`CameraTargetRig.Downed`) e olha quem atirou (`FocusTarget`); é a leitura que diz
  "você está no chão" sem texto.

## 10. Decisão: shootdodge de verdade

**Contexto.** A esquiva mirando empurrava o corpo com um laço de `AddMotion` por 0,36 s e chamava
`LaunchDive`, que só dava um pulinho. Não havia voo com inércia, nem deitar, nem levantar, e a
invencibilidade cobria também o chão.

**Decisão.** O mergulho virou estado do `PlayerController` (`Diving` → `Prone`), descrito por duas
grandezas que se sentem no controle: **distância** (4,4 m) e **ápice** (0,85 m). `DiveMath` resolve o
impulso vertical e a velocidade inicial que, com arrasto, percorre aquela distância no tempo de voo.

**Trocas.**
- O corpo não é mais empurrado por `AddMotion`: com o `CharacterController`, `AddMotion` atravessa
  parede e não respeita chão. Agora a velocidade entra no mesmo `Move` do movimento normal.
- A invencibilidade dura o tempo do voo (`LastDiveAirTime`), não a esquiva toda: deitado, o Gabo leva
  tiro, e é isso que faz o mergulho ter risco.
- Deitado ele ainda mira (a câmera continua no tempo real) mas não anda nem golpeia: `Prone` bloqueia
  o `PlayerController` e o `MeleeCombat` fica `_busy` até levantar.
- O mergulho em câmera lenta desconta do medidor de Foco (`FocusMeter.Drain`); sem saldo, o mergulho
  acontece em tempo normal. Assim o bullet time e o shootdodge disputam o mesmo recurso, como no MP3.

## 11. Decisão: arsenal em `ScriptableObject`

**Contexto.** A etapa 5 pedia escopeta e submetralhadora, mas `Pistol` era dona de tudo: números
`[SerializeField]`, um carregador e um disparo. Duplicar a classe para cada arma daria três cópias da
mesma regra de raycast.

**Decisão.** `Combat/Arsenal` substitui `Pistol` como **dona do disparo** e carrega uma lista de
`WeaponData` (assets gerados pelo `PrototypeSceneBuilder` em `Data/Weapons`): dano, cadência, bagos por
tiro, alcance, queda de dano, dispersão, recuo, pente e reserva inicial. As contas ficam em
`WeaponStats` (sem `MonoBehaviour`), testadas no EditMode.

**Trocas.**
- Uma classe para as três armas: a diferença vira dado. Escopeta = 8 bagos, cone de 3,4°, queda forte;
  submetralhadora = automática, 780 tiros/min, dispersão que abre.
- Cada arma tem o **seu** carregador (`Magazine[]`): trocar de arma guarda o pente pela metade em vez
  de recarregar. A recarga só enche o que a reserva tem (`Magazine.LoadedAtReloadStart` + `SetLoaded`).
- Dispersão é acumulada e recuperada com o tempo (`WeaponStats.Bloom/Recover`), então rajada longa
  abre o cone e punir o gatilho travado.
- O recuo empurra o `CameraTargetRig` (`AddRecoil`): a mira sobe e volta com o mouse, sem travar a câmera.
- Sem `loadout` na cena (prefab solto, teste, tour antigo), o arsenal cria uma pistola padrão em
  memória: nada quebra.
- A troca é por teclas 1-3 e roda do mouse. Gamepad ainda não troca arma (o direcional já é item e
  interação); fica para quando houver um `InputActions` próprio.

## 12. Decisão: capanga armado

**Contexto.** Todos os inimigos eram lutadores de mão. Com três armas na mão do jogador, o tiroteio
não existia: nada obrigava a usar cobertura, bullet time ou shootdodge.

**Decisão.** `Combat/EnemyGunner : EnemyBrain` mantém distância (`preferredRange`), atira rajadas com
aviso amarelo, anda de lado e contorna quando perde a linha de tiro. A mira é `Combat/EnemyAim`
(puro, testado): o primeiro tiro de cada rajada erra mais, cada tiro seguinte fecha, e a distância
abre o grupo.

**Trocas.**
- Herda de `EnemyBrain` em vez de duplicar: o capanga armado continua usando o mesmo cambaleio,
  a mesma morte, o mesmo ragdoll e a mesma vez do `AttackCoordinator`. O que muda é o `Update`
  (distância e flanco) e o ataque (rajada em vez de soco).
- `EnemyBrain._routine` virou `Routine` protegido: a subclasse precisa que `Interrupt` consiga parar
  a rajada quando o capanga leva um tiro.
- O tiro é `Linecast` de verdade: caixa, coluna e parede **param** a bala. É isso que faz cobertura
  valer. O erro é aplicado no ponto mirado (círculo de `EnemyAim.MissRadius`), não no dano.
- O traçante (`Fx/Tracers`, 24 `LineRenderer` reaproveitados) existe para o jogador ver de onde vem
  o tiro: sem ele, levar dano de um capanga fora do enquadramento parece injusto.
- Sem NavMesh ainda: o flanco é `Steer` (desvio de parede + separação). Quando o capítulo tiver
  geometria fechada de verdade, o NavMesh entra por baixo, sem mudar as regras.

## 13. Decisão: o galpão em duas ondas, cobertura e dicas de uma vez

**Contexto.** O capítulo testava tudo, mas em pedaços: a emboscada era corpo a corpo, o galpão era só
o chefe. Faltava o miolo do Max Payne 3 — o tiroteio de cobertura, que é onde o bullet time, o
shootdodge e as três armas fazem sentido juntos.

**Decisão.** O gatilho da arena agora abre a **segunda onda** (três capangas armados, z 33–45) e o
chefe só entra quando ela cai (`Cap01Director.Stage.WarehouseFight` → `BeginBoss`). O galpão ganhou
pontos de **cobertura** (`Combat/CoverSpot`) atrás dos caixotes e barreiras que já existiam, e o beco
ganhou dois caixotes novos. Dicas de uma vez só (`UI/TutorialHints` + `Chapter/HintDirector`) aparecem
na primeira vez que cada mecânica é necessária.

**Trocas.**
- O chefe deixa de ser a primeira coisa que o jogador vê ao entrar no galpão: primeiro ele aprende a
  se esconder de bala, depois enfrenta o corpo a corpo.
- `CoverSpot` é um marcador de cena, não uma busca de cobertura em runtime: o gerador sabe onde estão
  os obstáculos, então o ponto é exato e não custa física por quadro. Um capanga por ponto.
- O capanga esconde → espia → atira → esconde (`EnemyGunner.CoverHiding`). Sem NavMesh, o caminho até
  o ponto pode travar; por isso ele desiste depois de 3,5 s e volta para o flanco normal.
- As dicas não são um menu: são uma linha no rodapé, com fade, disparada por estado (levou tiro de
  longe, viu aviso de golpe, medidor cheio, vida baixa). Uma vez por partida, `HintMath` decide.
- O tour de prints passou a limpar a onda antes da cutscene do chefe; sem isso ele esperaria uma
  cutscene que não vem.

## 14. Decisão: cobertura do jogador e o chefe armado

**Contexto.** Os capangas usavam cobertura, o jogador não: o combate de cobertura do Max Payne 3 só
existia de um lado. E o Vigia era só corpo a corpo — a fase 2 testava esquiva, não tiro.

**Decisão.** `Player/PlayerCover` + `Player/CoverMath` (puro): X encosta no obstáculo à frente, A/D
desliza, clique atira às cegas por cima e X sai. O `BossBrain` ganhou `GunBurst`: a primeira ação da
fase 2 é sempre uma rajada, usando `Combat/Ballistics` (a mesma bala física dos capangas).

**Trocas.**
- O estado é do `PlayerController` (`CoverMode`), como `Downed`/`Prone`: o corpo para de andar e de
  girar, mas a câmera continua livre. O deslize entra por `AddMotion`, no mesmo `Move` do
  `CharacterController` — empurrar por fora atravessaria a parede.
- A busca usa **SphereCast na altura do tronco** e recusa normal para cima: caixote baixo não
  esconde quem está de pé. É o que faz barreira e contêiner valerem e o caixote de 0,6 m não.
- O tiro às cegas multiplica a dispersão por 4,5 e sai de cima do obstáculo: sem isso, cobertura
  viraria sniper de graça e o risco do combate desapareceria.
- A câmera desce 0,28 m (`CameraTargetRig.Covered`) em vez de trocar de câmera: mesma linguagem do
  Último Recurso, sem blend nem tranco.
- `Ballistics` foi extraído para o chefe e o capanga usarem a mesma linha de tiro, o mesmo erro e o
  mesmo traçante: uma regra, dois cérebros.

## 15. Decisão: granada e áudio no bullet time

**Contexto.** A cobertura do jogador virou o lugar seguro do capítulo: dava para ficar atrás do caixote
o resto da luta. E a etapa 8 do roadmap (áudio no bullet time) seguia em aberto.

**Decisão.** `Combat/Grenade` + `GrenadeMath`: o capanga joga granada quando o jogador está em cobertura
ou fora de vista; o estouro é pressão (dano em esfera, **sem** linha de visão) e a cobertura expulsa o
Gabo 0,8 s antes. `Fx/SlowMotionAudio` + `AudioPitchMath`: `AudioListener.pitch` acompanha a
velocidade do mundo, de 1,0 a 0,55.

**Trocas.**
- O dano da granada ignorar parede é a decisão central: com `Linecast`, o caixote viraria invulnerabilidade
  e a mecânica não faria nada. A pressão atrás do obstáculo é o que existe no gênero.
- A expulsão da cobertura é automática aos 0,8 s: sem isso, o jogador toma um dano que não tinha como
  evitar (a leitura "saia" já apareceu no HUD 1,2 s antes).
- Áudio sem mixer: `AudioListener.pitch` é uma linha e vale para tudo; um mixer com snapshot seria mais
  caro e exigiria asset novo. Se um dia houver mixer, `AudioPitchMath` continua sendo a regra.
- A granada é criada em código (`Grenade.ThrowAt`), sem prefab: o repositório não guarda asset de gameplay
  por mecânica, e o gerador de cena continua sendo a fonte da verdade.

## 16. Decisão: gamepad contextual e granada do jogador

**Contexto.** A cobertura era só tecla X e a granada só do inimigo. O controle não tinha botão livre
(direcional é item/interação, LB defende, RB golpeia, LT mira, RT tempo, L3 corre, R3 trava; desde a seção 17, L3 agacha e B segurado corre).

**Decisão.** Sem criar um `InputActions` novo (o projeto lê dispositivo direto e migrar tudo sem um
testador seria risco de regressão), o gamepad ganhou **mapeamento contextual**, que é como o Max Payne 3
faz: **A encosta na cobertura quando há cobertura à frente** e pula no aberto — o `PlayerController`
consulta `PlayerCover.CoverNearby` antes de pular. Granada no controle é **segurar LB (defesa) e apertar
RB**: enquanto defende, o RB não tem outro uso. `Player/GrenadeThrower` reusa `Grenade`/`GrenadeMath`
(arremesso, pavio, estouro de pressão) e corta o alcance por `ClampTarget`.

**Trocas.**
- Contexto em vez de botão novo: o controle está cheio, e um botão escondido (combo obscuro) é pior que
  reaproveitar o A — mas exige a supressão do pulo, que está explícita no `PlayerController`.
- Granada do jogador e do inimigo são a **mesma** classe, com `Team` decidindo quem leva dano: uma regra,
  dois lançadores. Se um dia o jogador puder carregar mais, é um campo em `GrenadeThrower`.
- A quantidade/recarga fica no lançador (não no save): o capítulo recomeça do início, como o bolso de
  primeiros socorros.
- Um `InputActions` de verdade continua valendo como refactor: quando houver playtest e tempo, ele entra
  por baixo, mantendo estes mesmos mapeamentos.

## 17. O espaço do rig Quaternius (Z-up) — medido, não chutado

`Editor/CoatDiagnostics` (menu **Ecos ▸ Diagnóstico ▸ Personagem**) imprime o espaço do corpo:

```
[Rig] smr=Mannequin caminho=Gabo_Visual/Mannequin
[Rig] mesh.bounds=(1.94, 0.37, 1.83) center=(0.00, -0.02, 0.91)
[Rig] bones=65 bindposes=65 root=root
[Rig] pelvis: índice=1 mundo=(0.00, 0.92, 0.05) local=(0.00, 0.05, 0.92)
[Rig] Head:   índice=6 mundo=(0.00, 1.57, -0.01) local=(0.00, -0.01, 1.57)
[Rig] thigh_l: local=(-0.09, 0.00, 0.93)   thigh_r: local=(0.09, 0.00, 0.93)
```

Conclusão: no espaço local do `SkinnedMeshRenderer` a **altura corre no Z** e o eixo X está espelhado
(1,83 de altura no Z, 1,94 de envergadura no X). Qualquer malha gerada por código para esse rig precisa
usar Z como altura — a primeira versão do sobretudo usou Y e saiu deitada no quadril, o que parecia
"pesos errados" e era só o espaço.

## 18. Decisão: sistema de armas em `Scripts/Weapons`

**Contexto.** O `Arsenal` tinha três armas e uma regra de tiro só. O pedido foi armas, armas brancas,
skins e mecânicas de outros jogos (modo de tiro, recuo aprendível, bala na agulha, penetração).

**Decisão.** As regras ficam em classes puras em `Weapons/Rules` (`FireModeMath`, `RecoilMath`,
`SpreadMath`, `HitZoneMath`/`PenetrationMath`, `AmmoLedger`/`ReloadMath`/`ShellReload`/`JamMath`/
`DurabilityMath`/`SwayMath`) e `Weapons/Skins/SkinMath`, todas testadas fora da Unity. O `Arsenal`
continua dono do disparo (agora `partial`; coronhada, armas achadas e skins em `Weapons/Arsenal.Extras.cs`).
`WeaponData` ganhou campos com padrão que mantém o comportamento antigo. O modelo na mão é do
`WeaponVisuals` (troca, escala, balanço, coice, inspeção, boca do cano); as armas brancas são do
`MeleeWeaponHolder`, que o `MeleeCombat` consulta. Skins pintam por `MaterialPropertyBlock`, por papel
(metal, cabo, detalhe) lido da cor original do material, e ficam no `PlayerPrefs` (são do jogador, não do save).
Teclas novas em `Weapons/WeaponInput`, fora do `GameInput`. Lista completa e controles: `docs/ARMAS.md`.
## 19. Decisão: movimentação "de jogo de verdade" a partir de projetos abertos

**Contexto.** O pedido foi deixar o andar realista, aproveitando scripts gratuitos e jogos abertos. O
`PlayerController` já tinha pulo com coyote/buffer, mergulho e cobertura, mas flutuava em escada,
grudava em rampa íngreme, girava sem peso e "corria parado" contra parede.

**Decisão.** Manter o `CharacterController` da Unity (trocar por um KCC inteiro sem compilar seria risco)
e portar só as mecânicas, reescritas em `Ecos.*`, com as contas em `Player/MovementMath` (testada):
- **OpenKCC** (MIT) e **Catlike Coding** (MIT-0): grudar no chão ao descer (`SnapToGround`), escorregar em
  rampa acima do `slopeLimit` (sem poder pular dela) e momento projetado na parede.
- **Dynamic Parkour System** (MIT): vault e escalada por raios (face → topo → espessura). Sem tags nem
  colliders alinhados: qualquer face quase vertical com topo pisável serve. Pulo perto do obstáculo
  ou pulando contra a beirada (agarra no ar). O corpo segue a curva com o `CharacterController` desligado.
- Próprios: inércia (aceleração menor até a corrida, giro mais lento correndo, freada na meia-volta),
  inclinação na curva (roll do modelo filho), rampa muda a velocidade, agachar (Ctrl/L3, cápsula menor,
  só levanta se couber), deslize de joelhos (agachar correndo), recomposição e dano de queda (> ~3 m).
- Animator (`CharacterPrefabBuilder`): `Crouch`/`Sliding` (bool), `Slide`/`Vault`/`Mantle` (trigger),
  com clipes da UAL (`Crouch_*`, `Slide_*`, `ClimbUp_1m_RM`, `NinjaJump_Start`).

**Trocas.**
- Ctrl/L3 deixaram de correr (agora agacham); correr é Shift/B segurado, como já era.
- O dano de queda pode pegar quedas da cena que antes eram livres; ajuste `safeFallSpeed` no Inspector.
- Escalada e vault não têm IK de mão nem match target: a pose da UAL é aproximada da trajetória.
- Nada disso foi jogado ainda (sem Unity na nuvem): os números são chute inicial para o playtest.

## 20. Decisão: mecânicas abertas de IA, combate, mundo e investigação

**Contexto.** Pedido: o máximo de mecânicas de projetos abertos (meta de 100 junto com armas e VFX).

**Decisão.** Três pastas novas, sem mexer nos sistemas antigos além de ganchos pequenos:
- `AI/`: árvore de comportamento, máquina de estados, quadro-negro, GOAP e utilidade como regras puras;
  `EnemyPerception` (visão com luz/postura, audição, suspeita, corpos, esquadrão), `EnemyPatrol`,
  `EnemyMorale` (fuga/rendição), `SecurityCamera`, `NoiseSystem`. Gancho: `EnemyBrain.NoticesPlayer` só
  usa a percepção se o capanga tiver o componente (os das ondas seguem com o raio de aggro).
- `Gameplay/`: fôlego (ganchos no `PlayerController` e no `MeleeCombat`), postura/execução, abate, parry,
  arremesso, inventário, portas, fechadura, teclado, alavancas, escada, lanterna, barril, destrutíveis,
  bilhetes, colecionáveis, nota do capítulo, conquistas, dificuldade adaptativa e o `GameplayHud`.
  Parry e dificuldade **encadeiam** o `Health.Modifier` do Gabo um quadro depois do `MeleeCombat`.
- `Investigation/`: modo detetive, pegadas, análise, exame 3D, quadro de dedução, interrogatório,
  diário/objetivos e monólogo. Painéis usam `ModalPanel` (estado `Investigating`, um por vez).
- Capanga tem uma única interação (`TakedownTarget`): abate, execução ou algemar. O `Interactor` só lê
  o primeiro `IInteractable` do objeto, então não ponha dois no mesmo GameObject.

**Trocas.** Nada foi jogado. A vitrine (`PrototypeSceneBuilder.Mechanics`) usa formas simples; textos
de Tonho, ficha e recortes são provisórios. Papéis de esquadrão, flanco, BT/FSM/GOAP/utilidade ainda não
mandam no `EnemyBrain`: estão prontos e testados para a próxima etapa da IA. Lista completa: `docs/MECANICAS.md`.

## 21. Decisão: base sólida (Unity 6.6) e aparência canônica fiel do Gabo

**Contexto.** Após integrar os PRs #32–#35, o runtime falhava em Unity 6000.6 (`GetInstanceID` e `SceneHandle`
obsoletos), havia 31 avisos `CS0618`, colisões de teclas entre `WeaponInput` (`Z/T/K/J/↑`) e `GameplayInput`/`GameInput`,
vazamento de `GUI.matrix` no `WeaponToast`, sobreposição no HUD, registros estáticos sem reset entre sessões e o
modelo do Gabo ainda usava sobretudo preto e fedora — oposto ao cânone de `juninmd/ecos-de-baia-cinzenta`.

**Decisão.**
- **Base sólida:** migração para `EntityId`, `SceneHandle.GetRawData()`, `FindAnyObjectByType` e `FindObjectsByType`
  sem `FindObjectsSortMode` (**0 erros, 0 avisos** com `-warnaserror`); desambiguação total de teclas (`WeaponInput` em
  `H`/`M`/`P`/`Y` e `LT + ↑`); proteções em `WeaponToast`, `WeaponVisuals`, `PrototypeHud` (`ModalPanel`), `GameplayHud`,
  `HudTheme` e `Cap01Director`; reset `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` nos registros estáticos;
  ampliação dos testes headless (`157` testes passando em `logic.csproj`) + portão de higiene `tools/typecheck/hygiene.py`.
- **Aparência canônica do Gabo:** especificação pura testada (`Characters/GaboAppearanceSpec`) e gerador dedicado
  (`Editor/GaboAppearanceBuilder` + `Editor/SkinnedCoat`), removendo o fedora e construindo cabelo escuro desgrenhado,
  barba cheia grisalha, olheiras severas, olhos castanhos escuros, cicatriz na sobrancelha esquerda, sobretudo bege
  aberto manchado de fuligem com forro escuro, lapelas, dragonas e pala traseira, camisa social branca amarrotada
  desabotoada com Colar de Sol, distintivo DPBC em corrente prateada, jeans índigo, botas apontadas para frente (-Z),
  mãos nuas, coldre à direita, altura de 1,75 m e retrato canônico (`Art/Sprites/Portrait_Gabo.png`) nos diálogos e dossiê.


