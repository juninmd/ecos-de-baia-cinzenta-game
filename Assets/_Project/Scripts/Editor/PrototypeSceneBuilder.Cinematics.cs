using Ecos.Cinematics;
using UnityEngine;

namespace Ecos.Editor
{
    /// <summary>Roteiro de câmera das quatro cutscenes do capítulo.</summary>
    public static partial class PrototypeSceneBuilder
    {
        private static Cutscene NewCutscene(Transform parent, string id, string title)
        {
            var go = new GameObject($"Cutscene - {title}");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Cutscene>();
            c.id = id;
            return c;
        }

        private static CutsceneShot ShotOf(float duration, Vector3 camFrom, Vector3 camTo, Vector3 lookFrom, Vector3 lookTo,
            string speaker, string line, float fov = 40f)
        {
            return new CutsceneShot
            {
                duration = duration, camFrom = camFrom, camTo = camTo, lookFrom = lookFrom, lookTo = lookTo,
                fov = fov, speaker = speaker, line = line
            };
        }

        private static CutsceneShot WithActor(this CutsceneShot s, Transform actor, Vector3 from, Vector3 to)
        {
            s.actor = actor;
            s.moveActor = true;
            s.actorFrom = from;
            s.actorTo = to;
            return s;
        }

        private static CutsceneShot WithTrigger(this CutsceneShot s, Transform actor, string trigger)
        {
            s.actor = actor;
            s.actorTrigger = trigger;
            return s;
        }

        private static Cutscene IntroCutscene(Transform parent, Transform gabo)
        {
            var c = NewCutscene(parent, "cap01_chegada", "Chegada");
            c.fadeInFromBlack = true;
            var walk1 = new Vector3(0f, 1f, -5.5f);
            c.shots = new[]
            {
                ShotOf(6f, new Vector3(0f, 9f, -14f), new Vector3(0f, 6.5f, -11f), new Vector3(0f, 2f, 8f), new Vector3(0f, 1.5f, 3f),
                    "Gabo", "A chuva em Baía Cinzenta não lavava nada. Só empurrava a sujeira de um lado para o outro.", 45f)
                    .WithActor(gabo, GaboStart, walk1),
                ShotOf(4.5f, new Vector3(-1.3f, 1.9f, -8f), new Vector3(-1.1f, 1.8f, -5.2f), new Vector3(1.6f, 1.4f, 2.2f), new Vector3(1.6f, 1.5f, 2.2f),
                    "Oficial Silva", "Você demorou, inspetor.")
                    .WithActor(gabo, walk1, GaboAfterIntro),
                ShotOf(5.5f, new Vector3(0.9f, 1.6f, -0.4f), new Vector3(1f, 1.65f, 0.1f), SilvaPos + new Vector3(0f, 1.5f, 0f), SilvaPos + new Vector3(0f, 1.55f, 0f),
                    "Gabo", "Pare aí. Fotografe a sola da sua bota. A chuva já levou metade do chão; não vamos inventar a outra metade.", 35f),
                ShotOf(5f, BodyPos + new Vector3(-1.8f, 0.7f, -2.2f), BodyPos + new Vector3(-1.3f, 0.55f, -1.6f), BodyPos + new Vector3(0f, 0.4f, 0f), BodyPos + new Vector3(0.1f, 0.35f, 0f),
                    "Oficial Silva", "Não achei tiro nem facada, senhor. Mas... olhe o rosto.", 35f),
                ShotOf(6f, GaboAfterIntro + new Vector3(0.5f, 0.75f, 1.8f), GaboAfterIntro + new Vector3(0.35f, 0.7f, 1.4f), GaboAfterIntro + new Vector3(0f, 0.65f, 0f), GaboAfterIntro + new Vector3(0f, 0.65f, 0f),
                    "Diretor Dantas (comunicador)", "Certifique-se de que tenha um culpado, e rápido. Você tem 24 horas antes que eu repasse o caso para a Divisão de IA.", 38f),
                ShotOf(4.5f, GaboAfterIntro + new Vector3(-0.6f, 1.2f, -2f), GaboAfterIntro + new Vector3(-0.4f, 1f, -1.2f), BodyPos + new Vector3(0f, 0.5f, 0f), BodyPos + new Vector3(0f, 0.5f, 0f),
                    "Gabo", "Vinte e quatro horas. O exame mais simples leva dois dias.", 45f),
            };
            return c;
        }

        private static Cutscene AmbushCutscene(Transform parent, Transform gabo)
        {
            var c = NewCutscene(parent, "cap01_emboscada", "Emboscada");
            var spotFrom = new Vector3(1.6f, 1f, 8.4f);
            var spot = new Vector3(1.2f, 1f, 9.4f);
            var camWall = new Vector3(9.95f, 2.7f, 9.2f); // a câmera de verdade, na parede
            c.shots = new[]
            {
                ShotOf(4.5f, new Vector3(5f, 2.4f, 7.6f), new Vector3(5.4f, 2.7f, 8.4f), camWall, camWall,
                    "Gabo", "A câmera da parede girou. Se alguém assistia, agora sabe exatamente quando a polícia apagou a tela.", 35f)
                    .WithActor(gabo, spotFrom, spot),
                ShotOf(5f, new Vector3(0f, 1.6f, 10.6f), new Vector3(0f, 1.8f, 11.2f), new Vector3(0f, 1.4f, 20f), new Vector3(0f, 1.4f, 19f),
                    "Capanga", "Larga o que tirou do garoto, tira. Ninguém precisa saber o que tinha nos olhos dele.", 42f),
                ShotOf(4f, spot + new Vector3(0.7f, 0.7f, 2f), spot + new Vector3(0.5f, 0.65f, 1.5f), spot + new Vector3(0f, 0.6f, 0f), spot + new Vector3(0f, 0.6f, 0f),
                    "Gabo", "Silva, para trás da viatura. Isto aqui é comigo.", 38f),
            };
            return c;
        }

        private static Cutscene BossCutscene(Transform parent, Transform gabo, Transform boss)
        {
            var c = NewCutscene(parent, "cap01_vigia", "O Vigia");
            var g0 = new Vector3(0f, 1f, 30.5f);
            var g1 = new Vector3(0f, 1f, 32.5f);
            var head = BossPos + new Vector3(0f, 0.85f, 0f);
            c.shots = new[]
            {
                ShotOf(4.5f, new Vector3(0f, 3f, 28.7f), new Vector3(0f, 2.6f, 29.6f), BossPos + Vector3.up * 0.5f, BossPos + Vector3.up * 0.7f,
                    "Gabo", "O sinal termina aqui. Num galpão sem nome, debaixo de um neon que ninguém paga.", 45f)
                    .WithActor(gabo, g0, g1),
                ShotOf(4.5f, BossPos + new Vector3(1.4f, -0.3f, -3.6f), BossPos + new Vector3(0.9f, -0.2f, -2.9f), head, head,
                    "O Vigia das Lentes", "Você desligou a tela, inspetor. Que falta de educação com a plateia.", 40f)
                    .WithTrigger(boss, "Telegraph"),
                ShotOf(4f, head + new Vector3(0.35f, 0.05f, -1.4f), head + new Vector3(0.25f, 0.05f, -1.05f), head, head,
                    "O Vigia das Lentes", "Eu vejo tudo o que as lentes veem. E elas viram você chegar.", 30f),
                ShotOf(3.5f, g1 + new Vector3(-1.1f, 0.8f, 1.6f), g1 + new Vector3(-0.9f, 0.75f, 1.2f), g1 + new Vector3(0f, 0.6f, 0f), g1 + new Vector3(0f, 0.6f, 0f),
                    "Gabo", "Então elas vão ver você cair.", 38f),
            };
            return c;
        }

        private static Cutscene EndingCutscene(Transform parent, Transform gabo)
        {
            var c = NewCutscene(parent, "cap01_pendrive", "Pendrive");
            c.fadeOutToBlack = true;
            var phone = PayphonePos + new Vector3(0f, 1.2f, 0f);
            var g0 = PayphonePos + new Vector3(2.6f, 1f, 0.4f);
            var g1 = PayphonePos + new Vector3(1.2f, 1f, 0.2f);
            c.shots = new[]
            {
                ShotOf(5f, PayphonePos + new Vector3(2.2f, 1.6f, -1.8f), PayphonePos + new Vector3(1.6f, 1.4f, -1.1f), phone, phone,
                    "Gabo", "Um pendrive. Esquecido na cabine, como se alguém quisesse que eu o achasse.", 38f)
                    .WithActor(gabo, g0, g1),
                ShotOf(4.5f, PayphonePos + new Vector3(0.4f, 1.7f, -0.9f), PayphonePos + new Vector3(0.45f, 1.65f, -0.6f), g1 + new Vector3(0f, 0.6f, 0f), g1 + new Vector3(0f, 0.6f, 0f),
                    "???", "Olá, Gabriel. Eu estava esperando você.", 35f),
                ShotOf(6f, PayphonePos + new Vector3(3.5f, 2f, -4f), new Vector3(0f, 3.4f, 33f), g1, g1,
                    "Aria", "Meu nome é Aria. E o homem da sua fotografia... ainda não terminou de olhar para você.", 45f),
                ShotOf(3.5f, new Vector3(0f, 2.6f, 21f), new Vector3(0f, 6.5f, 13f), new Vector3(0f, 3.8f, 28f), new Vector3(0f, 6f, 30f),
                    "", "ECOS DE BAÍA CINZENTA  ·  CAPÍTULO 1 — OLHOS DE VIDRO", 50f),
            };
            return c;
        }
    }
}
