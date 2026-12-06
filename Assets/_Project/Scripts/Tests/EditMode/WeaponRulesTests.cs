using Ecos.Weapons;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class WeaponRulesTests
    {
        // ---------- Modo de tiro ----------

        [Test]
        public void ModoDeTiro_GiraSoEntreOsPermitidos()
        {
            var flags = FireModeFlags.Semi | FireModeFlags.Auto;
            Assert.AreEqual(FireMode.Auto, FireModeMath.Next(FireMode.Semi, flags));
            Assert.AreEqual(FireMode.Semi, FireModeMath.Next(FireMode.Auto, flags), "pula a rajada");
            Assert.AreEqual(FireMode.Semi, FireModeMath.Next(FireMode.Semi, FireModeFlags.Semi), "só um modo: fica");
            Assert.AreEqual(FireMode.Burst, FireModeMath.Default(FireModeFlags.Burst | FireModeFlags.Auto));
            Assert.AreEqual(FireMode.Semi, FireModeMath.Default(FireModeFlags.None));
        }

        [Test]
        public void Rajada_TerminaSozinhaDepoisDoClique()
        {
            int left = FireModeMath.AfterShot(FireMode.Burst, 0, 3);
            Assert.AreEqual(2, left);
            Assert.IsTrue(FireModeMath.WantsShot(FireMode.Burst, false, false, left), "continua sem segurar");
            left = FireModeMath.AfterShot(FireMode.Burst, left, 3);
            left = FireModeMath.AfterShot(FireMode.Burst, left, 3);
            Assert.AreEqual(0, left);
            Assert.IsFalse(FireModeMath.WantsShot(FireMode.Burst, false, true, left), "segurar não emenda outra rajada");
        }

        [Test]
        public void Gatilho_SemiPedeCliqueAutoPedeSegurar()
        {
            Assert.IsFalse(FireModeMath.WantsShot(FireMode.Semi, false, true, 0));
            Assert.IsTrue(FireModeMath.WantsShot(FireMode.Semi, true, true, 0));
            Assert.IsTrue(FireModeMath.WantsShot(FireMode.Auto, false, true, 0));
            Assert.AreEqual(0, FireModeMath.AfterShot(FireMode.Auto, 0, 3));
        }

        // ---------- Recuo ----------

        [Test]
        public void Recuo_PadraoFixoSobeEDepoisAcalma()
        {
            var first = RecoilMath.PatternKick(0, 2f, 1f);
            var sixth = RecoilMath.PatternKick(5, 2f, 1f);
            var tenth = RecoilMath.PatternKick(9, 2f, 1f);
            Assert.AreEqual(2f, first.pitch, 1e-4f);
            Assert.Greater(sixth.pitch, first.pitch, "sobe mais até o 6º tiro");
            Assert.Less(tenth.pitch, first.pitch, "depois estabiliza");
            Assert.AreEqual(RecoilMath.PatternKick(7, 2f, 1f), RecoilMath.PatternKick(7, 2f, 1f), "mesma sequência sempre");
            Assert.Less(System.Math.Abs(first.yaw), 0.3f, "primeiros tiros quase sem lado");
        }

        [Test]
        public void Recuo_ContadorZeraDepoisDePausa_ECameraDevolveSemPassar()
        {
            Assert.AreEqual(4, RecoilMath.NextShotIndex(3, 0.1f, 0.4f));
            Assert.AreEqual(0, RecoilMath.NextShotIndex(3, 0.5f, 0.4f));
            Assert.AreEqual(0.5f, RecoilMath.RecoverStep(0.5f, 10f, 1f), 1e-5f, "não devolve mais que a dívida");
            Assert.AreEqual(0.1f, RecoilMath.RecoverStep(2f, 10f, 0.01f), 1e-5f);
            Assert.AreEqual(-0.1f, RecoilMath.RecoverStep(-2f, 10f, 0.01f), 1e-5f);
            Assert.AreEqual(1.1f, RecoilMath.Recoverable(2f, 0.55f), 1e-5f);
        }

        // ---------- Dispersão ----------

        [Test]
        public void Dispersao_CorpoMudaOCone()
        {
            var parado = new ShooterState { SinceLastShot = 0.1f };
            var correndo = new ShooterState { Speed01 = 1f, SinceLastShot = 0.1f };
            var pulando = new ShooterState { Airborne = true, SinceLastShot = 0.1f };
            var mergulho = new ShooterState { Airborne = true, Diving = true, SinceLastShot = 0.1f };
            var agachado = new ShooterState { Crouched = true, SinceLastShot = 0.1f };
            float b = SpreadMath.Effective(1f, 0f, parado, false);
            Assert.Greater(SpreadMath.Effective(1f, 0f, correndo, false), b);
            Assert.Greater(SpreadMath.Effective(1f, 0f, pulando, false), SpreadMath.Effective(1f, 0f, correndo, false));
            Assert.Less(SpreadMath.Effective(1f, 0f, mergulho, false), b, "mergulho do Max Payne é preciso");
            Assert.Less(SpreadMath.Effective(1f, 0f, agachado, false), b);
        }

        [Test]
        public void Dispersao_PrimeiroTiroParadoSaiNoCentro()
        {
            var descansado = new ShooterState { SinceLastShot = 1f };
            var andando = new ShooterState { SinceLastShot = 1f, Speed01 = 0.8f };
            Assert.AreEqual(0.2f, SpreadMath.Effective(1f, 0f, descansado, true), 1e-5f);
            Assert.AreEqual(1f, SpreadMath.Effective(1f, 0f, descansado, false), 1e-5f);
            Assert.Greater(SpreadMath.Effective(1f, 0f, andando, true), 1f, "andando não ganha o bônus");
        }

        // ---------- Zonas e penetração ----------

        [Test]
        public void ZonaDoCorpo_PelaAltura()
        {
            Assert.AreEqual(HitZone.Head, HitZoneMath.Classify(HitZoneMath.NormalizedHeight(1.7f, 0f, 1.8f)));
            Assert.AreEqual(HitZone.Torso, HitZoneMath.Classify(HitZoneMath.NormalizedHeight(1.2f, 0f, 1.8f)));
            Assert.AreEqual(HitZone.Legs, HitZoneMath.Classify(HitZoneMath.NormalizedHeight(0.4f, 0f, 1.8f)));
            Assert.AreEqual(3f, HitZoneMath.Multiplier(HitZone.Head, 3f));
            Assert.AreEqual(1f, HitZoneMath.Multiplier(HitZone.Head, 0.5f), "cabeça nunca vale menos que o tronco");
            Assert.AreEqual(0.7f, HitZoneMath.Multiplier(HitZone.Legs, 3f), 1e-5f);
            Assert.AreEqual(0.5f, HitZoneMath.NormalizedHeight(1f, 0f, 0f), "altura inválida cai no tronco");
        }

        [Test]
        public void Penetracao_ParedeFinaPassaGrossaSegura()
        {
            Assert.AreEqual(0.5f, PenetrationMath.DamageAfter(1f, 0.1f, 0.2f, 1f), 1e-5f);
            Assert.AreEqual(0f, PenetrationMath.DamageAfter(1f, 0.1f, 0.2f, 4f), "concreto segura");
            Assert.AreEqual(0f, PenetrationMath.DamageAfter(1f, 0.05f, 0f, 1f), "sem poder não fura");
            Assert.AreEqual(4f, PenetrationMath.SurfaceFactor("Concrete015"));
            Assert.AreEqual(2f, PenetrationMath.SurfaceFactor("CorrugatedSteel005"));
            Assert.AreEqual(0.3f, PenetrationMath.SurfaceFactor("Vidro da janela"), 1e-5f);
            Assert.AreEqual(1f, PenetrationMath.SurfaceFactor("wooden_crate_01"));
        }

        // ---------- Munição e recarga ----------

        [Test]
        public void Municao_MesmoCalibreDivideAReserva()
        {
            var ledger = new AmmoLedger();
            string pistola = AmmoLedger.Key(".45", 0), smg = AmmoLedger.Key(" .45 ", 2), escopeta = AmmoLedger.Key("", 1);
            Assert.AreEqual(pistola, smg);
            ledger.Add(pistola, 60);
            ledger.Add(smg, 90);
            ledger.Add(escopeta, 18);
            Assert.AreEqual(150, ledger.Get(pistola));
            Assert.AreEqual(18, ledger.Get(escopeta));
            Assert.AreEqual(150, ledger.Take(smg, 200), "não tira mais do que tem");
            Assert.AreEqual(0, ledger.Get(pistola));
            Assert.AreEqual(0, ledger.Add(escopeta, -5));
        }

        [Test]
        public void Recarga_BalaNaAgulhaSoNaTatica()
        {
            Assert.AreEqual((13, 11), ReloadMath.Fill(2, 12, true, 99), "tática: pente + 1");
            Assert.AreEqual((12, 12), ReloadMath.Fill(0, 12, true, 99), "a seco: só o pente");
            Assert.AreEqual((5, 3), ReloadMath.Fill(2, 12, false, 3), "reserva curta");
            Assert.AreEqual(13, ReloadMath.Capacity(12, true));
            Assert.AreEqual(1.5f, ReloadMath.Duration(1f, 0, 1.5f), 1e-5f);
            Assert.AreEqual(1f, ReloadMath.Duration(1f, 3, 1.5f), 1e-5f);
        }

        [Test]
        public void Recarga_CartuchoACartuchoEInterrompivel()
        {
            var r = new ShellReload();
            Assert.IsTrue(r.Start(2, 6, 10, 0.5f, 0.2f));
            Assert.AreEqual(4, r.Remaining);
            Assert.AreEqual(0, r.Tick(0.6f), "primeiro cartucho só depois do atraso + 1 cartucho");
            Assert.AreEqual(1, r.Tick(0.15f));
            Assert.AreEqual(2, r.Tick(1.0f));
            r.Interrupt();
            Assert.IsFalse(r.Active);
            Assert.AreEqual(0, r.Tick(5f));
            Assert.IsFalse(new ShellReload().Start(6, 6, 10, 0.5f, 0f), "cheia não recarrega");
            Assert.IsFalse(new ShellReload().Start(2, 6, 0, 0.5f, 0f), "sem reserva não recarrega");
        }

        // ---------- Desgaste ----------

        [Test]
        public void Emperra_MaisQuandoGasta()
        {
            Assert.AreEqual(0.01f, JamMath.Chance(0.01f, 1f), 1e-6f);
            Assert.AreEqual(0.04f, JamMath.Chance(0.01f, 0f), 1e-6f);
            Assert.IsFalse(JamMath.Jams(0f, 0f, 0f), "arma sem chance nunca emperra");
            Assert.IsTrue(JamMath.Jams(0.01f, 0f, 0.03f));
            Assert.IsFalse(JamMath.Jams(0.01f, 1f, 0.03f));
            Assert.AreEqual(0.9f, JamMath.Wear(1f, 0.1f), 1e-5f);
            Assert.AreEqual(0f, JamMath.Wear(0.05f, 0.1f));
        }

        [Test]
        public void ArmaBranca_QuebraComOUso()
        {
            Assert.AreEqual(3, DurabilityMath.AfterHit(5, 10, true), "golpe forte gasta 2");
            Assert.AreEqual(4, DurabilityMath.AfterHit(5, 10, false));
            Assert.IsTrue(DurabilityMath.Broken(DurabilityMath.AfterHit(1, 1, false), 1), "garrafa quebra no 1º");
            Assert.IsFalse(DurabilityMath.Broken(0, 0), "faca não quebra");
            Assert.AreEqual(7, DurabilityMath.AfterHit(7, 0, true));
            Assert.AreEqual(0.5f, DurabilityMath.Fraction(5, 10), 1e-5f);
            Assert.AreEqual(1f, DurabilityMath.Fraction(0, 0));
        }

        [Test]
        public void Balanco_ParadoSoRespiraECoiceVolta()
        {
            var (x, _) = SwayMath.Bob(1.234f, 0f, 0.01f);
            Assert.AreEqual(0f, x, 1e-6f, "parado não balança de lado");
            var (wx, _) = SwayMath.Bob(1.234f, 1f, 0.01f);
            Assert.LessOrEqual(System.Math.Abs(wx), 0.01f + 1e-6f);
            Assert.Less(SwayMath.KickDecay(1f, 18f, 0.1f), 0.2f);
        }
    }
}
