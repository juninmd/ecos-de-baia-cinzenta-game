using System.Collections.Generic;
using Ecos.AI;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class AiRulesTests
    {
        private enum S { Patrulha, Alerta, Morto }

        [Test]
        public void Sequencia_ParaNoPrimeiroFracassoESeletorNoPrimeiroSucesso()
        {
            int ran = 0;
            var seq = new BtSequence(new BtAction(() => ran++), new BtCondition(() => false), new BtAction(() => ran += 10));
            Assert.AreEqual(BtStatus.Failure, seq.Tick(0.1f));
            Assert.AreEqual(1, ran);

            var sel = new BtSelector(new BtCondition(() => false), new BtAction(() => ran += 100), new BtAction(() => ran += 1000));
            Assert.AreEqual(BtStatus.Success, sel.Tick(0.1f));
            Assert.AreEqual(101, ran);
        }

        [Test]
        public void Espera_DevolveRunningAteOTempo_EContinuaDeOndeParou()
        {
            int after = 0;
            var seq = new BtSequence(new BtWait(1f), new BtAction(() => after++));
            Assert.AreEqual(BtStatus.Running, seq.Tick(0.6f));
            Assert.AreEqual(0, after);
            Assert.AreEqual(BtStatus.Success, seq.Tick(0.6f));
            Assert.AreEqual(1, after);
        }

        [Test]
        public void SeletorDePrioridade_InterrompeRamoBaixoQuandoOAltoAcorda()
        {
            bool viu = false;
            var patrulha = new BtWait(5f);
            var tree = new BtPrioritySelector(new BtCondition(() => viu), patrulha);
            Assert.AreEqual(BtStatus.Running, tree.Tick(1f));
            viu = true;
            Assert.AreEqual(BtStatus.Success, tree.Tick(1f));
            viu = false;
            // A espera foi reiniciada: precisa dos 5 s inteiros de novo.
            Assert.AreEqual(BtStatus.Running, tree.Tick(4.5f));
        }

        [Test]
        public void Decoradores_InverterRepetirCooldown()
        {
            Assert.AreEqual(BtStatus.Failure, new BtInverter(new BtCondition(() => true)).Tick(0f));
            int n = 0;
            var rep = new BtRepeat(new BtAction(() => n++), 3);
            Assert.AreEqual(BtStatus.Running, rep.Tick(0f));
            Assert.AreEqual(BtStatus.Running, rep.Tick(0f));
            Assert.AreEqual(BtStatus.Success, rep.Tick(0f));
            Assert.AreEqual(3, n);
            var cd = new BtCooldown(new BtCondition(() => true), 2f);
            Assert.AreEqual(BtStatus.Success, cd.Tick(0f));
            Assert.AreEqual(BtStatus.Failure, cd.Tick(1f));
            Assert.AreEqual(BtStatus.Failure, cd.Tick(1f));
            Assert.AreEqual(BtStatus.Success, cd.Tick(0.1f));
        }

        [Test]
        public void Paralelo_SucessoComQuantosPrecisar()
        {
            var p = new BtParallel(1, new BtWait(1f), new BtCondition(() => true));
            Assert.AreEqual(BtStatus.Success, p.Tick(0.1f));
            var q = new BtParallel(2, new BtCondition(() => false), new BtCondition(() => true));
            Assert.AreEqual(BtStatus.Failure, q.Tick(0.1f));
        }

        [Test]
        public void MaquinaDeEstados_TransicaoComCondicao_EDeQualquerEstado()
        {
            bool alerta = false, morto = false;
            var log = new List<string>();
            var fsm = new StateMachine<S>()
                .State(S.Patrulha, enter: () => log.Add("+patrulha"), exit: () => log.Add("-patrulha"))
                .State(S.Alerta, enter: () => log.Add("+alerta"))
                .Transition(S.Patrulha, S.Alerta, () => alerta)
                .AnyTransition(S.Morto, () => morto);
            fsm.Start(S.Patrulha);
            fsm.Tick(1f);
            Assert.AreEqual(S.Patrulha, fsm.Current);
            Assert.AreEqual(1f, fsm.TimeInState, 1e-4f);
            alerta = true;
            fsm.Tick(0.5f);
            Assert.AreEqual(S.Alerta, fsm.Current);
            Assert.AreEqual(S.Patrulha, fsm.Previous);
            morto = true;
            fsm.Tick(0.1f);
            Assert.AreEqual(S.Morto, fsm.Current);
            fsm.Tick(0.1f); // não reentra no mesmo estado
            Assert.AreEqual(new[] { "+patrulha", "-patrulha", "+alerta" }, log.ToArray());
        }

        [Test]
        public void QuadroNegro_HerdaDoPaiEAvisaObservador()
        {
            var squad = new Blackboard();
            var me = new Blackboard(squad);
            squad.Set("alvo", "Gabo");
            Assert.AreEqual("Gabo", me.Get<string>("alvo"));
            object seen = null;
            me.Observe("vida", v => seen = v);
            me.Set("vida", 30f);
            Assert.AreEqual(30f, seen);
            me.Unset("vida");
            Assert.IsNull(seen);
            Assert.IsFalse(me.Has("vida"));
        }

        [Test]
        public void Goap_AchaOPlanoMaisBarato()
        {
            var actions = new[]
            {
                new GoapAction("pegar arma", 1f).Gives("armado"),
                new GoapAction("recarregar", 1f).Needs("armado").Gives("carregado"),
                new GoapAction("atirar", 1f).Needs("carregado").Gives("gabo ferido"),
                new GoapAction("socar", 5f).Gives("gabo ferido"),
            };
            var world = new Dictionary<string, bool>();
            var goal = new Dictionary<string, bool> { ["gabo ferido"] = true };
            var plan = GoapPlanner.Plan(world, goal, actions);
            Assert.AreEqual(3, plan.Count);
            Assert.AreEqual("pegar arma", plan[0].Name);
            Assert.AreEqual("atirar", plan[2].Name);

            world["carregado"] = true;
            Assert.AreEqual("atirar", GoapPlanner.Plan(world, goal, actions)[0].Name);
            Assert.IsNull(GoapPlanner.Plan(world, new Dictionary<string, bool> { ["voar"] = true }, actions));
            Assert.AreEqual(0, GoapPlanner.Plan(new Dictionary<string, bool> { ["gabo ferido"] = true }, goal, actions).Count);
        }

        [Test]
        public void Utilidade_CurvasECompensacao()
        {
            Assert.AreEqual(0.25f, Consideration.Evaluate(CurveShape.Quadratic, 0.5f), 1e-4f);
            Assert.AreEqual(0.5f, Consideration.Evaluate(CurveShape.Logistic, 0.5f), 1e-4f);
            Assert.AreEqual(1f, Consideration.Evaluate(CurveShape.Step, 0.6f));
            float vida = 0.2f;
            var fugir = new UtilityOption("fugir").With(new Consideration { Input = () => vida, Invert = true });
            var atacar = new UtilityOption("atacar").With(new Consideration { Input = () => vida });
            var sel = new UtilitySelector { Inertia = 0f }.Add(fugir).Add(atacar);
            Assert.AreEqual("fugir", sel.Pick().Name);
            vida = 0.9f;
            Assert.AreEqual("atacar", sel.Pick().Name);
            // Três notas 0,9 não podem perder feio para uma nota 0,8 só.
            var tres = new UtilityOption("tres");
            for (int i = 0; i < 3; i++) tres.With(new Consideration { Input = () => 0.9f });
            Assert.Greater(tres.Score(), 0.8f);
        }

        [Test]
        public void Visao_ConeDistanciaLuzEPostura()
        {
            Assert.AreEqual(0f, PerceptionMath.Visibility(70f, 5f, 110f, 14f, 1f, false), "fora do cone");
            Assert.AreEqual(0f, PerceptionMath.Visibility(0f, 15f, 110f, 14f, 1f, false), "longe demais");
            float claro = PerceptionMath.Visibility(0f, 7f, 110f, 14f, 1f, false);
            float escuro = PerceptionMath.Visibility(0f, 7f, 110f, 14f, 0f, false);
            float agachado = PerceptionMath.Visibility(0f, 7f, 110f, 14f, 1f, true);
            float canto = PerceptionMath.Visibility(50f, 7f, 110f, 14f, 1f, false);
            Assert.Greater(claro, escuro);
            Assert.Greater(claro, agachado);
            Assert.Greater(claro, canto);
            Assert.Greater(PerceptionMath.Visibility(0f, 2f, 110f, 14f, 1f, false), claro, "perto vê mais");
        }

        [Test]
        public void Audicao_CaiComDistanciaEParede_EPassosAgachadoSaoBaixos()
        {
            Assert.AreEqual(0f, PerceptionMath.HeardLoudness(10f, 12f));
            float aberto = PerceptionMath.HeardLoudness(10f, 4f);
            Assert.Greater(aberto, PerceptionMath.HeardLoudness(10f, 4f, 1));
            Assert.AreEqual(0f, PerceptionMath.FootstepNoise(0.1f, false, false));
            Assert.Less(PerceptionMath.FootstepNoise(3f, true, false), PerceptionMath.FootstepNoise(3f, false, false));
            Assert.Greater(PerceptionMath.FootstepNoise(6f, false, true), PerceptionMath.FootstepNoise(6f, false, false));
        }

        [Test]
        public void Suspeita_EncheAlertaProcuraEDesiste()
        {
            var m = new AwarenessMeter { SearchSeconds = 2f };
            m.Tick(0.3f, 0f, 1f);
            Assert.AreEqual(Awareness.Suspicious, m.State);
            m.Tick(1f, 0f, 1f);
            Assert.AreEqual(Awareness.Alerted, m.State);
            m.Tick(0f, 0f, 0.1f); // perdeu de vista
            Assert.AreEqual(Awareness.Searching, m.State);
            m.Tick(0f, 0f, 1f);
            m.Tick(0f, 0f, 1.1f);
            Assert.AreEqual(Awareness.Unaware, m.State);
            m.StartSearch();
            Assert.AreEqual(Awareness.Searching, m.State);
            m.ForceAlert();
            Assert.AreEqual(Awareness.Alerted, m.State);
        }

        [Test]
        public void Patrulha_LoopVaiEVoltaEUmaVez()
        {
            var loop = new PatrolRoute(3, PatrolMode.Loop);
            Assert.AreEqual(new[] { 1, 2, 0, 1 }, new[] { loop.Advance(), loop.Advance(), loop.Advance(), loop.Advance() });
            var pp = new PatrolRoute(3, PatrolMode.PingPong);
            Assert.AreEqual(new[] { 1, 2, 1, 0, 1 }, new[] { pp.Advance(), pp.Advance(), pp.Advance(), pp.Advance(), pp.Advance() });
            var once = new PatrolRoute(2, PatrolMode.Once);
            once.Advance();
            once.Advance();
            Assert.IsTrue(once.Finished);
            Assert.AreEqual(1, once.Index);
        }

        [Test]
        public void Flanco_PerpendicularAoAlvo_EBuscaEmVolta()
        {
            var (x, z) = TacticsMath.FlankPoint(0f, 0f, 0f, 10f, 1, 3f); // inimigo olhando para +z
            Assert.AreEqual(3f, x, 1e-4f);
            Assert.AreEqual(10f, z, 1e-4f);
            var (lx, _) = TacticsMath.FlankPoint(0f, 0f, 0f, 10f, -1, 3f);
            Assert.AreEqual(-3f, lx, 1e-4f);
            Assert.AreEqual(-1, TacticsMath.PickFlankSide(2, 0));
            var pts = TacticsMath.SearchPoints(5f, 5f, 0f, 6, 4f);
            Assert.AreEqual(6, pts.Length);
            foreach (var p in pts)
            {
                float d = (float)System.Math.Sqrt((p.x - 5f) * (p.x - 5f) + (p.z - 5f) * (p.z - 5f));
                Assert.LessOrEqual(d, 4.001f);
                Assert.Greater(d, 1f);
            }
        }

        [Test]
        public void Moral_FogeERendeMasChefeNunca()
        {
            float baixa = MoraleMath.Morale(0.1f, 0, 3, true);
            float alta = MoraleMath.Morale(1f, 3, 0, false);
            Assert.Less(baixa, 0.25f);
            Assert.Greater(alta, 0.9f);
            Assert.IsTrue(MoraleMath.ShouldFlee(baixa, false));
            Assert.IsFalse(MoraleMath.ShouldFlee(baixa, true));
            Assert.IsTrue(MoraleMath.ShouldSurrender(baixa, true, 5f, false));
            Assert.IsFalse(MoraleMath.ShouldSurrender(baixa, false, 5f, false), "sem mira não rende");
            Assert.IsFalse(MoraleMath.ShouldSurrender(baixa, true, 20f, false), "longe não rende");
        }

        [Test]
        public void Esquadrao_PapeisEMemoriaComum()
        {
            var sq = new SquadTactics();
            object a = "a", b = "b", c = "c";
            sq.Join(a); sq.Join(b); sq.Join(c); sq.Join(a);
            Assert.AreEqual(3, sq.Members.Count);
            Assert.AreEqual(SquadRole.Assault, sq.RoleOf(a));
            Assert.AreEqual(SquadRole.Flanker, sq.RoleOf(b));
            Assert.AreEqual(SquadRole.Suppressor, sq.RoleOf(c));
            Assert.IsFalse(sq.Alerted);
            sq.ReportSighting(1f, 2f, 3f, 10f);
            Assert.IsTrue(sq.Alerted);
            Assert.IsTrue(sq.TryLastSeen(out float x, out _, out float z));
            Assert.AreEqual(1f, x);
            Assert.AreEqual(3f, z);
            sq.Leave(a);
            Assert.AreEqual(SquadRole.Assault, sq.RoleOf(b));
        }
    }
}
