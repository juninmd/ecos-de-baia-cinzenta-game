# Tuning do Capítulo 1 — onde mexer e o que observar

Este documento existe para uma coisa: transformar o que você sente jogando em **um número** que eu possa
mudar. Nada aqui precisa de código novo — quase tudo é campo `[SerializeField]` no componente ou valor em
asset (`Assets/_Project/Data/Weapons/*.asset`).

## 1. Roteiro de playtest (10 minutos)

Jogue com o HUD normal e vá anotando o que incomodou. A ordem importa porque cada trecho testa uma coisa:

| # | Trecho | O que observar | Se estiver fácil demais | Se estiver difícil demais |
| --- | --- | --- | --- | --- |
| 1 | Investigação (3 pistas) | o objetivo guia sozinho? | — | — |
| 2 | Emboscada no beco (2 de mão + 1 armado) | tempo até limpar; dá para ler o aviso amarelo? | `EnemyGunner.burstDamage`, `EnemyBrain.damage`, `telegraphTime` ↓ | os mesmos ↑ |
| 3 | Galpão, 1ª onda (3 armados) | quanto tempo você fica vivo atrás do caixote? a granada dá tempo de sair? | `Grenade.fuseSeconds` ↓, `EnemyGunner.grenadeCooldown` ↓ | `fuseSeconds` ↑, `grenadeCooldown` ↑ |
| 4 | Vigia, fase 2 | a rajada dele te obriga a se mexer? | `BossBrain.gunDamage`, `gunShots` ↑ | ↓ |
| 5 | Último recurso | os 3,2 s dão para mirar e atirar? | `LastStandMath.WindowSeconds` ↓ | ↑ |
| 6 | Vida/analgésico | você termina o capítulo com quantos analgésicos? | `FirstAid.PainkillerHeal` ↓ | ↑ |

Frase que ajuda mais que "está difícil": **"morri duas vezes na 1ª onda porque a granada explodiu antes de
eu ver o aviso"** → isso vira `Grenade.fuseSeconds` e/ou `GrenadeMath.WarnSeconds`.

## 2. Armas (`Data/Weapons/*.asset`)

| Campo | Pistola .45 | Escopeta | SMG | O que muda |
| --- | --- | --- | --- | --- |
| `damage` | 26 | 15 × 8 bagos | 15 | dano por tiro/bago |
| `roundsPerMinute` | 270 | 68 | 780 | cadência |
| `magazineSize` / `reloadSeconds` | 12 / 1,35 | 6 / 2,4 | 30 / 1,9 | ritmo da recarga |
| `baseSpreadDegrees` | 0,7 | 3,4 | 1,4 | precisão parada |
| `spreadPerShot` / `maxSpreadDegrees` | 0,9 / 6 | 1,8 / 9 | 0,5 / 7 | quanto o gatilho travado abre |
| `spreadRecoveryPerSecond` | 8 | 5 | 9 | quão rápido fecha |
| `recoilPitch` / `recoilYaw` | 1,4 / 0,35 | 4,4 / 1,1 | 0,85 / 0,45 | coice na câmera |
| `falloffStart` → `falloffEnd` (piso) | 25 → 55 (72%) | 6 → 20 (25%) | 10 → 34 (45%) | dano por distância |

Editar o asset no Inspector já vale no Play — não precisa regerar a cena.

## 3. Inimigos (`EnemyGunner`, `BossBrain`, `EnemyAim`)

| Campo | Valor | Efeito |
| --- | --- | --- |
| `EnemyGunner.moveSpeed` | 2,6 | velocidade de flanco |
| `preferredRange` / `shootRange` | 8,5 / 16 | distância em que ele para e atira |
| `burstShots` × `burstDamage` / `burstSpacing` | 3 × 6 / 0,14 s | pressão da rajada |
| `telegraphTime` / `attackCooldown` | 0,6 / 1,2 s | aviso e respiro |
| `grenadeCooldown` / `grenadeFuse` | 8 / 2,4 s | frequência e tempo de fuga da granada |
| `BossBrain.gunDamage` / `gunShots` | 9 / 3 | rajada da fase 2 |
| `BossBrain.chargeDamage` | 30 | investida vermelha |
| `EnemyAim.BaseSpreadDegrees` | 3,2° (−0,7°/tiro, mínimo 1,2°) | erro do inimigo |

## 4. Jogador (`PlayerController`, `DiveMath`, `LastStandMath`, `FirstAid`)

| Constante | Valor | Efeito |
| --- | --- | --- |
| `walkSpeed` / `sprintSpeed` / `aimSpeed` | 2,5 / 5 / 1,5 | mobilidade |
| `jumpHeight` / `gravity` | 1,15 / −22 | pulo |
| `DiveMath` (via `PlayerController`) | 4,4 m, ápice 0,85 m, 0,45 s deitado | alcance/duração do shootdodge |
| `LastStandMath.WindowSeconds` | 3,2 s | tempo do último recurso |
| `LastStandMath.ReviveFraction` | 35% | vida ao levantar |
| `FirstAid.PainkillerHeal` / `HealPerSecond` | 35 / 9 | cura do analgésico |
| `FirstAid.BleedPerSecond` / `BleedSeconds` | 1,5 / 10 | sangramento |
| `CoverMath.BlindFireSpread` | 4,5× | penalidade do tiro às cegas |
| `GrenadeThrower.cooldown` / `maxRange` | 5 s / 15 m | granada do jogador |

## 5. O que já está medido por teste (não precisa de olho)

`TimeMath`, `JumpMath`, `DiveMath`, `RagdollMath`, `HealthPool`, `FirstAid`, `Magazine`, `WeaponStats`,
`EnemyAim`, `CoverMath`, `GrenadeMath`, `AudioPitchMath`, `LastStandMath`, `HintMath`, `DamageDirection`,
`WaypointMath`, `DialogueCursor`, `LocomotionMath`, `LookMath` — 94 testes de EditMode.

O que **não** é medido por teste e depende de você: sensação de mira, leitura do aviso, ritmo da luta,
quanto tempo o capítulo leva, e se o capítulo "mostra todas as mecânicas" sem tutorial escrito.
