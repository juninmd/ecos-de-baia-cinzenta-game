# Comparativo com Max Payne 3 — o que dá para medir e o que não dá

Este documento existe porque "melhor que Max Payne 3" não é uma coisa que se afirme sem número. Aqui está
o que é **nosso e medido**, o que é **documentado do MP3**, e o que **não tem número publicado** — nesse
caso eu escrevo "sem número" em vez de inventar.

## Como cada valor foi obtido

- **Ecos (build atual)**: constantes do código e dos assets (`Assets/_Project/Data/Weapons/*.asset`) e
  regras puras cobertas por 94 testes de EditMode. Cada linha diz onde.
- **Max Payne 3**: só o que aparece em fonte pública consultada (Fandom, IGN/GameSpot, GameFAQs, reviews
  da época, linkadas no fim). A Rockstar não publicou telemetria de combate.

## 1. Tempo

| Métrica | Max Payne 3 (documentado) | Ecos (build atual) | Onde no nosso código |
| --- | --- | --- | --- |
| Escala do bullet time | câmera lenta com o mundo desacelerando; **sem fator publicado** | **0,30** do tempo normal; câmera e mira seguem em tempo real | `FocusAbility.slowScale` |
| Recurso do bullet time | barra que drena e recarrega (IGN/GameSpot: "Design & Technology") | **5 s** de barra; −1 s/s ativo, +0,18/s parado, +0,6 por golpe | `FocusAbility` + `FocusMeter` |
| Shootdodge | **ilimitado**, não gasta a barra (Engadget) | ilimitado; voo de **~0,56 s**, 4,4 m, ápice 0,85 m, 0,45 s deitado | `DiveMath`, `PlayerController.StartDive` |
| Invencibilidade no mergulho | corpo no ar, sem dano até pousar (comunidade) | só no ar; deitado leva tiro | `MeleeCombat.Dodge` + `LastStandAirTime` |
| Último recurso (janela) | "alguns segundos em tempo real", entra em bullet time automático (Fandom) | **3,2 s de tempo real**, mundo a 0,22 | `LastStandMath.WindowSeconds` |
| Último recurso (custo) | gasta analgésico e exige arma na mão (Fandom) | 1 analgésico, volta com **35%** da vida e 1,4 s de invulnerabilidade | `LastStandMath.ReviveFraction/GraceSeconds` |
| Granada (pavio) | sem número publicado | **2,4 s** (inimigo) / **2,2 s** (jogador), aviso a partir de 1,2 s | `Grenade` + `GrenadeMath` |

## 2. Dano e ritmo (TTK)

| Situação | Max Payne 3 | Ecos (build atual) | Conta |
| --- | --- | --- | --- |
| Capanga (40 de vida) com pistola | sem número | **2 tiros** (~0,44 s: 26 × 2) | `Pistola45.damage` 26, `roundsPerMinute` 270 |
| Capanga armado (55) com escopeta de perto | sem número | **1 tiro** (8 × 15 = 120 no centro) | `Escopeta` |
| Capanga armado (55) com SMG | sem número | **4 tiros** (~0,23 s a 780 rpm) | `Submetralhadora` |
| Rajada do capanga no jogador (100) | sem número | 3 × 6 = **18 por rajada**, ~1 rajada a cada 2,2 s | `EnemyGunner.burstDamage/attackCooldown` |
| Rajada do chefe (fase 2) | sem número | 3 × 9 = **27** | `BossBrain.gunDamage/gunShots` |
| Granada no jogador | sem número | **55 no centro → 12 na borda**, raio 4,5 m | `Grenade` + `GrenadeMath.DamageAt` |
| Analgésico | recurso de cura (review da época) | **+35** a 9/s (~3,9 s), bolso de 8 | `FirstAid.PainkillerHeal/HealPerSecond` |
| Curativo | — (não existe no MP3) | +10 e estanca sangramento | `FirstAid.BandageHeal` |

## 3. Cobertura e leitura

| Métrica | Max Payne 3 | Ecos (build atual) |
| --- | --- | --- |
| Entrar/sair da cobertura | contextual, um botão (A no controle) | **X** no teclado / **A contextual** no controle (mesmo esquema) |
| Deslizar na cobertura | sim | sim, até 1,8 m para cada lado com canto |
| Tiro às cegas | sim (blind fire) | sim, dispersão **×4,5** (`CoverMath.BlindFireSpread`) |
| Cobertura × granada | granadas forçam sair | estouro ignora parede (pressão); o corpo sai 0,8 s antes |
| Aviso de golpe | sim (leitura de animação) | aviso amarelo 0,6 s + HUD; contra-ataque **V** |
| Direção do tiro no HUD | sem equivalente documentado | arco de 1,4 s (`DamageDirection`) |

## 4. O que NÃO está medido (e por que eu não afirmo vitória)

1. **Sensação**: resposta ao mouse, peso do recuo, sensação de morte — só um humano sente. Nenhum número aqui
   prova "melhor".
2. **TTK do MP3**: não há telemetria pública; comparar nosso TTK com o do MP3 seria inventar.
3. **Direção de arte, animação e áudio final**: os modelos do Ecos são CC0 (Quaternius) e o áudio é Kenney;
   o MP3 tem captura de movimento e mixagem AAA. Nisso o Ecos **não** é comparável — e é o principal motivo
   de o build não "parecer" AAA de mercado.
4. **Comparação visual lado a lado**: vídeo do jogo da Remedy é material protegido; não é redistribuível
   neste repositório público.

## 5. Fontes consultadas

- Max Payne Wiki (Fandom) — [Bullet Time](https://maxpayne.fandom.com/wiki/Bullet_Time),
  [Last Man Standing](https://maxpayne.fandom.com/wiki/Last_Man_Standing) (acesso por busca; o site bloqueia
  leitura automatizada direta).
- IGN, *Max Payne 3: Behind Bullet Time* — <https://www.ign.com/articles/2011/11/17/max-payne-3-behind-bullet-time-2>
- Rockstar Newswire, *IGN Interview: Bullet Time Theory in Max Payne 3* —
  <https://www.rockstargames.com/newswire/article/9k124883811k72/ign-interview-bullet-time-theory-in-max-payne-3.html>
- Engadget, *Learning how to 'shootdodge' with Max Payne 3* —
  <https://www.engadget.com/2012-03-01-learning-how-to-shootdodge-with-max-payne-3.html>
- GameSpot, *Max Payne 3 — Bullet Time Design & Technology* — <https://www.youtube.com/watch?v=xBiNWVhnxTg>
- GameFAQs, *Why does shootdodge also decrease bullet time?* —
  <https://gamefaqs.gamespot.com/boards/958969-max-payne-3/62981413>

Se algum número do MP3 for encontrado depois, ele entra nesta tabela com a fonte ao lado — e aí a comparação
deixa de ser de intenção e passa a ser de grandeza.
