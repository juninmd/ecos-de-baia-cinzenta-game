# Mecânicas de gameplay, IA e investigação

Lista numerada da frente **gameplay** do pedido "pelo menos 100 coisas" (as frentes de armas/skins e de
efeitos/VFX têm listas próprias). Fontes e licenças em `THIRD_PARTY_NOTICES.md`.

Legenda: **[cena]** já está no Capítulo 1 gerado (`PrototypeSceneBuilder`) · **[componente]** pronto para
pôr em objetos, ainda sem uso na cena · **[regra]** conta pura testada, ainda sem quem a chame.

Nada disto foi jogado: a nuvem não roda a Unity. O runtime compila contra as assemblies de referência e
as regras puras passam nos testes (`tools/typecheck`), mas números e posições são chute para o playtest.

## Controles novos

| Ação | Teclado | Gamepad |
| --- | --- | --- |
| Interagir / abate / executar / algemar / pegar objeto | E | direcional ↑ |
| Analisar (segurar) | E segurado | ↑ segurado |
| Arremessar o que está na mão / soltar | clique / E | X / ↑ |
| Lanterna | T | — |
| Modo detetive ("olhar de tira") | Z | L3 + R3 |
| Diário e objetivos | J | — |
| Quadro de dedução | K | — |
| Fechar painel (bilhete, fechadura, teclado, diário, quadro, interrogatório) | Q ou Backspace | B |
| Interrogatório: Empatia / Pressão / Prova | 1 / 2 / 3 | — |

## IA (`Scripts/AI`)

1. **[regra]** Árvore de comportamento: sequência, seletor, seletor reativo (prioridade), paralelo. `BehaviorTree`
2. **[regra]** Decoradores da árvore: inverter, repetir, cooldown, espera. `BehaviorTree`
3. **[regra]** Máquina de estados genérica com transição "de qualquer estado" e tempo no estado. `StateMachine`
4. **[cena]** Quadro-negro com observadores e quadro-pai (memória do esquadrão). `Blackboard`
5. **[regra]** Planejador GOAP (plano mais barato até o objetivo). `GoapPlanner`
6. **[regra]** IA de utilidade com curvas e fator de compensação. `UtilityAI`
7. **[cena]** Cone de visão com linha de visada. `EnemyPerception`
8. **[cena]** Visão sensível à luz (sombra esconde) e à postura (agachado some). `PerceptionMath`, `LightLevel`
9. **[cena]** Audição com alcance e parede no meio. `NoiseSystem`, `PerceptionMath.HeardLoudness`
10. **[cena]** Medidor de suspeita: desconfiado → procurando → alerta. `AwarenessMeter`
11. **[cena]** Patrulha por pontos (loop, vai-e-volta, uma vez) com espera. `EnemyPatrol`, `PatrolRoute`
12. **[cena]** Desconfiado vira para o barulho. `EnemyPatrol`
13. **[cena]** Busca em espiral em volta do último ponto suspeito. `TacticsMath.SearchPoints`
14. **[cena]** Corpo de aliado no campo de visão dispara busca. `EnemyPerception.Bodies`
15. **[cena]** Alerta em grupo: esquadrão divide o último avistamento; sem esquadrão, grita para os vizinhos.
16. **[regra]** Papéis no esquadrão (ataca, flanqueia, dá cobertura, segura). `SquadTactics.RoleOf`
17. **[regra]** Ponto de flanco e escolha do lado com menos aliados. `TacticsMath.FlankPoint`
18. **[cena]** Moral: capanga com medo foge. `EnemyMorale`, `MoraleMath`
19. **[cena]** Rendição sob a mira e algemar (E): sai da luta sem tiro. `EnemyMorale`, `TakedownTarget`
20. **[componente]** Civil em pânico foge de tiro e explosão. `CivilianFlee`
21. **[cena]** Câmera de segurança que varre e dá alarme ao esquadrão (destrutível no tiro). `SecurityCamera`
22. **[cena]** Passos do Gabo fazem barulho conforme velocidade e postura. `PlayerNoise`
23. **[cena]** Tiro do Gabo alerta quem ouvir. `PlayerGunNoise`
24. **[cena]** Lanterna acesa denuncia o Gabo no escuro. `EnemyPerception`
25. **[cena]** Capanga furtivo só entra na luta depois do alerta (gancho no `EnemyBrain.NoticesPlayer`).

## Combate e corpo (`Scripts/Gameplay`)

26. **[cena]** Fôlego: correr drena, esquiva e golpe forte custam; sem fôlego não corre. `PlayerStamina`
27. **[cena]** Regeneração em blocos de 20% depois de 6 s sem apanhar (analgésico segue sendo a cura). `SegmentedRegen`
28. **[cena]** Postura do inimigo: golpes enchem, a guarda quebra e ele cambaleia. `EnemyPoise`
29. **[cena]** Execução com a guarda quebrada (E). `TakedownTarget`
30. **[cena]** Abate silencioso por trás sem ser notado (não alerta os outros). `TakedownTarget`
31. **[cena]** Defesa perfeita (parry): defender na hora anula o dano, quebra postura e dá hit-stop. `PerfectParry`
32. **[cena]** Dificuldade adaptativa escondida, como no primeiro Max Payne. `AdaptiveDifficultyDirector`
33. **[cena]** Pegar e arremessar objetos com arco balístico até onde a câmera mira. `ObjectCarrier`, `ThrowMath`
34. **[cena]** Objeto arremessado distrai (barulho), fere e quebra pela durabilidade. `Throwable`, `Durability`
35. **[cena]** Barril explosivo: dano em área, empurrão físico, alerta geral. `ExplosiveBarrel`
36. **[cena]** Caixotes destrutíveis com cacos. `Breakable`
37. **[cena]** Lâmpada que estoura no tiro e escurece o beco (ajuda a furtividade). `Breakable`
38. **[regra]** Buffer de comando para combo fluido. `InputBuffer`
39. **[regra]** Empurrão com freio exponencial. `KnockbackMath`

## Mundo e exploração (`Scripts/Gameplay`)

40. **[cena]** Inventário com pilhas e limite por item (pronto para o save). `Inventory`, `PlayerInventory`
41. **[cena]** Itens soltos: chave, grampo, pilha. `InventoryPickup`
42. **[cena]** Mala, gaveta e armário que se revistam uma vez. `LootContainer`
43. **[cena]** Porta com dobradiça e abertura suavizada. `Door`, `Easing`
44. **[cena]** Porta trancada por chave (a chave da guarita está na mala da viatura). `Door`
45. **[cena]** Arrombar fechadura: ponto doce, grampo que gasta e quebra. `LockpickMinigame`, `LockpickState`
46. **[cena]** Teclado numérico com código e bloqueio após 3 erros. `KeypadTerminal`, `KeypadCode`
47. **[cena]** Quebra-cabeça de alavancas em cadeia ("Lights Out"). `LeverPuzzle`, `SwitchPuzzle`
48. **[regra]** Fechadura de sequência (girar válvulas na ordem). `SequenceLock`
49. **[cena]** Escada de mão até a passarela do galpão. `Ladder`
50. **[componente]** Plataforma/elevador de carga que leva o Gabo junto. `MovingPlatform`
51. **[cena]** Lanterna com bateria que pisca quando fraca; pilha recarrega. `Flashlight`, `Battery`
52. **[cena]** Bilhetes e jornais legíveis em tela de papel. `Readable`
53. **[cena]** Colecionáveis (recortes de jornal do caso antigo). `Collectible`
54. **[cena]** Painéis que pausam o mundo e soltam o cursor, um por vez. `ModalPanel`

## Progresso e interface (`Scripts/Gameplay`)

55. **[cena]** Estatísticas e nota do capítulo (S a D) na tela final; investigação pesa mais que tiro. `ChapterStatsTracker`
56. **[cena]** Conquistas locais (9) salvas fora do save do capítulo. `AchievementTracker`
57. **[cena]** HUD das mecânicas: fôlego, lanterna, recarga do olhar, ruído, marcadores de suspeita, postura e rendição. `GameplayHud`
58. **[cena]** Aviso de item recebido e de conquista. `GameplayHud`
59. **[regra]** Funções de suavização (Penner) e vai-e-volta com pausa. `Easing`
60. **[regra]** Temporizadores: regressivo, cronômetro, intervalo. `Timers`
61. **[regra]** Pool de objetos. `ObjectPool`
62. **[cena]** Barramento de eventos tipado (pista, porta, puzzle, bilhete, abate, parry). `EventBus`

## Investigação (`Scripts/Investigation`)

63. **[cena]** Modo detetive: onda que marca pistas, itens, gavetas, pegadas, capangas e câmeras. `DetectiveVision`
64. **[cena]** Trilha de pegadas que só o modo detetive revela. `Footprint`
65. **[cena]** Análise demorada (segurar E): mancha de sangue, pegadas. `AnalyzeSpot`, `AnalysisProgress`
66. **[cena]** Examinar objeto girando em 3D até achar o detalhe (isqueiro gravado). `InspectableObject`
67. **[cena]** Quadro de dedução: ligar duas pistas vira conclusão (3 deduções no Cap. 1). `DeductionBoardScreen`
68. **[cena]** Interrogatório com tensão e confiança; a prova certa quebra a mentira certa. `InterrogationSession`
69. **[cena]** Diário do detetive com anotação automática (pistas, bilhetes, deduções, confissão). `Journal`
70. **[cena]** Objetivos em etapas (fora de ordem vale) e opcionais. `ObjectiveTracker`, `ObjectiveTrigger`
71. **[cena]** Monólogo interno do Gabo com fila, prioridade e respiro. `InnerMonologue`, `MonologueTrigger`
72. **[cena]** Pistas novas no Cap. 1 (sangue com selante, isqueiro gravado, pegadas de bota) e a testemunha Tonho.
73. **[regra]** Portão de pista (só conta depois de outras). `ClueGate`
74. **[regra]** Reconstrução da linha do tempo com nota parcial. `TimelineReconstruction`
75. **[regra]** Acusação final: intuição sem prova vale menos. `Accusation`

## Onde está a vitrine no Capítulo 1

- **Cena do crime:** jornal na calçada oeste, mala da viatura (chave, grampos, pilha), guarita trancada a leste
  com a ficha de plantão (código 0713), mancha de sangue, isqueiro, trilha de pegadas até a barreira, Tonho
  perto do lixo, garrafas para arremessar.
- **Beco:** armário de ferramentas para arrombar (oeste), três alavancas e o armário elétrico (leste),
  caixa de força com teclado, barril, caixotes e a lâmpada quebrável do poste 2.
- **Porta do galpão:** vigia com rota e câmera de segurança (esquadrão "galpao").
- **Galpão:** barril, escada de mão até a passarela e o último recorte.
- Os textos de Tonho, da ficha e dos recortes são provisórios: ajustar ao livro (`juninmd/ecos-de-baia-cinzenta`).
