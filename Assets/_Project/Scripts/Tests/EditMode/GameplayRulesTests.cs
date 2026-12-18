using System.Collections.Generic;
using Ecos.Combat;
using Ecos.Gameplay;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class GameplayRulesTests
    {
        [Test]
        public void Folego_GastaEsgotaERecuperaDepoisDaPausa()
        {
            var s = new StaminaPool(100f) { RegenDelay = 1f, RegenPerSecond = 50f, RecoverAt = 0.3f };
            Assert.IsTrue(s.TrySpend(60f));
            Assert.IsFalse(s.TrySpend(60f), "não tem 60");
            Assert.IsFalse(s.Drain(100f, 1f));
            Assert.IsTrue(s.Exhausted);
            s.Tick(0.5f);
            Assert.AreEqual(0f, s.Current, 1e-4f, "ainda na pausa");
            s.Tick(0.6f);
            Assert.IsTrue(s.Exhausted, "30 de 100 ainda não");
            s.Tick(0.6f);
            Assert.IsFalse(s.Exhausted);
        }

        [Test]
        public void Postura_QuebraAtordoaEEsvazia()
        {
            var p = new PoiseMeter(50f) { StunSeconds = 1f, DecayDelay = 1f, DecayPerSecond = 10f };
            int broke = 0;
            p.GuardBroken += () => broke++;
            p.Add(PoiseMeter.PoiseDamage(AttackKind.Heavy, 20f)); // 32
            Assert.IsFalse(p.Broken);
            p.Tick(2f); // 1 s de pausa + 1 s esvaziando
            Assert.AreEqual(22f, p.Current, 1e-3f);
            p.Add(PoiseMeter.PoiseDamage(AttackKind.Counter, 20f)); // 44 → cheio
            Assert.IsTrue(p.Broken);
            Assert.AreEqual(1, broke);
            p.Add(100f);
            Assert.AreEqual(1, broke, "atordoado não quebra de novo");
            p.Tick(1.1f);
            Assert.IsFalse(p.Broken);
            Assert.AreEqual(0f, p.Current);
            Assert.Less(PoiseMeter.PoiseDamage(AttackKind.Ranged, 10f), 10f);
        }

        [Test]
        public void Parry_SoNaJanela_EImbloqueavelPassa()
        {
            Assert.IsTrue(ParryRules.IsPerfect(0.1f));
            Assert.IsFalse(ParryRules.IsPerfect(0.3f));
            Assert.IsFalse(ParryRules.IsPerfect(-0.1f));
            Assert.AreEqual(0f, ParryRules.Incoming(20f, true, true, 0.75f, false));
            Assert.AreEqual(5f, ParryRules.Incoming(20f, true, false, 0.75f, false), 1e-4f);
            Assert.AreEqual(20f, ParryRules.Incoming(20f, false, false, 0.75f, false));
            Assert.AreEqual(20f, ParryRules.Incoming(20f, true, true, 0.75f, true));
        }

        [Test]
        public void Abate_PorTrasSemSerVisto_ExecucaoComGuardaQuebrada()
        {
            Assert.IsTrue(TakedownRules.CanStealthTakedown(20f, 1.2f, false));
            Assert.IsFalse(TakedownRules.CanStealthTakedown(20f, 1.2f, true), "ele te viu");
            Assert.IsFalse(TakedownRules.CanStealthTakedown(120f, 1.2f, false), "de frente");
            Assert.IsFalse(TakedownRules.CanStealthTakedown(20f, 3f, false), "longe");
            Assert.IsTrue(TakedownRules.CanExecute(true, 2f));
            Assert.IsFalse(TakedownRules.CanExecute(false, 1f));
            Assert.AreEqual(40f, TakedownRules.Damage(false, 100f, 40f));
            Assert.AreEqual(44f, TakedownRules.Damage(true, 220f, 200f), 1e-4f, "chefe leva 20%");
        }

        [Test]
        public void Buffer_GuardaOComandoPorUmaJanela()
        {
            var b = new InputBuffer<string>(0.2f);
            b.Push("soco");
            b.Tick(0.1f);
            Assert.IsTrue(b.TryConsume(out var c));
            Assert.AreEqual("soco", c);
            Assert.IsFalse(b.TryConsume(out _), "consome uma vez só");
            b.Push("chute");
            b.Tick(0.3f);
            Assert.IsFalse(b.TryConsume(out _));
        }

        [Test]
        public void Empurrao_DurabilidadeEArremesso()
        {
            Assert.AreEqual(10f, KnockbackMath.Speed(10f, 0f));
            Assert.Less(KnockbackMath.Speed(10f, 0.5f), 1f);
            Assert.AreEqual(1.25f, KnockbackMath.TotalDistance(10f, 8f), 1e-4f);
            var d = new Durability(2);
            Assert.IsFalse(d.Use());
            Assert.IsTrue(d.Use());
            Assert.IsFalse(d.Use(), "já quebrada");

            Assert.AreEqual(10.19f, ThrowMath.Range(10f, 45f, -9.81f), 0.01f);
            Assert.IsTrue(ThrowMath.LaunchAngle(8f, 0f, 10f, -9.81f, out float deg));
            Assert.AreEqual(8f, ThrowMath.Range(10f, deg, 9.81f), 0.05f, "o ângulo achado acerta o alvo");
            Assert.AreEqual(0f, ThrowMath.HeightAt(8f, 10f, deg, 9.81f), 0.05f);
            Assert.IsFalse(ThrowMath.LaunchAngle(30f, 0f, 10f, -9.81f, out _), "fora do alcance");
            Assert.AreEqual(0f, ThrowMath.ImpactDamage(2f, 1f));
            Assert.Greater(ThrowMath.ImpactDamage(12f, 2f), ThrowMath.ImpactDamage(12f, 0.5f));
        }

        [Test]
        public void Inventario_LimiteRemoveESalva()
        {
            var inv = new Inventory();
            inv.SetLimit("garrafa", 3);
            Assert.AreEqual(3, inv.Add("garrafa", 5));
            Assert.AreEqual(0, inv.Add("garrafa"));
            Assert.AreEqual(2, inv.Add("grampo", 2));
            Assert.IsTrue(inv.Remove("grampo"));
            Assert.IsFalse(inv.Remove("grampo", 5));
            Assert.IsTrue(inv.Has("grampo"));
            Assert.IsTrue(inv.Remove("grampo"));
            Assert.IsFalse(inv.Has("grampo"));
            inv.Add("chave_guarita");
            var saved = inv.Serialize();
            var other = new Inventory();
            other.Restore(saved);
            Assert.AreEqual(3, other.Count("garrafa"));
            Assert.AreEqual(1, other.Count("chave_guarita"));
        }

        [Test]
        public void Fechadura_PontoDoceAbreEForcarQuebraGrampo()
        {
            var l = new LockpickState(120f, 8f);
            Assert.AreEqual(1f, l.MaxTurn(125f));
            Assert.AreEqual(0f, l.MaxTurn(30f));
            Assert.Less(l.MaxTurn(70f), l.MaxTurn(100f), "esquenta perto do ponto");
            l.Apply(30f, 0.5f, 1f);
            Assert.Less(l.PickHealth, 1f);
            l.Apply(30f, 0.5f, 2f);
            Assert.IsTrue(l.PickBroken);
            l.NewPick();
            l.Apply(118f, 1f, 0.1f);
            Assert.IsTrue(l.Open);
        }

        [Test]
        public void Teclado_ConfereSozinhoEBloqueia()
        {
            var k = new KeypadCode("0713");
            foreach (var c in "1111") k.Press(c);
            Assert.AreEqual(1, k.Failures);
            Assert.AreEqual("", k.Entered);
            Assert.IsFalse(k.Press('x'));
            foreach (var c in "071") Assert.IsFalse(k.Press(c));
            Assert.IsTrue(k.Press('3'));
            var t = new KeypadCode("12");
            for (int i = 0; i < 3; i++) { t.Press('9'); t.Press('9'); }
            Assert.IsTrue(t.LockedOut);
            Assert.IsFalse(t.Press('1') || t.Press('2'));
        }

        [Test]
        public void Alavancas_EmCadeiaESequencia()
        {
            var p = new SwitchPuzzle(new[] { false, true, false }, SwitchPuzzle.ChainLinks(3));
            p.Toggle(0); // F T F → T F F
            Assert.IsTrue(p.IsOn(0));
            Assert.IsFalse(p.IsOn(1));
            p.Toggle(2); // → T T T
            Assert.IsTrue(p.Solved);
            Assert.AreEqual(2, p.Moves);
            p.Toggle(1);
            Assert.IsTrue(p.Solved, "resolvido trava");

            var s = new SequenceLock(3, 1, 2);
            Assert.IsFalse(s.Input(3));
            Assert.IsFalse(s.Input(2)); // errou: volta
            Assert.AreEqual(0, s.Progress);
            s.Input(3); s.Input(3); // repetir o primeiro mantém 1
            Assert.AreEqual(1, s.Progress);
            s.Input(1);
            Assert.IsTrue(s.Input(2));
        }

        [Test]
        public void Suavizacao_PontasEVaiEVolta()
        {
            foreach (Ease e in System.Enum.GetValues(typeof(Ease)))
            {
                Assert.AreEqual(0f, Easing.Evaluate(e, 0f), 1e-3f, e.ToString());
                Assert.AreEqual(1f, Easing.Evaluate(e, 1f), 1e-3f, e.ToString());
            }
            Assert.Less(Easing.Evaluate(Ease.InQuad, 0.5f), 0.5f);
            Assert.Greater(Easing.Evaluate(Ease.OutBack, 0.8f), 1f, "passa do ponto e volta");
            Assert.AreEqual(0.5f, Easing.PingPong(1f, 2f, 1f), 1e-4f);
            Assert.AreEqual(1f, Easing.PingPong(2.5f, 2f, 1f), 1e-4f, "pausa no fim");
            Assert.AreEqual(0.5f, Easing.PingPong(4f, 2f, 1f), 1e-4f, "voltando");
        }

        [Test]
        public void Temporizadores_RegressivoCronometroIntervalo()
        {
            var cd = new CountdownTimer(2f);
            bool stopped = false;
            cd.Stopped += () => stopped = true;
            cd.Start();
            cd.Tick(1f);
            Assert.AreEqual(0.5f, cd.Progress, 1e-4f);
            cd.Tick(1.5f);
            Assert.IsTrue(cd.Finished && stopped && !cd.Running);
            var sw = new StopwatchTimer();
            sw.Start(); sw.Tick(1f); sw.Pause(); sw.Tick(5f); sw.Resume(); sw.Tick(0.5f);
            Assert.AreEqual(1.5f, sw.Time, 1e-4f);
            var it = new IntervalTimer(0.5f);
            int n = 0;
            it.Elapsed += () => n++;
            it.Start(); it.Tick(1.6f);
            Assert.AreEqual(3, n);
        }

        [Test]
        public void DificuldadeAdaptativa_AfrouxaQuemMorreEApertaQuemPassaLimpo()
        {
            var d = new AdaptiveDifficulty();
            d.OnPlayerDeath();
            d.OnPlayerDeath();
            Assert.Less(d.Scale, 1f);
            for (int i = 0; i < 20; i++) d.OnPlayerDeath();
            Assert.AreEqual(d.Min, d.Scale, 1e-4f);
            for (int i = 0; i < 40; i++) d.OnSectionCleared(0.9f);
            Assert.AreEqual(d.Max, d.Scale, 1e-4f);
            Assert.AreEqual(0, d.DeathsInRow);
        }

        [Test]
        public void Nota_InvestigacaoPesaEMorrerCusta()
        {
            var perfeito = new ChapterStats { CluesFound = 6, CluesTotal = 6, ShotsFired = 10, ShotsHit = 9, Collectibles = 4, CollectiblesTotal = 4, Takedowns = 3, Neutralized = 2, Parries = 5, Seconds = 300f };
            Assert.AreEqual("S", ChapterStats.Grade(perfeito.Score()));
            var semPistas = new ChapterStats { CluesFound = 0, CluesTotal = 6, ShotsFired = 10, ShotsHit = 10, Seconds = 300f };
            Assert.Less(semPistas.Score(), 40f);
            var morreu = new ChapterStats { CluesFound = 6, CluesTotal = 6, Deaths = 5, Seconds = 300f };
            Assert.Less(morreu.Score(), new ChapterStats { CluesFound = 6, CluesTotal = 6, Seconds = 300f }.Score());
            Assert.AreEqual(1f, new ChapterStats().Accuracy, "sem tiros não é 0%");
        }

        [Test]
        public void Conquistas_ProgressoUmaVezESalva()
        {
            var b = new AchievementBook().Define("parry", "T", "D", 3).Define("um", "U", "D");
            int unlocked = 0;
            b.Unlocked += _ => unlocked++;
            b.Add("parry"); b.Add("parry");
            Assert.IsFalse(b.IsUnlocked("parry"));
            b.Add("parry"); b.Add("parry");
            Assert.IsTrue(b.IsUnlocked("parry"));
            Assert.AreEqual(1, unlocked);
            b.Add("inexistente");
            var c = new AchievementBook().Define("parry", "T", "D", 3).Define("um", "U", "D");
            c.Restore(b.Serialize());
            Assert.IsTrue(c.IsUnlocked("parry"));
            Assert.IsFalse(c.IsUnlocked("um"));
        }

        [Test]
        public void Bateria_GastaRecarregaEFalhaQuandoFraca()
        {
            var b = new Battery { DrainPerSecond = 0.1f, RechargePerSecond = 0.05f };
            b.Tick(true, 9f);
            Assert.IsTrue(b.Low);
            Assert.Less(b.Intensity(0.1f), 1f);
            b.Tick(true, 2f);
            Assert.IsTrue(b.Empty);
            Assert.AreEqual(0f, b.Intensity(0f));
            b.Tick(false, 10f);
            Assert.AreEqual(0.5f, b.Charge, 1e-4f);
            Assert.AreEqual(1f, b.Intensity(0f));
        }

        [Test]
        public void Regeneracao_SoAteOTopoDoBloco()
        {
            Assert.AreEqual(0.6f, SegmentRegen.Target(0.45f, 5), 1e-4f);
            Assert.AreEqual(0.6f, SegmentRegen.Target(0.6f, 5), 1e-4f, "no topo não sobe para o próximo");
            Assert.AreEqual(0f, SegmentRegen.Target(0f, 5));
            Assert.AreEqual(0.45f, SegmentRegen.Step(0.45f, 5, 1f, 6f, 0.1f, 1f), 1e-4f, "apanhou há pouco");
            Assert.AreEqual(0.55f, SegmentRegen.Step(0.45f, 5, 7f, 6f, 0.1f, 1f), 1e-4f);
            Assert.AreEqual(0.6f, SegmentRegen.Step(0.55f, 5, 7f, 6f, 0.1f, 1f), 1e-4f);
        }

        [Test]
        public void Pool_ReaproveitaERespeitaOLimite()
        {
            int created = 0;
            var pool = new ObjectPool<object>(() => { created++; return new object(); }, maxSize: 1);
            var a = pool.Get();
            var b = pool.Get();
            Assert.AreEqual(2, created);
            Assert.IsTrue(pool.Release(a));
            Assert.IsFalse(pool.Release(b), "cheio");
            Assert.AreSame(a, pool.Get());
            Assert.AreEqual(2, created);
        }

        [Test]
        public void Barramento_DesinscreverDurantePublicacaoNaoDuplica()
        {
            EventBus<PuzzleSolved>.Clear();
            var got = new List<string>();
            System.Action<PuzzleSolved> a = e => got.Add("a:" + e.Id);
            System.Action<PuzzleSolved> b = null;
            b = e => { got.Add("b:" + e.Id); EventBus<PuzzleSolved>.Unsubscribe(a); };
            EventBus<PuzzleSolved>.Subscribe(a);
            EventBus<PuzzleSolved>.Subscribe(b);
            EventBus<PuzzleSolved>.Publish(new PuzzleSolved { Id = "x" });
            EventBus<PuzzleSolved>.Clear();
            Assert.AreEqual(2, got.Count, "cada assinante recebe uma vez");
            CollectionAssert.AreEquivalent(new[] { "a:x", "b:x" }, got);
        }

        [Test]
        public void Barramento_EntregaETiraAssinante()
        {
            EventBus<PuzzleSolved>.Clear();
            var got = new List<string>();
            System.Action<PuzzleSolved> h = e => got.Add(e.Id);
            EventBus<PuzzleSolved>.Subscribe(h);
            EventBus<PuzzleSolved>.Subscribe(h);
            EventBus<PuzzleSolved>.Publish(new PuzzleSolved { Id = "x" });
            EventBus<PuzzleSolved>.Unsubscribe(h);
            EventBus<PuzzleSolved>.Publish(new PuzzleSolved { Id = "y" });
            Assert.AreEqual(new[] { "x" }, got.ToArray());
        }
    }
}
