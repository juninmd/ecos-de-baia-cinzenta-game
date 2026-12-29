# Roadmap

Guia de preparação (pesquisa, referências, licenças): ver o documento "Antes do Capítulo 1" no projeto.

## Fase 0 — Base
- [x] Estrutura Unity 6 + URP + Input System
- [x] Movimento, interação e dossiê de pistas
- [x] Cena protótipo gerada por menu
- [x] Câmera Cinemachine 3 (exploração + combate) com lock-on
- [x] Luta corpo a corpo: combo, golpe forte, defesa, esquiva, contra-ataque
- [x] Foco (câmera lenta) com medidor, sem brigar com a pausa
- [x] Capangas com fila de ataque (máx. 2) e chefe de teste com 2 fases e fraqueza ligada a uma pista
- [x] Save por checkpoint (JSON) e retorno após cair
- [x] HUD provisório (vida, Foco, alvo, chefe, dossiê, pausa)
- [x] Testes automáticos (EditMode) e workflow de build + release (GameCI)
- [x] Primeiros socorros: analgésico (cura aos poucos), curativo, sangramento e itens no cenário
- [x] Conversa com o Silva e exame das pistas em caixa de diálogo (falas adaptadas do livro)
- [x] HUD que orienta: marcador do objetivo, lista de pistas da cena, aviso de contra-ataque / esquiva, progresso salvo
- [x] Base de ambiente noir: plantas de nível, clima por zona, trilha por tensão e quarteirão modelo (`docs/AMBIENTE.md`)
- [x] História linear: checkpoint por etapa, continuar ao reabrir o jogo e portão do galpão
- [x] Verificador de compilação sem Unity (`tools/typecheck/check.sh`)
- [ ] Segredos da licença Unity no GitHub (Antonio) → primeira release
- [x] Modelos e animações CC0 (Quaternius) nos prefabs `Gabo_Visual` (aparência canônica fiel ao livro) / `Capanga_Visual`

## POC jogável — Cap. 1 · Olhos de Vidro
- [x] Roteiro do capítulo (`Cap01Director`): chegada → investigar 3 pistas → emboscada → capangas → chefe → pendrive
- [x] Cutscenes com câmera Cinemachine, faixas de cinema, legendas e fade (Enter pula)
- [x] Vila da Ferrugem com props Poly Haven, materiais ambientCG, chuva, neons, som ambiente
- [x] Pós-processamento noir (URP) e efeito visual do Foco
- [x] Objetivo na tela, aviso de pista nova, tela de fim de capítulo
- [x] Tour automático de prints (`-ecosTour`, menu Ecos ▸ Build ▸ Windows + prints automáticos, job `prints` no CI)

## Fase 1 — Vertical slice: Parte I · A Chuva
- [ ] Investigação: visão forense, quadro de dedução no dossiê, interrogatório simples
- [ ] Reconstrução pelas lentes do cadáver (gravação dos últimos segundos)
- [ ] Greybox da Vila da Ferrugem (cap. 1) jogável do início ao fim
- [ ] Chuva, asfalto molhado, neons e pós-processamento noir
- [ ] Ambiente sonoro e mixer (música, SFX, voz, ambiente)
- [ ] Diálogo com escolhas (Gabo × Aria), retratos e dados em ScriptableObject
- [ ] UI definitiva (UI Toolkit): menu, opções, dossiê
- [ ] Pistola rara (hitscan) para momentos pontuais
- [ ] IA com NavMesh

## Fase 2 — Partes II–IV
- [ ] Ruído Branco (Miranda), A Rede, O Jogo (Gamemaster) — chefes definidos pela lore
- [ ] Localização pt-BR / en

Fonte da lore: `docs/arcos.md` e `docs/cronologia.md` no repositório do livro.
