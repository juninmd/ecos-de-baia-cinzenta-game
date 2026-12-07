# Efeitos (tiro, impacto, ambiente)

Tudo em `Assets/_Project/Scripts/Effects` (namespace `Ecos.Effects`). A entrada é o `EffectsDirector`,
posto pelo gerador da cena em `_Sistemas`: ele monta os sistemas e escuta a vida de todo mundo, então
`Health`, `MeleeCombat` e os cérebros não sabem que os efeitos existem. Três ganchos de uma linha em
código antigo: `BulletHoles.Place(hit)` (todo tiro já passava por ali) chama `SurfaceImpacts.Hit`,
`Ballistics.Shot` chama `EnemyShotFx.Shot`, e `BlastFlash.Spawn` chama `ExplosionFx.Trigger`.
O `Arsenal` não foi tocado: o `WeaponFxDriver` ouve o evento `Shot`.

Sem asset novo de terceiros: texturas de partícula são geradas em `FxAssets` e os sons em `SfxSynth`
(ideia do sfxr/jsfxr, código próprio). Regras puras testadas: `SurfaceMath`, `EffectsMath`, `SfxSynth`
(`Tests/EditMode/EffectsRulesTests`, também no `tools/typecheck`).

Opções (PlayerPrefs, sem tela ainda): `EffectsSettings.Blood`, `ShakeScale`, `Casings`.

**Não testado no editor** (a nuvem não roda Unity): o C# compila contra as referências da Unity e as
regras passam nos testes, mas tamanho, cor e volume de cada efeito precisam de ajuste jogando.

## Lista numerada

Impacto por material (`SurfaceImpacts`, `SurfaceDetector`, `SurfaceMath`)
1. Detecção de superfície em 9 materiais (concreto, metal, madeira, carne, vidro, água, terra, tecido, plástico) pelo nome do objeto, pais e material.
2. `SurfaceTag` para forçar o material de um objeto.
3. Faísca só onde faz sentido (metal sempre, concreto às vezes) e brilho curto no ponto.
4. Poeira de concreto que sobe e abre.
5. Lascas de concreto com colisão no chão.
6. Farpas e serragem na madeira.
7. Cacos de vidro saindo pelos dois lados.
8. Trinca em estrela no vidro (marca no lugar do furo).
9. Respingo d'água com coroa quando a bala pega na poça.
10. Onda abrindo na poça atingida.
11. Fiapos em tecido, papelão e saco de lixo.
12. Lascas de plástico.
13. Ricochete com traçante secundário (metal/concreto, ângulo raso).
14. Zunido de ricochete ("píuuu").
15. Buraco de bala com tamanho e cor por material.
16. Água e carne não guardam buraco.

Sangue (`BloodFx`)
17. Névoa de sangue escura, maior no lado de saída.
18. Gotas que caem e colidem.
19. Mancha na parede atrás do alvo.
20. Pingos no chão perto de quem levou o tiro.
21. Poça que cresce embaixo do corpo.
22. Opção sem sangue (vira poeira cinza, sem marcas).
23. Respingo pequeno no golpe corpo a corpo.
24. Poeira de pancada no soco/chute.

Cápsulas (`ShellCasings`)
25. Cápsula de latão com física à mão (gravidade, giro, quique).
26. Cartucho vermelho da escopeta, ejetado no bombeamento (com estalo seco).
27. Som de "tim" (latão) e "toc" (cartucho) a cada quique.
28. Cápsula na poça faz onda e pingo.
29. Cápsulas somem encolhendo depois de 9 s (pool de 48).

Cano e tiro (`MuzzleFx`, `WeaponFxDriver`)
30. Estrela de clarão de cano que gira a cada tiro.
31. Faíscas de pólvora para a frente.
32. Baforada de fumaça no disparo.
33. Cano quente soltando fumaça depois de uma rajada.
34. Clarão e luz no cano dos inimigos (antes eles atiravam sem clarão).
35. Cápsulas dos inimigos também.
36. Eco do tiro: longo no beco, mais forte embaixo de teto.
37. Soco de FOV no disparo, proporcional à arma.

Bullet time (`SlowBullets`, `PlayerStateFx`)
38. Bala visível com rastro quando o tempo desacelera.
39. Anéis de ar deslocado ao longo do caminho.
40. Bala inimiga lenta também (dá para ver de onde vem).
41. Sopro de entrada no Foco e de saída.

Tiro inimigo passando raspando (`EnemyShotFx`)
42. Estalo supersônico perto da cabeça.
43. Zunido com efeito Doppler.
44. FOV fecha e a câmera treme de leve.

Explosão (`ExplosionFx`)
45. Onda de choque no chão.
46. Coluna de fumaça que fica.
47. Brasas com ruído e colisão.
48. Detritos.
49. Marca de queimado.
50. Tremor e FOV pela distância.
51. Zumbido no ouvido (tinnitus) se o Gabo estava perto.
52. Som do mundo abafado voltando aos poucos (passa-baixa).

Corpo e combate (`PlayerStateFx`, `EffectsDirector`)
53. Batimento cardíaco com pouca vida, mais rápido e alto perto da morte.
54. FOV fecha no golpe recebido.
55. Confirmação de abate (baque grave).
56. Câmera lenta quando cai o último inimigo por perto (tiro).
57. Corpo caindo: baque, poeira e respingo se for na poça.

Passos e respiração (`FootstepFx`, `BreathFog`)
58. Respingo e onda nos passos dentro da poça.
59. Borrifo leve no asfalto molhado.
60. Aterrissagem: respingo grande ou poeira.
61. Capangas e chefe também respingam (o diretor põe em todo mundo com Animator).
62. Bafo de frio, mais rápido depois de correr.

Chuva e clima (`RainRipples`, `LightningStorm`)
63. Gotas abrindo anéis nas poças perto da câmera.
64. Gotas grossas de beiral com "ploc".
65. Relâmpago: a lua pisca e o ambiente clareia.
66. Trovão com atraso pela distância (343 m/s).

Cenário que reage (`ShotReactiveProp`, `BreakableGlass`)
67. Caixa de força solta faísca, estala e faz o neon do penhor piscar.
68. Canos vazam vapor pelo furo, com chiado.
69. Ar-condicionado vaza água.
70. Vidros das janelas dos contêineres quebram no tiro.

Ambiente (`AmbientVfx`, gerador)
71. Vapor saindo dos bueiros.
72. Poeira dançando no facho de luz do galpão.
73. Névoa rasteira no beco.
74. Reverberação de beco na rua.
75. Reverberação de hangar no galpão.

Áudio sintetizado (`SfxSynth`, `SynthBank`)
76. 24 sons gerados em código (impactos por material, cápsula, cartucho, ricochete, raspão, vidro, batimento, zumbido, curto-circuito, vapor, trovão, eco, Foco, abate, clique, pingo, queda de corpo), 3 variações cada.
77. Tom de todos acompanha o bullet time.
78. Opções de sangue, intensidade do tremor e cápsulas.
