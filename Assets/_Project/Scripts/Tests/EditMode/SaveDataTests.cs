using Ecos.Save;
using NUnit.Framework;
using UnityEngine;

namespace Ecos.Tests
{
    public class SaveDataTests
    {
        [Test]
        public void Save_IdaEVoltaPreservaTudo()
        {
            var data = new SaveData
            {
                chapter = 1,
                checkpointId = "beco",
                position = new Vector3(1f, 2f, 3f),
                rotationY = 90f,
                health = 42f,
            };
            data.clueIds.Add("corpo_lentes");

            var back = SaveData.FromJson(data.ToJson());
            Assert.IsNotNull(back);
            Assert.AreEqual("beco", back.checkpointId);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), back.position);
            Assert.AreEqual(42f, back.health);
            CollectionAssert.AreEqual(new[] { "corpo_lentes" }, back.clueIds);
        }

        [Test]
        public void Save_RejeitaVazioEVersaoFutura()
        {
            Assert.IsNull(SaveData.FromJson(""));
            Assert.IsNull(SaveData.FromJson("{\"version\": 999}"));
        }

        [Test]
        public void Save_GravaELeDoDisco()
        {
            const string file = "teste_save.json";
            var data = new SaveData { checkpointId = "arena" };
            SaveSystem.Write(data, file);
            try
            {
                Assert.AreEqual("arena", SaveSystem.Read(file).checkpointId);
            }
            finally
            {
                SaveSystem.Delete(file);
            }
        }
    }
}
