# Assets do Capítulo 1 · A Chuva

Base de arte e som para montar a Vila da Ferrugem (Cap. 1), a cabine telefônica e a delegacia.
Licenças e autores: [CREDITS.md](../CREDITS.md). Tudo CC0.

## Como usar no editor
1. Abrir o projeto: o Unity baixa o **glTFast** e importa tudo sozinho.
   As regras de importação estão em `Scripts/Editor/AssetImportRules.cs` (Humanoid, normal maps, HDRI, áudio).
2. Menu **Ecos ▸ Assets ▸ Gerar materiais (ambientCG)** cria os materiais URP em `Materials/ambientCG/`.
3. Props: arrastar o `.gltf` de `Art/Models/PolyHaven/<nome>/` para a cena (vira prefab).
4. Personagens: `Scripts/Editor/CharacterPrefabBuilder.cs` gera sozinho (ou pelo menu **Ecos ▸ Assets ▸ Gerar personagens**)
   `Prefabs/Gabo_Visual.prefab`, `Prefabs/Capanga_Visual.prefab` e `Art/Characters/Humanoid_Base.controller`.
   Parâmetros do Animator: `Speed` (float, m/s), `Block` (bool) e os triggers `Attack`, `Heavy`, `Counter`,
   `Dodge`, `Hit`, `Telegraph`, `Die`. Root motion desligado; pivô nos pés.
5. Céu: criar um material *Skybox/Cubemap* com um HDRI de `Art/HDRI/` e usá-lo em Lighting ▸ Environment.

## Personagem genérico (troca de skin depois)
`Art/Characters/Quaternius_UAL/UAL1_Standard.fbx` traz o manequim e importa como **Humanoid**.
Como é Humanoid, qualquer modelo futuro do Gabo (também Humanoid) reaproveita estas animações.
Clipes terminados em `_Loop` entram em loop; os terminados em `_RM` usam root motion.

| Uso no jogo | Clipes |
| --- | --- |
| Locomoção | Idle_Loop, Walk_Loop, Walk_Formal_Loop, Jog_Fwd_Loop, Sprint_Loop, Crouch_Idle_Loop, Crouch_Fwd_Loop |
| Esquiva | Roll, Roll_RM, Slide_Start/Loop/Exit, NinjaJump_* |
| Investigação | Interact, PickUp_Table, Fixing_Kneeling, Chest_Open, Idle_Talking_Loop, Idle_TalkingPhone_Loop (cabine!), Idle_FoldArms_Loop, Sitting_* |
| Briga | Punch_Jab, Punch_Cross, Melee_Hook, Melee_Hook_Rec, Sword_Block (bloqueio), Hit_Chest, Hit_Head, Hit_Knockback(_RM), Death01, OverhandThrow |
| Pistola (secundário) | Pistol_Idle_Loop, Pistol_Aim_Up/Neutral/Down, Pistol_Shoot, Pistol_Reload |
| Inimigos / boss | Zombie_Idle_Loop, Zombie_Walk_Fwd_Loop, Zombie_Scratch, Sword_Regular_A/B/C/Combo, Sword_Dash_RM, Shield_* |
| Outros | Jump_Start/Loop/Land, ClimbUp_1m_RM, Push_Loop, Walk_Carry_Loop, Driving_Loop, Idle_Torch_Loop (lanterna) |

## O que tem para cada lugar do Cap. 1
- **Vila da Ferrugem (beco):** fachadas modulares (`modular_urban_apartments_facade`, `modular_factory_facade`),
  escada de incêndio, calhas, canos, cabos, ar-condicionado, portas de enrolar, cerca de arame, latas de lixo,
  sacos, caixas, barril, pneu, carro coberto, barreira de concreto, bueiro, postes e luminárias.
  Texturas: asfalto, aço corrugado (os contêineres-casa saem de caixas do ProBuilder com `CorrugatedSteel007B/C`),
  ferrugem, passarelas de grade, concreto, metal pintado; decalques de vazamento, bueiro e faixa.
- **Cabine telefônica:** `korean_public_payphone_01`.
- **Investigação:** lanterna, lupa, câmera fotográfica, pé de cabra, pistola de serviço.
- **Primeiros socorros:** `medical_box` (analgésico) e `medical_tape` (curativo), usados pelos itens do cenário.
- **Delegacia:** mesa de metal, luminária, gaveteiro, estante, cadeira, lâmpadas fluorescentes.
- **Som:** chuva (rua e janela), tempestade, vento, zumbido de neon, passos, foley, carro, tiros.

## Corpo físico (ragdoll, IK, reações)
Sem asset extra: o ragdoll, o foot IK, o olhar e a reação procedural a golpe são gerados a partir do
esqueleto Humanoid em tempo de execução (`Scripts/Characters`). Qualquer skin Humanoid futura herda tudo.
Root motion vem dos clipes `_RM` da UAL (ex.: `Hit_Knockback_RM`). Detalhes: `.claude/skills/personagens-fisica`.

## Lacunas conhecidas
- Sem chute nem animações de luta mais variadas: resolver com Animation Rigging/procedural ou outro pacote CC0.
- Sem animação de levantar do chão: hoje o nocaute volta à pose em pé por mistura procedural (0,7 s).
- Sem sons de soco/impacto corporal dedicados (por ora: `Foley/` e golpes abafados).
- Sem contêiner de navio pronto: montar com ProBuilder + textura de aço corrugado.
- Sem música.

## Orçamento de tamanho
Os binários vão direto no Git, **sem LFS**: o LFS grátis do GitHub tem só 1 GB/mês de banda, e cada
execução do CI baixaria tudo de novo (~150 MB × jobs). Git comum não tem cota de banda.
Limites do GitHub: arquivo até 100 MB (aviso a partir de 50 MB); repositório idealmente abaixo de 1–2 GB.
Este pacote ocupa ~150 MB. Antes de adicionar mais: texturas em 1K JPG, áudio em OGG, só o que for usado.
