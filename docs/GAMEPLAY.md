# Jogabilidade nível AAA no Capítulo 1 — régua, referências e mecânicas

Este documento é a bússola do combate. Ele diz o que "AAA" significa **neste** projeto, de onde vem
cada mecânica e como conferir que ela funciona. Arte não entra na conta: o repositório é público e só
usa asset CC0 (Quaternius, Poly Haven, ambientCG, Kenney), então o que se compara aqui é **jogabilidade,
resposta ao comando, leitura da luta e fluxo do capítulo** — não fidelidade visual.

## 1. A régua

O Capítulo 1 é a vitrine: em ~12 minutos ele precisa mostrar **toda** mecânica do jogo, na ordem em que
o jogador aprende, sem tutorial escrito na tela. A régua de aceite, medida no controle:

| Critério | O que se sente quando está certo | Como conferir |
| --- | --- | --- |
| Resposta | O tiro sai no mesmo quadro do clique; o corpo reage no mesmo quadro do impacto | tour de prints + olho no Play |
| Leitura | Dá para dizer quem vai atacar, quem está morto e para onde ir sem ler texto | jogar sem HUD |
| Ritmo | Toda luta tem 20–40 s de pressão e um respiro; nunca duas ondas iguais | cronômetro no Play |
| Consequência | Errar custa vida, e vida custa analgésico; o último recurso dá uma segunda chance real | morrer de propósito |
| Espetáculo | Cair em câmera lenta, matar em pleno mergulho e levantar do chão parece cinema | Prints/ |

Nada aqui depende de arte nova. Depende de números, estados e retorno (som, tremor, partícula, HUD).

## 2. Referências (e o que foi copiado de cada uma)

| Fonte | O que interessa | Onde entra |
| --- | --- | --- |
| **Max Payne 3** (Remedy/Rockstar, 2012) | shootdodge (mergulho com mira livre no ar), bullet time com medidor, **Last Man Standing** (queda em câmera lenta + matar quem atirou para gastar analgésico), combate de cobertura com tiro às cegas, câmera lenta no último inimigo do grupo, transição corte→jogo sem corte | `Combat/LastStand`, `Combat/MeleeCombat.Dodge`, `Combat/Cover`, `Characters/CharacterPhysicsRig` (golpe final) |
| **Max Payne 1/2** | narração noir, analgésico como recurso escasso, tiroteio em corredor | `Items/FirstAid`, `Dialogue`, `Chapter/Cap01Director` |
| **Sifu / Sekiro** | aviso de golpe com janela de contra-ataque, postura e cambaleio | `Combat/EnemyBrain`, `Combat/Combatant.IsTelegraphing` |
| **Resident Evil 4 Remake** | mira sobre o ombro, disparo com dispersão, recuo por arma | `Camera/CameraTargetRig`, `Combat/Weapons` |
| **The Last of Us Part II** | IA que flanqueia e procura cobertura, leitura de "estou cercado" | `Combat/EnemySquad`, `Combat/Cover` |
| **Doom Eternal** | fluxo: cada morte devolve recurso, o jogador nunca para | `Combat/FocusAbility`, `Items/Pickup` |

Links usados na pesquisa (GameSpot, Fandom, reviews da época):

- GameSpot, *Max Payne 3 — Bullet Time Design & Technology* — <https://www.youtube.com/watch?v=xBiNWVhnxTg>
- Max Payne Wiki, *Bullet Time* (inclui Last Man Standing) — <https://maxpayne.fandom.com/wiki/Bullet_Time>
- GameFAQs, *Why does shootdodge also decrease bullet time?* — <https://gamefaqs.gamespot.com/boards/958969-max-payne-3/62981413>
- Rotorob, *Max Payne 3 review* (detalha o "downed" e a leitura de combate) — <https://rotorob.com/2012/05/24/video-game-review-max-payne-3/>

O que **não** foi copiado: arte, som e texto. Só as regras de design, reescritas para o Gabo.

## 3. Mecânicas e números

Todos os números de ajuste vivem em constantes nomeadas ou campos `[SerializeField]`, nunca soltos.

### 3.1 Bullet time (`FocusAbility` + `TimeController`)
- Medidor de 5 s; recarrega 0,18/s e +0,6 por golpe acertado.
- Mundo a 30% da velocidade; **câmera e mira continuam em tempo real** (é o que separa o bullet time
  de "jogo travado").
- Pausa vence tudo; hit-stop e câmera lenta cinemática multiplicam.

### 3.2 Shootdodge (`MeleeCombat.Dodge` + `PlayerController.StartDive`)
- Esquivar **mirando** vira mergulho: **4,4 m** de distância, ápice de **0,85 m** (~0,56 s no ar), arrasto 1,2.
- Invencibilidade só durante o voo; deitado no chão o Gabo está exposto.
- No ar o corpo segue o impulso e a mira continua na câmera (360°), como no Max Payne 3.
- Pousar custa **0,45 s deitado**; depois ele levanta sozinho, ainda mirando.
- Mergulhar com Foco no medidor desconta o voo e desacelera o mundo (o resto do medidor continua sendo do bullet time).
- A câmera abre 7° de campo de visão e inclina 7° para o lado do mergulho.

### 3.3 Último recurso (`Combat/LastStand`)
- Gatilho: dano que zeraria a vida, **com** analgésico no bolso e uma vez por queda.
- Janela: **3,2 s de tempo real** (não encolhe com a câmera lenta) para matar quem deu o tiro fatal.
- Sucesso: gasta 1 analgésico, volta com **35%** da vida e 1,4 s de invulnerabilidade.
- Falha: morte normal. O jogo nunca "perdoa" duas vezes seguidas.
- Durante a queda o Gabo não anda nem golpeia, mas mira e atira.

### 3.4 Armas (`Combat/Arsenal` + `WeaponData`)
- Três armas em asset: pistola .45, escopeta curta e submetralhadora (troca em 1/2/3 ou roda do mouse).
- Cada arma tem pente e **reserva próprios**; a recarga só enche o que a reserva tem, e trocar guarda o pente.
- Dispersão abre por tiro e fecha com o tempo; recuo empurra a câmera para cima e volta com o mouse.
- Escopeta: 8 bagos de 15, queda de dano de 6 m a 20 m (até 25%). Submetralhadora: automática, 780 tiros/min.
- Caixas de munição no cenário repõem uma arma específica (E).

### 3.5 Inimigos armados (`Combat/EnemyGunner`)
- Mantém ~8,5 m, atira rajadas de 3 tiros (6 de dano cada, 0,14 s entre eles) com **aviso amarelo** antes.
- O primeiro tiro da rajada erra mais; cada tiro seguinte aperta o grupo; longe abre.
- Perdeu a linha de tiro? Contorna em diagonal para reaparecer de outro ângulo.
- Pressionado de perto, recua atirando; cercado, anda de lado em vez de ficar parado.
- A bala é `Linecast`: caixa, coluna e parede param o tiro — cobertura funciona.
- O último de cada grupo morre em câmera lenta (regra já existente em `CharacterPhysicsRig`).

### 3.6 Leitura de combate (HUD)
- Marcador de acerto no centro quando a bala entra; "RECARREGANDO" enquanto a arma recarrega.
- Arco vermelho no lado de onde veio o tiro, sumindo em 1,4 s (`UI/DamageDirection`, puro e testado).
- Barra de vida, analgésicos/curativos, arma + pente + reserva e slots 1-2-3.
- Vignette vermelho pulsando com vida baixa; dica de uma vez no rodapé quando a mecânica faz falta.
- Todos os textos do HUD em tempo real (`unscaledTime`): no bullet time a interface não trava.

### 3.7 Cobertura contextual (`Player/PlayerCover` + `CoverMath`)
- **X** encosta no obstáculo à frente (parede, contêiner, barreira); o corpo fica de costas para ele e a câmera desce um pouco.
- **A/D** desliza pela lateral (até 1,8 m para cada lado, com canto): é assim que se troca de ângulo sem sair da cobertura.
- **Clique** atira **às cegas** por cima do obstáculo: a mira abre 4,5× (`CoverMath.BlindFireSpread`), então cobertura não vira sniper.
- **X** de novo, puxar o analógico para trás ou pular sai.
- Só superfície vertical com pelo menos 0,5 m conta: caixote baixo não esconde (o SphereCast pega a face, não o topo).

### 3.8 O Vigia com arma (fase 2)
- Abaixo de 50% de vida o chefe muda de postura e **o primeiro ataque é sempre uma rajada de 3 tiros** (9 de dano cada).
- A rajada usa o mesmo erro dos capangas (`EnemyAim`) e a mesma bala física (`Ballistics`): dá para ler o aviso, mergulhar ou se esconder atrás de cobertura.
- Depois disso ele alterna rajada, investida vermelha (só esquivando) e combo de corpo a corpo.

### 3.9 Granada (`Combat/Grenade` + `GrenadeMath`)
- O capanga joga granada quando o jogador **fica em cobertura** ou some da linha de tiro por mais de 1,5 s.
- Pavio de **2,4 s**: o corpo pisca mais rápido, o HUD mostra a seta de onde veio e a contagem.
- O estouro é **pressão**: ignora parede, então esconder-se atrás do caixote não salva — 55 de dano no centro, 12 na borda.
- A cobertura **expulsa** o jogador: a menos de 0,8 s do estouro o Gabo sai sozinho do encosto (e o estouro também arranca).
- Arremesso com balística real (`GrenadeMath.Velocity`): dá para ver a granada voando e cair no pé.

### 3.10 Áudio no bullet time (`Fx/SlowMotionAudio`)
- O mundo desacelera e **o áudio desce de tom** (`AudioListener.pitch`), de 1,0 até 0,55 conforme o tempo.
- Volta suave (7 unidades de tom por segundo real); pausa não muda o tom.
- Sem asset de mixer: o efeito vale para todas as fontes, inclusive o som posicional dos capangas.

### 3.11 Granada na mão do Gabo (`Player/GrenadeThrower`)
- **G** (ou segurar LB e apertar RB) joga na direção da mira; 2 granadas no bolso, até 3, recarga de 5 s.
- Alcance máximo de 15 m, cortado por `GrenadeMath.ClampTarget`; arremesso balístico com queda real.
- Mesmo estouro de pressão do inimigo (`Grenade`): ignora parede, então tira o capanga de trás do caixote.
- HUD mostra "G · GRANADA ×N" com barra de recarga.

### 3.12 Apresentação (o que dá para fazer sem arte nova)
- **Buracos de bala**: pool de 64 discos escuros no ponto do impacto, alinhados pela normal (`Fx/BulletHoles`).
- **Faísca no cano**: esfera emissiva de 2 quadros no muzzle, maior na escopeta (`Arsenal.Flash`).
- **Estouro de granada**: luz + bola de fogo emissiva que cresce + faíscas (`Fx/BlastFlash`).
- **Som posicional**: tiro de capanga/chefe sai de um pool de 8 fontes 3D no cano (`SfxBank.GunshotAt`), não mais no centro da tela.
- **Áudio no tempo**: todo o áudio desce de tom junto com o bullet time (`Fx/SlowMotionAudio`).

## 4. Fluxo do Capítulo 1

Cada trecho existe para testar uma mecânica e é anunciado pelo nível, não por texto.

| # | Trecho | Ensina / testa | Como o nível ensina |
| --- | --- | --- | --- |
| 1 | Chegada na chuva | andar, câmera, examinar | rua estreita, pista brilhando, Silva olhando |
| 2 | Cena do crime | investigação, dossiê, diálogo | três pistas em três direções diferentes |
| 3 | Emboscada no beco | luta corpo a corpo, contra-ataque | dois capangas desarmados, corredor sem saída |
| 4 | Galpão (cobertura) | tiro, cobertura, bullet time, shootdodge, granada | caixas na altura do peito; 3 capangas armados em dois turnos; granada pune quem fica parado; o chefe só entra quando o galpão cai |
| 5 | O Vigia | chefe, golpe forte, analgésico, cobertura | arena aberta; fase 2 do chefe abre com rajada, então cobertura e esquiva voltam a valer |

## 5. Status

| Item | Estado |
| --- | --- |
| Último recurso | ✅ implementado (`LastStand` + HUD + câmera) |
| Shootdodge 2.0 (no chão, 360°, levantar) | ✅ implementado (`DiveMath` + `PlayerController.StartDive`) |
| Armas em `ScriptableObject` | ✅ implementado (`Arsenal` + `WeaponData` + `WeaponStats`) |
| Inimigos armados com cobertura | ✅ implementado (`EnemyGunner` + `EnemyAim`; cobertura por geometria) |
| Arenas que ensinam sem texto | ✅ implementado (2ª onda no galpão, cobertura e dicas de uma vez) |
| Cobertura contextual do jogador | ✅ implementado (`PlayerCover` + `CoverMath`, tiro às cegas) |
| Granada que tira o jogador da cobertura | ✅ implementado (`Grenade` + `GrenadeMath`, aviso no HUD) |
| Granada na mão do jogador | ✅ implementado (`GrenadeThrower`, mesma bala/estouro) |
| Áudio grave no bullet time | ✅ implementado (`SlowMotionAudio` + `AudioPitchMath`) |
| Chefe com fase de tiro | ✅ implementado (`BossBrain.GunBurst`, primeira ação da fase 2) |

A tabela é atualizada no mesmo PR que muda a mecânica — se ela mente, o PR está errado.
