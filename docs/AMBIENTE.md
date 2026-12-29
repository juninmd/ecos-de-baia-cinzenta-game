# Ambiente noir

A referência é o clima de *Max Payne 1*: noite sem fim, cidade gasta, poças de luz quente no escuro frio, interiores
apertados e música que aperta quando alguém parte para cima. O conteúdo é nosso: chuva perpétua no lugar da neve,
a Vila da Ferrugem, assets CC0 e trilha composta em código. Nada foi copiado do jogo.

## Onde mexer

| Quero mudar | Arquivo |
| --- | --- |
| Cenário, props, luzes e letreiros do Cap. 1 | `Level/Cap01Blueprint.cs` |
| Peças prontas (fachada, poste, escada de incêndio, caçamba, pilha de caixote, canos, fiação) | `Level/NoirKit.cs` |
| Névoa, luz ambiente, lua e som de um tipo de lugar | `Atmosphere/Moods.cs` |
| Notas, acordes e batida da trilha | `Audio/NoirScoreSynth.cs` |
| Quando a tensão sobe e que camada toca | `Audio/ScoreMath.cs` |
| Cor e contraste da imagem (rua, interior, Foco) | `Editor/PrototypeSceneBuilder.Post.cs` |

## Criar um nível novo

1. Copie `Level/NoirBlockBlueprint.cs` com outro nome e troque as peças. X é leste, Z é norte, medidas em metros.
2. Registre a planta em `tools/preview/export/Program.cs`, em `Tests/EditMode/LevelBlueprintTests.cs` e em
   `Editor/LevelTemplates.cs` (menu).
3. Veja sem a Unity: `node tools/preview/shoot.cjs <planta> <pasta>`; os pontos de vista ficam em `tools/preview/views.json`.
4. Na Unity, o menu **Ecos ▸ Níveis** gera a cena já com Gabo, câmera, HUD, clima, chuva e som. Gente, pistas e roteiro
   entram depois, como em `PrototypeSceneBuilder.Build()`.

`BlueprintRules` reprova a planta no CI quando:

- um kit `modular_*` entra inteiro (vem com o catálogo de peças todo espalhado);
- um objeto passa de 5,5 m ou fica enterrado no chão;
- alguma peça bloqueia o caminho do jogador (`Path`) ou um trecho dele fica sem luz por perto.

`Level/ModelCatalog.cs` guarda o tamanho real de cada modelo. Ao baixar um novo, rode
`python3 tools/preview/check_catalog.py`: ele diz a linha que falta.

## Caminho único

O jogo é linear. A planta é um corredor com cara de cidade: o que se vê além do caminho é fachada. Atalho e canto
opcional podem existir dentro de uma etapa, mas a etapa seguinte só abre quando o roteiro manda.

## Regras de luz

- Cada luz tem dono visível: poste, neon, arandela, viatura, luminária.
- Quente é gente (sódio 1.0/0.6/0.28, tungstênio); frio é cidade (luar, neon ciano). O magenta é da Aeterna.
- O escuro entre duas poças de luz é de propósito, mas o caminho do jogador nunca fica sem luz no alcance.
- O projeto está em espaço de cor **Linear**. Em Gamma as luzes somam errado e o contraste vira cinza.
- O chão é feito em ladrilhos porque o URP limita as luzes por objeto (8). Um piso único de 88 m perderia luzes.

## Clima por zona

`AtmosphereDirector` lê a posição da câmera e mistura as `AtmosphereZone` da cena. As zonas abertas vêm antes e as
cobertas por cima. Mudam névoa, ambiente, lua, pós de interior, volume da chuva (fora × no telhado), vento e cidade.
Em zona coberta a gota de chuva morre no teto. O relâmpago soma por cima do clima do lugar.

## Som

- **Trilha** (`NoirScore`): três camadas de 32 s em ré menor que tocam juntas. Colchão sempre, piano na calma, pulso
  com inimigo em luta. Sobe em segundos e desce devagar. Volume em **Esc ▸ opções**.
- **Cidade** (`CityAmbience`): buzina de navio, sirene, trem elevado e metal gemendo, a cada 16 a 38 s, de um lado
  qualquer e abafados dentro do galpão.

## Limites da prévia

`tools/preview` usa three.js no Chromium. Serve para composição, escala e equilíbrio de luz. Não mostra chuva, névoa
rasteira, personagens, pistas nem o pós-processamento real do URP. Precisa de `npm install` em `tools/preview`,
Playwright com Chromium e .NET 8.
