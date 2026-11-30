---
name: personagens-fisica
description: Como funcionam e como mexer no corpo físico dos personagens do Ecos (ragdoll, IK de pés e olhar, reação procedural a golpe, root motion, hit-stop, câmera lenta do golpe final).
---

# Corpo físico dos personagens

Tudo fica em `Assets/_Project/Scripts/Characters` e se instala **sozinho em tempo de execução** em todo
Animator Humanoid da cena (`CharacterPhysicsRig.InstallAll`, via `RuntimeInitializeOnLoadMethod`).
Não precisa refazer cena nem prefab. Trocar a skin = outro FBX Humanoid; o ragdoll se mede pelo esqueleto.

| Peça | Onde fica | O que faz |
|---|---|---|
| `CharacterPhysicsRig` | raiz (com `CharacterController`) | Liga tudo à `Health`: tranco + hit-stop a cada golpe, ragdoll na morte, câmera lenta no golpe final, `TryKnockdown` para a IA. |
| `RagdollRig` | raiz | 11 corpos + `CharacterJoint` (limites do Ragdoll Wizard). Animado = cinemático e colisores desligados. `Knockdown` → chão → levanta misturando a pose. `Die`, `Restore`. |
| `HitFlinch` | objeto do Animator | Mola amortecida que inclina coluna/peito/cabeça na direção do golpe, no `LateUpdate`. |
| `CharacterIK` | objeto do Animator | Foot IK com ajuste de quadril, LookAt no alvo, root motion só em estados com tag `RootMotion`. |
| `RagdollMath`, `TimeMath` | — | Contas puras com testes em `Tests/EditMode/CharacterPhysicsTests.cs`. |

## Regras de luta
- Leve: `Hit` + tranco. Forte: estado `Empurrão` (`Hit_Knockback_RM`, root motion). Contra-ataque: nocaute em ragdoll (capanga; chefe não cai).
- Golpe final = chefe ou nenhum outro inimigo vivo a 18 m → `TimeController.SlowMotion(0.2, 1.6 s)` + volume do Foco.
- `TimeController` é o único dono de `Time.timeScale`: use `HitStop`, `SlowMotion`, `SetFocus`, `SetPaused`.
- `DamageInfo.Point` (mundo) escolhe o osso que recebe o impulso; `Vector3.zero` = tronco.

## Cuidados (do skill `unity:physics-3d-collision`)
- Ragdoll "explodindo" no 1º quadro = colisores sobrepostos. Os colisores já são encolhidos (90% do osso)
  e a autocolisão é ignorada com `Physics.IgnoreCollision`; se mexer nas medidas, confira no Physics Debugger.
- `CharacterController` não recebe `OnCollisionEnter`: use `OnControllerColliderHit` (o Gabo empurra corpos assim).
- Corpos rápidos: `ContinuousSpeculative` só enquanto em ragdoll.
- O controller precisa de **IK Pass** na camada 0; `CharacterPrefabBuilder` liga e refaz controllers antigos.

## Testar no Editor
Play na `Cap01_AChuva`, trave num capanga, contra-ataque (janela amarela) para ver o nocaute; mate o último
capanga ou o chefe para a câmera lenta. Window ▸ Analysis ▸ Physics Debugger mostra os colisores.
