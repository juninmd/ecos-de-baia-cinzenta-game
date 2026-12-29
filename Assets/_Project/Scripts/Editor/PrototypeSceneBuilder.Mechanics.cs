using System.IO;
using Ecos.AI;
using Ecos.Combat;
using Ecos.Gameplay;
using Ecos.Investigation;
using UnityEditor;
using UnityEngine;

namespace Ecos.Editor
{
    /// <summary>
    /// Mecânicas abertas (lista em docs/MECANICAS.md) espalhadas pelo Capítulo 1: componentes no Gabo,
    /// nos capangas e uma vitrine opcional de investigação, furtividade e quebra-cabeças que não
    /// bloqueia o roteiro (o capítulo continua jogável sem tocar em nada daqui).
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        /// <summary>Componentes das mecânicas novas no Gabo.</summary>
        private static void AddPlayerMechanics(GameObject player)
        {
            player.AddComponent<PlayerStamina>();
            player.AddComponent<SegmentedRegen>();
            player.AddComponent<PerfectParry>();
            player.AddComponent<PlayerInventory>();
            player.AddComponent<ObjectCarrier>();
            player.AddComponent<Flashlight>();
            player.AddComponent<DetectiveVision>();
            player.AddComponent<PlayerNoise>();
            player.AddComponent<PlayerGunNoise>();
        }

        /// <summary>Componentes das mecânicas novas em todo capanga/chefe.</summary>
        private static void AddEnemyMechanics(GameObject enemy, bool boss)
        {
            enemy.AddComponent<EnemyPoise>();
            enemy.AddComponent<TakedownTarget>();
            if (!boss) enemy.AddComponent<EnemyMorale>();
        }

        /// <summary>Sistemas de cena das mecânicas novas (vão no objeto _Sistemas).</summary>
        private static void AddMechanicSystems(GameObject systems)
        {
            systems.AddComponent<Journal>();
            systems.AddComponent<InnerMonologue>();
            systems.AddComponent<ChapterStatsTracker>();
            systems.AddComponent<AchievementTracker>();
            systems.AddComponent<AdaptiveDifficultyDirector>();
            systems.AddComponent<GameplayHud>();
            systems.AddComponent<DeductionBoardScreen>().Configure(new[]
            {
                new DeductionBoardScreen.Link { id = "olhos_transmitem", clueA = "corpo_lentes", clueB = "transmissor_nuca",
                    conclusion = "As lentes não são enfeite: transmitem. Alguém assistiu ao crime pelos olhos da vítima." },
                new DeductionBoardScreen.Link { id = "corpo_trazido", clueA = "sangue_selante", clueB = "pegadas_bota",
                    conclusion = "Pouco sangue e selante na pele: o corpo foi preparado em outro lugar e trazido pelo beco." },
                new DeductionBoardScreen.Link { id = "passado", clueA = "isqueiro_gravado", clueB = "foto_parque",
                    conclusion = "O isqueiro e a foto apontam para o mesmo lugar: o parque. O caso fala do passado do Gabo." },
            });
        }

        /// <summary>Vitrine: itens, portas, fechaduras, quebra-cabeça, pistas extras, furtividade e física.</summary>
        private static void BuildMechanicsShowcase(GameObject player)
        {
            var root = new GameObject("_Mecânicas").transform;
            var metal = Mat("Metal pintado", new Color(0.22f, 0.25f, 0.27f), 0.45f);
            var wood = Mat("Madeira escura", new Color(0.24f, 0.17f, 0.11f), 0.2f);
            var paper = Mat("Papel velho", new Color(0.85f, 0.82f, 0.72f), 0.05f);
            var red = Mat("Vermelho de barril", new Color(0.55f, 0.08f, 0.06f), 0.4f);

            // --- Monólogo interno (voz do Gabo) ---
            Monologue(root, "mono_chuva", "Baía Cinzenta. A chuva lava tudo, menos o que interessa.", new Vector3(0f, 1f, -7f), new Vector3(8f, 3f, 2f));
            Monologue(root, "mono_barreira", "Rastro de bota molhada. Alguém veio do beco... ou voltou para ele.", new Vector3(0f, 1f, 10.5f), new Vector3(14f, 3f, 1.5f));
            Monologue(root, "mono_galpao", "Galpão 7. Lugar perfeito para quem gosta de plateia.", new Vector3(0f, 1f, 26.5f), new Vector3(10f, 3f, 1.5f));

            // --- Leitura e colecionáveis ---
            Note(root, "jornal", "Jornal molhado",
                "BAÍA CINZENTA — Terceiro corpo em dois meses. A polícia nega ligação entre os casos. " +
                "Moradores da Vila da Ferrugem falam de \"luzes vermelhas\" nos telhados à noite.",
                new Vector3(-8.9f, 0.16f, -6.2f), paper);
            Clipping(root, "recorte_01", "Recorte: 'O caso do parque'", new Vector3(-9.4f, 0.55f, 3.5f), paper);
            Clipping(root, "recorte_02", "Recorte: 'Detetive desaparece'", new Vector3(9.3f, 0.55f, 11.2f), paper);
            Clipping(root, "recorte_03", "Recorte: 'Lentes roubadas'", new Vector3(9.4f, 3.0f, 43.4f), paper); // na passarela

            // --- Guarita: porta com chave (a chave está na mala da viatura) ---
            var booth = new GameObject("Guarita").transform;
            booth.SetParent(root, false);
            booth.position = new Vector3(9.5f, 0f, -7.4f);
            Box(booth, "Parede fundo", new Vector3(1.1f, 1.3f, 0f), new Vector3(0.12f, 2.6f, 2.6f), metal);
            Box(booth, "Parede N", new Vector3(0f, 1.3f, 1.25f), new Vector3(2.3f, 2.6f, 0.12f), metal);
            Box(booth, "Parede S", new Vector3(0f, 1.3f, -1.25f), new Vector3(2.3f, 2.6f, 0.12f), metal);
            Box(booth, "Teto", new Vector3(0f, 2.65f, 0f), new Vector3(2.4f, 0.1f, 2.7f), metal);
            Box(booth, "Frente N", new Vector3(-1.1f, 1.3f, 0.85f), new Vector3(0.12f, 2.6f, 0.8f), metal);
            Box(booth, "Frente S", new Vector3(-1.1f, 1.3f, -0.85f), new Vector3(0.12f, 2.6f, 0.8f), metal);
            var boothDoor = DoorAt(booth, "Porta da guarita", new Vector3(-1.1f, 0f, -0.45f), new Vector3(0.08f, 2.2f, 0.9f), wood,
                Door.LockKind.Key, "chave_guarita", -100f);
            Note(booth, "ficha", "Ficha de plantão",
                "Plantão noturno — Guarita da Vila.\n\n03h10: sinal da câmera do galpão caiu de novo.\n" +
                "03h40: um homem de casaco comprido pediu fogo. Isqueiro com um parque gravado.\n\n" +
                "Caixa de força do beco: 0713 (não esquecer de novo!).",
                booth.position + new Vector3(0.6f, 1.0f, 0.6f), paper);
            var lamp = PointLight("Luz da guarita", booth.position + new Vector3(0f, 2.3f, 0f), new Color(1f, 0.85f, 0.6f), 1.2f, 4f);
            lamp.transform.SetParent(booth, true);
            Loot(root, "Mala da viatura", new Vector3(-6.3f, 0.55f, -1.5f), metal,
                new[] { "chave_guarita", "grampo", "bateria" }, new[] { "Chave da guarita", "Grampo", "Pilha" }, new[] { 1, 2, 1 });

            // --- Pistas extras (análise demorada, exame do objeto, trilha de pegadas) ---
            var blood = Spot(root, "Mancha de sangue", BodyPos + new Vector3(0.9f, 0f, 1.2f));
            Visual(blood.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.7f, 0.01f, 0.5f), Mat("Sangue seco", new Color(0.18f, 0.02f, 0.02f), 0.6f));
            blood.AddComponent<AnalyzeSpot>().Configure(EnsureClueData("sangue_selante", "Pouco sangue, muito selante",
                "Quase não há sangue no chão para o tamanho dos cortes. Por cima, a mesma película de selante da pele. Ele não morreu aqui."), "Analisar", 2.5f);

            var lighter = Spot(root, "Isqueiro", BodyPos + new Vector3(-0.8f, 0f, -0.4f));
            Visual(lighter.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.05f, 0.08f, 0.02f), metal);
            lighter.AddComponent<InspectableObject>().Configure(EnsureClueData("isqueiro_gravado", "Isqueiro gravado",
                "No verso, gravado à mão: um carrossel e a palavra PARQUE. O mesmo parque da fotografia."), "Isqueiro", Vector3.back);

            var trail = new GameObject("Trilha de pegadas").transform;
            trail.SetParent(root, false);
            var mud = Mat("Barro", new Color(0.12f, 0.09f, 0.06f), 0.7f);
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = Vector3.Lerp(BodyPos + new Vector3(0.6f, 0.015f, 1.6f), new Vector3(3.6f, 0.015f, 13.6f), i / 8f)
                            + new Vector3(i % 2 == 0 ? 0.15f : -0.15f, 0f, 0f);
                var fp = Box(trail, $"Pegada {i}", p, new Vector3(0.12f, 0.005f, 0.28f), mud);
                Object.DestroyImmediate(fp.GetComponent<Collider>());
                fp.AddComponent<Footprint>();
            }
            var trailEnd = Spot(root, "Fim da trilha", new Vector3(3.6f, 0f, 13.8f));
            trailEnd.AddComponent<AnalyzeSpot>().Configure(EnsureClueData("pegadas_bota", "Pegadas de bota",
                "Bota pesada, passo arrastado: alguém carregava peso. A trilha vai da cena do crime até o beco."), "Examinar pegadas", 1.5f);
            var trailZone = new GameObject("Objetivo - rastro");
            trailZone.transform.SetParent(root, false);
            trailZone.transform.position = new Vector3(0f, 1f, 15f);
            Trigger(trailZone, new Vector3(16f, 3f, 2f));
            trailZone.AddComponent<ObjectiveTrigger>().Configure("seguir_rastro");
            var wareZone = new GameObject("Objetivo - galpão");
            wareZone.transform.SetParent(root, false);
            wareZone.transform.position = new Vector3(0f, 1.5f, 29.5f);
            Trigger(wareZone, new Vector3(6f, 3f, 1.5f));
            wareZone.AddComponent<ObjectiveTrigger>().Configure("galpao");

            // --- Testemunha para interrogar ---
            var witness = CreateNpc("Tonho (morador de rua)", new Vector3(-9.2f, 0f, 9.4f), 120f, new Color(0.33f, 0.28f, 0.2f), null);
            var wbox = witness.AddComponent<CapsuleCollider>();
            wbox.isTrigger = true;
            wbox.center = new Vector3(0f, 1f, 0f);
            wbox.height = 2f;
            wbox.radius = 0.6f;
            witness.AddComponent<InterrogationSession>().Configure("Tonho", new[]
            {
                new InterrogationSession.Line { text = "Tô aqui faz uma semana. Ninguém mexe comigo, eu não mexo com ninguém." },
                new InterrogationSession.Line { text = "Não vi ninguém carregar nada pro beco. Tava dormindo.", lie = true, disprovedBy = "pegadas_bota" },
                new InterrogationSession.Line { text = "Isqueiro? Nunca vi isqueiro nenhum.", lie = true, disprovedBy = "isqueiro_gravado" },
            }, "Tá bom... O isqueiro caiu do bolso dele. Um sujeito de casaco comprido arrastou alguma coisa pro beco. " +
               "Quando virou, tinha duas luzes vermelhas no lugar dos olhos.");

            // --- Beco: arrombar, alavancas, teclado, arremessáveis, barris, destrutíveis ---
            var cabinet = new GameObject("Armário de ferramentas").transform;
            cabinet.SetParent(root, false);
            cabinet.position = new Vector3(-9.7f, 0f, 17.4f);
            Hollow(Box(cabinet, "Corpo", new Vector3(-0.25f, 0.9f, 0f), new Vector3(0.5f, 1.8f, 1.0f), metal));
            DoorAt(cabinet, "Porta do armário", new Vector3(0.02f, 0f, -0.5f), new Vector3(0.04f, 1.8f, 1.0f), metal,
                Door.LockKind.Lockpick, "", 100f, sweetSpot: 132f);
            SpawnPickup(root, "bateria", "Pilha", new Vector3(-9.85f, 0.7f, 17.4f), metal);
            for (int i = 0; i < 2; i++) SpawnThrowable(root, "Tijolo", new Vector3(-9.6f, 0.2f, 16.4f - i * 0.4f), wood, 3, 10f, 2.2f, PrimitiveType.Cube, new Vector3(0.22f, 0.07f, 0.1f));

            var levers = new LeverSwitch[3];
            var electrical = new GameObject("Armário elétrico").transform;
            electrical.SetParent(root, false);
            electrical.position = new Vector3(9.95f, 0f, 16.6f);
            Hollow(Box(electrical, "Corpo", new Vector3(0.2f, 0.9f, 0f), new Vector3(0.4f, 1.8f, 1.0f), metal));
            var elecDoor = DoorAt(electrical, "Porta do armário elétrico", new Vector3(-0.02f, 0f, 0.5f), new Vector3(0.04f, 1.8f, 1.0f), metal,
                Door.LockKind.Remote, "", 100f);
            Clipping(root, "recorte_04", "Recorte: 'A lente que via demais'", new Vector3(10.0f, 0.9f, 16.6f), paper);
            var puzzle = new GameObject("Quebra-cabeça das alavancas").AddComponent<LeverPuzzle>();
            puzzle.transform.SetParent(root, false);
            for (int i = 0; i < 3; i++)
            {
                var lv = new GameObject($"Alavanca {i + 1}");
                lv.transform.SetParent(root, false);
                lv.transform.position = new Vector3(10.05f, 1.2f, 18.6f + i * 1.0f);
                Box(lv.transform, "Base", Vector3.zero, new Vector3(0.08f, 0.3f, 0.2f), metal);
                var handle = Box(lv.transform, "Cabo", new Vector3(-0.12f, 0f, 0f), new Vector3(0.05f, 0.35f, 0.05f), red).transform;
                var l = PointLight("Luz", lv.transform.position + new Vector3(-0.15f, 0.3f, 0f), Color.red, 0.6f, 1.2f);
                l.transform.SetParent(lv.transform, true);
                Trigger(lv, new Vector3(0.6f, 0.8f, 0.6f));
                levers[i] = lv.AddComponent<LeverSwitch>();
                levers[i].Configure(puzzle, i, handle);
            }
            puzzle.Configure("alavancas_beco", levers, new[] { false, true, false }, elecDoor.GetComponent<Door>());

            var powerBox = new GameObject("Caixa de força (teclado)").transform;
            powerBox.SetParent(root, false);
            powerBox.position = new Vector3(-10.0f, 0f, 24.6f);
            Hollow(Box(powerBox, "Caixa", new Vector3(0f, 1.2f, 0f), new Vector3(0.3f, 0.7f, 0.6f), metal));
            var boxDoor = DoorAt(powerBox, "Tampa", new Vector3(0.16f, 0.85f, -0.3f), new Vector3(0.02f, 0.7f, 0.6f), metal, Door.LockKind.Remote, "", 100f);
            var pad = Spot(powerBox, "Teclado", powerBox.position + new Vector3(0.17f, 0f, 0.45f));
            Visual(pad.transform, new Vector3(0f, 1.0f, 0f), new Vector3(0.03f, 0.25f, 0.18f), Mat("Teclado", new Color(0.1f, 0.1f, 0.1f), 0.3f));
            pad.AddComponent<KeypadTerminal>().Configure("0713", boxDoor.GetComponent<Door>(), "O código estava em algum papel por aí.");
            SpawnPickup(root, "grampo", "Grampo", new Vector3(-9.95f, 1.2f, 24.6f), metal);

            for (int i = 0; i < 3; i++) SpawnThrowable(root, "Garrafa", new Vector3(-7.3f + i * 0.2f, 0.15f, 9.2f), Mat("Vidro verde", new Color(0.1f, 0.3f, 0.15f), 0.9f), 1, 12f, 0.5f, PrimitiveType.Cylinder, new Vector3(0.08f, 0.13f, 0.08f));
            Barrel(root, new Vector3(-4.4f, 0.6f, 21.6f), red);
            Barrel(root, new Vector3(4.2f, 0.6f, 39.8f), red);
            Crate(root, new Vector3(5.4f, 0.4f, 20.2f), wood);
            Crate(root, new Vector3(5.9f, 0.4f, 21.0f), wood);
            Bulb(root, new Vector3(4.16f, 5.33f, 19.1f)); // pendurada na fiação: lâmpada que dá para estourar no tiro: escurece o beco

            // --- Furtividade na porta do galpão: vigia com rota e câmera de segurança ---
            var guard = CreateEnemy("Vigia da porta", new Vector3(-4.5f, 1f, 25.6f), 40f, false);
            guard.AddComponent<EnemyPerception>().Configure(100f, 13f, "galpao");
            var a = Waypoint(root, "Rota do vigia A", new Vector3(-4.5f, 0f, 25.6f));
            var b = Waypoint(root, "Rota do vigia B", new Vector3(4.5f, 0f, 25.6f));
            guard.AddComponent<EnemyPatrol>().Configure(new[] { a, b }, PatrolMode.PingPong);

            var cam = new GameObject("Câmera de segurança do galpão");
            cam.transform.SetParent(root, false);
            cam.transform.SetPositionAndRotation(new Vector3(-3.7f, 4.4f, 27.4f), Quaternion.Euler(25f, 180f, 0f));
            Box(cam.transform, "Corpo", Vector3.zero, new Vector3(0.18f, 0.16f, 0.4f), metal);
            var camCol = cam.AddComponent<BoxCollider>();
            camCol.size = new Vector3(0.25f, 0.25f, 0.45f);
            cam.AddComponent<Health>().Configure(Team.Enemy, 8f);
            var status = PointLight("Luz da câmera", cam.transform.position + new Vector3(0f, 0.1f, -0.2f), Color.green, 0.8f, 1.5f);
            status.transform.SetParent(cam.transform, true);
            cam.AddComponent<SecurityCamera>().Configure("galpao", status);

            // --- Escada de mão até a passarela do galpão ---
            var ladder = new GameObject("Escada de mão").transform;
            ladder.SetParent(root, false);
            ladder.position = new Vector3(10.1f, 0f, 44.6f);
            Box(ladder, "Trilho A", new Vector3(0f, 1.4f, -0.25f), new Vector3(0.06f, 2.8f, 0.06f), metal);
            Box(ladder, "Trilho B", new Vector3(0f, 1.4f, 0.25f), new Vector3(0.06f, 2.8f, 0.06f), metal);
            for (int i = 0; i < 8; i++) Box(ladder, $"Degrau {i}", new Vector3(0f, 0.3f + i * 0.33f, 0f), new Vector3(0.05f, 0.05f, 0.5f), metal);
            Trigger(ladder.gameObject, new Vector3(1.2f, 5.6f, 1.4f), new Vector3(0f, 1.6f, 0f));
            ladder.gameObject.AddComponent<Ladder>().Configure(Waypoint(ladder, "Pé da escada", new Vector3(9.5f, 0f, 44.6f)),
                Waypoint(ladder, "Topo da escada", new Vector3(8.8f, 2.65f, 44.6f)));
        }

        // ---------------------------------------------------------------- Ajudantes da vitrine

        private static ClueData EnsureClueData(string id, string title, string description)
        {
            string path = $"{Root}/Data/Clues/Pista_{id}.asset";
            var data = AssetDatabase.LoadAssetAtPath<ClueData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ClueData>();
                EnsureFolder(Path.GetDirectoryName(path)!.Replace('\\', '/'));
                AssetDatabase.CreateAsset(data, path);
            }
            data.id = id;
            data.title = title;
            data.description = description;
            data.sourceChapter = 1;
            EditorUtility.SetDirty(data);
            return data;
        }

        private static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void Trigger(GameObject go, Vector3 size, Vector3 center = default)
        {
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            box.center = center;
        }

        /// <summary>
        /// Raiz de um interagível pequeno no padrão dos itens do capítulo: gatilho de 1,2 × 1,6 m a
        /// partir do chão (o <see cref="Interactor"/> procura na altura do peito) e o modelo como filho.
        /// </summary>
        private static GameObject Spot(Transform parent, string name, Vector3 floorPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.position = floorPos;
            Trigger(go, new Vector3(1.2f, 1.6f, 1.2f), new Vector3(0f, 0.8f, 0f));
            return go;
        }

        /// <summary>Modelo simples (cubo) sem colisor, filho de um <see cref="Spot"/>.</summary>
        private static GameObject Visual(Transform parent, Vector3 localPos, Vector3 size, Material mat)
        {
            var v = Box(parent, "Modelo", localPos, size, mat);
            Object.DestroyImmediate(v.GetComponent<Collider>());
            return v;
        }

        /// <summary>Corpo de armário/caixa sem colisor: o que está dentro fica alcançável; a porta é quem tapa.</summary>
        private static void Hollow(GameObject go) => Object.DestroyImmediate(go.GetComponent<Collider>());

        private static Transform Waypoint(Transform parent, string name, Vector3 worldPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, true);
            t.position = worldPos;
            return t;
        }

        private static void Monologue(Transform root, string id, string line, Vector3 pos, Vector3 size)
        {
            var go = new GameObject($"Monólogo - {id}");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            Trigger(go, size);
            go.AddComponent<MonologueTrigger>().Configure(id, line);
        }

        private static void Note(Transform parent, string id, string title, string body, Vector3 pos, Material paper)
        {
            var go = Spot(parent, $"Bilhete - {title}", new Vector3(pos.x, pos.y - 0.15f, pos.z));
            Visual(go.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.3f, 0.01f, 0.4f), paper).transform.localRotation = Quaternion.Euler(0f, 17f, 0f);
            go.AddComponent<Readable>().Configure(id, title, body);
        }

        private static void Clipping(Transform root, string id, string title, Vector3 pos, Material paper)
        {
            var go = Spot(root, $"Colecionável - {title}", new Vector3(pos.x, pos.y - 0.5f, pos.z));
            Visual(go.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.22f, 0.3f, 0.01f), paper);
            go.AddComponent<Collectible>().Configure(id, title);
            var l = PointLight("Brilho", pos, new Color(0.45f, 0.85f, 1f), 0.5f, 1.4f);
            l.transform.SetParent(go.transform, true);
        }

        private static GameObject DoorAt(Transform parent, string name, Vector3 hingeLocal, Vector3 size, Material mat,
            Door.LockKind kind, string key, float openAngle, float sweetSpot = 120f)
        {
            var hinge = new GameObject($"{name} (dobradiça)").transform;
            hinge.SetParent(parent, false);
            hinge.localPosition = hingeLocal;
            var panel = Box(hinge, name, new Vector3(0f, size.y / 2f, size.z / 2f), size, mat);
            var door = panel.AddComponent<Door>();
            door.Configure(name, hinge, kind, key, sweetSpot);
            var so = new SerializedObject(door);
            so.FindProperty("openAngle").floatValue = openAngle;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        private static void Loot(Transform root, string title, Vector3 pos, Material mat, string[] ids, string[] names, int[] counts)
        {
            var go = Box(root, title, Vector3.zero, new Vector3(1.2f, 0.25f, 0.6f), mat);
            go.transform.position = pos;
            var lid = Box(go.transform, "Tampa", new Vector3(0f, 0.6f, 0f), new Vector3(1f, 0.2f, 1f), mat).transform;
            go.AddComponent<LootContainer>().Configure(title, ids, names, counts, lid);
        }

        private static void SpawnPickup(Transform root, string id, string name, Vector3 pos, Material mat)
        {
            var go = Spot(root, $"Item - {name}", new Vector3(pos.x, 0f, pos.z));
            Visual(go.transform, new Vector3(0f, pos.y, 0f), new Vector3(0.08f, 0.04f, 0.04f), mat);
            go.AddComponent<InventoryPickup>().Configure(id, name, 1);
        }

        private static void SpawnThrowable(Transform root, string name, Vector3 pos, Material mat, int hits, float noise, float mass,
            PrimitiveType shape, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            // Gatilho largo para o E achar a garrafa no chão (o colisor físico é do tamanho dela).
            var grab = go.AddComponent<SphereCollider>();
            grab.isTrigger = true;
            grab.radius = 0.7f / Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            go.AddComponent<Ecos.Gameplay.Throwable>().Configure(name, hits, noise);
        }

        private static void Barrel(Transform root, Vector3 pos, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Barril explosivo";
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.AddComponent<Health>().Configure(Team.Enemy, 15f);
            go.AddComponent<ExplosiveBarrel>();
        }

        private static void Crate(Transform root, Vector3 pos, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Caixote quebrável";
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.8f;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.AddComponent<Health>().Configure(Team.Enemy, 20f);
            go.AddComponent<Breakable>();
        }

        private static void Bulb(Transform root, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Lâmpada (quebrável)";
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.25f;
            go.GetComponent<Renderer>().sharedMaterial = Emissive("Lâmpada acesa", new Color(1f, 0.8f, 0.5f), new Color(2f, 1.4f, 0.6f));
            go.AddComponent<Health>().Configure(Team.Enemy, 1f);
            go.AddComponent<Breakable>();
            var l = PointLight("Luz da lâmpada", pos, new Color(1f, 0.65f, 0.35f), 2f, 8f);
            l.transform.SetParent(go.transform, true);
        }
    }
}
