# Avisos de terceiros (código)

Mecânicas de movimentação do `Player/PlayerController` e as contas de `Player/MovementMath` foram
**adaptadas** (reescritas em `Ecos.*`, sem copiar arquivos) a partir dos projetos abertos abaixo.
Todos têm licença permissiva que permite redistribuir num repositório público. As licenças MIT exigem
manter o aviso de copyright; ele segue na íntegra. Assets (modelos, sons, texturas) estão em `CREDITS.md`.

Projetos avaliados e **não** usados: Unity Starter Assets (Unity Companion License, presa ao ecossistema
Unity), Invector e similares da Asset Store (não redistribuíveis), Mixamo (proibido pelo projeto) e
repositórios sem licença ou GPL.

| Mecânica no Ecos | Onde | Fonte | Licença |
| --- | --- | --- | --- |
| Grudar no chão em escada/descida (snap to ground) | `PlayerController.SnapToGround`, `MovementMath.ShouldSnapToGround` | Catlike Coding, tutorial "Movement / Surface Contact" (https://catlikecoding.com/unity/tutorials/movement/surface-contact/) e OpenKCC `KCCUtils.SnapPlayerDown` | MIT-0 / MIT |
| Escorregar em rampa íngreme (g·senθ, sem apoio para pular) | `PlayerController.UpdateSteep`, `MovementMath.IsSteep`/`SteepSlideAcceleration` | OpenKCC (estado de deslize acima do ângulo máximo) e Catlike Coding ("steep contacts") | MIT / MIT-0 |
| Momento projetado na parede (não "correr parado" contra o muro) | `PlayerController.Update` (bloco `CollisionFlags.Sides`) | OpenKCC `KCCUtils.GetBouncedMomentumSafe` | MIT |
| Vault (passar por cima de obstáculo baixo e fino) e escalada de beirada (mantle), inclusive agarrando no ar | `PlayerController.TryStartTraverse`/`UpdateTraverse`, `MovementMath.ClassifyLedge`/`MantleProgress`/`Arc` | Dynamic Parkour System, `VaultObstacle`, `VaultClimbLedge`, `DetectionCharacterController` (https://github.com/knela96/Dynamic-Parkour-System) | MIT |
| Inércia (giro mais lento correndo, freada na meia-volta), inclinação na curva, rampa muda a velocidade, agachar, deslize de joelhos, dano e recomposição de queda | `PlayerController`, `MovementMath` | próprios do Ecos (técnicas comuns de jogos de ação em 3ª pessoa) | — |
| Coyote time, buffer de pulo, altura variável (já existiam) | `Core/JumpMath` | próprios do Ecos | — |

Animações usadas pelas mecânicas novas (`Crouch_*`, `Slide_*`, `ClimbUp_1m_RM`, `NinjaJump_Start`) já
estão no projeto: Universal Animation Library da Quaternius, CC0 (ver `CREDITS.md`).

---

## OpenKCC — Nicholas Maltbie (MIT)

https://github.com/nicholas-maltbie/OpenKCC

```
Copyright (C) 2023 Nicholas Maltbie

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and
associated documentation files (the "Software"), to deal in the Software without restriction,
including without limitation the rights to use, copy, modify, merge, publish, distribute,
sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or
substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING
BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY
CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE,
ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.```

## Dynamic Parkour System — Èric Canela (MIT)

https://github.com/knela96/Dynamic-Parkour-System

```
MIT License

Copyright (c) 2023 Èric Canela
Contact: knela96@gmail.com or @knela96 twitter

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (Dynamic Parkour System), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.```

## Catlike Coding — tutoriais "Movement" (MIT-0)

https://catlikecoding.com/license — o código dos tutoriais é MIT-0 (MIT sem atribuição; o texto dos tutoriais é CC BY-NC-SA e não foi copiado). Pode ser usado sem
obrigação de atribuição; creditamos por gratidão.

```
MIT No Attribution

Copyright 2024 Jasper Flick

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and
associated documentation files (the "Software"), to deal in the Software without restriction,
including without limitation the rights to use, copy, modify, merge, publish, distribute,
sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is
furnished to do so.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT
NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES
OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN
CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
```
