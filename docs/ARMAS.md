# Armas, armas brancas e skins

Tudo o que a frente de armas adicionou, numerado. Código em `Assets/_Project/Scripts/Weapons`
(regras puras em `Weapons/Rules` e `Weapons/Skins/SkinMath.cs`, com testes em
`Tests/EditMode/WeaponRulesTests.cs` e `SkinMathTests.cs`). As armas e os pontos de coleta saem do
gerador `Editor/PrototypeSceneBuilder.Weapons.cs`. O código é nosso; os modelos são CC0 (ver `CREDITS.md`).

## Controles novos

| Ação | Teclado | Controle |
| --- | --- | --- |
| Armas extras | 4 a 9 | — |
| Última arma | Z | — |
| Modo de tiro (semi / rajada / auto) | T | direcional para cima |
| Coronhada (mirando) | F | RB |
| Destravar arma emperrada | R | direcional para baixo |
| Próxima skin (sem mirar) | K | — |
| Inspecionar a arma (segurar) | J | — |
| Pegar arma do chão | E | (o mesmo de interagir) |

## Lista

### Tiro (`Weapons/Rules`, `Combat/Arsenal.cs`)
1. Modos de tiro semi, rajada e automático, trocados com T, só entre os que a arma aceita (`FireModeMath`).
2. Rajada de 3 que termina sozinha, com pausa entre rajadas.
3. Recuo em padrão fixo: sobe reto nos primeiros tiros e depois serpenteia, sempre igual (dá para aprender a compensar) (`RecoilMath`).
4. A câmera devolve sozinha parte do recuo quando o dedo sai do gatilho.
5. Dispersão que abre andando e correndo (`SpreadMath`).
6. Pulando abre muito; no mergulho do Max Payne fica mais precisa.
7. No Foco (bullet time) a mira fecha 40%.
8. Precisão do primeiro tiro: parado e depois de uma pausa, a bala sai quase no centro.
9. Tiro na cabeça com multiplicador por arma (pistola 2,2×, fuzil 3×) (`HitZoneMath`).
10. Tiro na perna tira 70%.
11. Bala atravessa parede fina: mede a espessura com um raio de volta e perde dano no caminho (`PenetrationMath`).
12. Material conta: concreto segura 4× mais, metal 2×, vidro e papelão quase nada.
13. Reserva por calibre: a pistola .45 e a submetralhadora .45 dividem a mesma munição (`AmmoLedger`).
14. Bala na agulha: recarga tática fica com pente + 1 (`ReloadMath`).
15. Recarga a seco demora mais que a tática.
16. Recarga cartucho a cartucho (escopeta, fuzil), que o tiro interrompe com o que já entrou (`ShellReload`).
17. Recarga automática quando o pente esvazia e há reserva.
18. Clique seco e aviso quando acaba a munição.
19. Arma velha emperra; R destrava (`JamMath`).
20. Estado da arma cai a cada tiro e aumenta a chance de emperrar.
21. Tempo de sacar diferente por arma (pistola rápida, fuzil lento).
22. Troca rápida para a última arma (Z).
23. Até 9 armas no arsenal; o HUD mostra os 9 slots.
24. Armas no chão (`WeaponPickup`): entram no próximo número livre ou viram munição se já tem.
25. Coronhada mirando (F / RB): bate em quem está colado, sem gastar bala; arma longa bate 1,5×.
26. Clarão e traçante saem da boca do cano do modelo na mão (não mais de um ponto fixo no ombro).

### Arma na mão (`WeaponVisuals`, `WeaponToast`)
27. O modelo na mão troca com a arma e é escalado sozinho para o tamanho certo.
28. A arma balança ao andar e "respira" parada (`SwayMath`).
29. Coice visual da arma na mão a cada tiro, ao longo do cano.
30. Inspecionar a arma (segurar J): ela gira e aparece um cartão com skin, desgaste, baixas e estado.
31. Recados curtos na tela: modo de tiro, arma emperrada, arma achada, skin liberada.
32. Contagem de baixas por arma (fica salva).

### Armas de fogo novas (`Data/Weapons`)
33. Revólver .38: 6 tiros, dano alto, cabeça 2,5×.
34. Pistola automática 9 mm: rajada de 3 ou semi.
35. Escopeta de cano serrado: 2 tiros, 10 bagos, devastadora de perto.
36. Fuzil de ferrolho: dano 75, atravessa parede, cabeça 3×, recarga bala a bala.
37. Escopeta remodelada: de bomba, recarga cartucho a cartucho, modelo novo.
38. Submetralhadora remodelada: auto, rajada e semi, calibre .45 e emperra de vez em quando.

### Armas brancas (`Weapons/Melee`)
39. Arma branca na mão multiplica o dano do soco, aumenta o alcance e muda o ritmo do golpe (`MeleeWeaponHolder` + `MeleeCombat`).
40. Durabilidade: cada golpe que acerta gasta, o forte gasta 2; quebra com estilhaço (`DurabilityMath`).
41. Pegar outra arma branca larga a atual no chão, com o que restava de durabilidade.
42. Lâmina corta: golpe leve com faca, facão ou tábua com prego dá 20% a mais.
43. Cano de ferro.
44. Taco de beisebol.
45. Garrafa (quebra no primeiro golpe).
46. Soco-inglês (não quebra, golpe rápido).
47. Tábua com prego.
48. Faca de peixeiro (modelo Poly Haven).
49. Facão (modelo Poly Haven).
50. Pé de cabra (modelo Poly Haven).
51. Modelos montados com primitivas para as armas brancas sem modelo CC0 (`ProceduralMeleeModel`).

### Skins (`Weapons/Skins`)
52. Skin por arma, pintada por papel: metal, cabo e detalhe (`SkinApplier`, sem criar material novo).
53. O papel de cada material sai da cor original do modelo (cinza = aço, marrom = cabo) (`SkinMath.Classify`).
54. Desgaste com 5 nomes (de "Nova de fábrica" a "Veterana do porto"), que suja a cor e tira o brilho.
55. A pintura gasta com os tiros dados com a arma.
56. Skins liberadas por baixas com a arma, com aviso na hora.
57. Troca de skin com K, salva por arma.
58. Skin "Original".
59. Skin "Aço oxidado".
60. Skin "Níquel polido".
61. Skin "Preto fosco".
62. Skin "Nogueira e aço" (3 baixas).
63. Skin "Cabo de marfim" (5).
64. Skin "Ferrugem do porto" (8).
65. Skin "Azul de distintivo" (10).
66. Skin "Cromo da família" (12).
67. Skin "Verde de guerra" (15).
68. Skin "Ouro do cassino" (20).
69. Skin "Gravura prateada" (25).
70. Skin "Vermelho sangue" (30).
71. Skin "Neon da Rua 9" (40, brilha).
72. Skin "Prata da chuva" (50).
73. Skin "Cinza da baía" (60).

### Assets e testes
74. 38 modelos de armas low-poly da Quaternius (CC0) no projeto, prontos para variações e armas futuras.
75. Regra de importação das armas (sem animação, câmera ou luz; materiais com as cores que as skins leem).
76. 19 testes novos das regras puras (rodam fora da Unity no `tools/typecheck`).

## O que falta conferir no PC

A nuvem não roda a Unity. O runtime compilou contra as referências da Unity (só apareceu o ruído
conhecido de APIs da Unity 6 em arquivos que não mudaram) e os 49 testes de regras passaram. O que
**não** foi visto rodando:
- Rotação e posição dos modelos da Quaternius na mão e no chão (`modelEuler`/`modelOffset` no gerador).
- Se o FBX importa com as cores separadas por material (as skins dependem disso).
- O gerador de cena (`PrototypeSceneBuilder.Weapons.cs`) não é compilado fora da Unity: revisado à mão.
