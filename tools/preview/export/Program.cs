using System;
using System.IO;
using System.Text.Json;
using Ecos.Atmosphere;
using Ecos.Level;

// Uso: dotnet run --project tools/preview/export -- <pasta de saída>
var dir = args.Length > 0 ? args[0] : "out";
Directory.CreateDirectory(dir);
var opts = new JsonSerializerOptions { IncludeFields = true, Converters = { new VectorConverter() } };
foreach (var (file, bp) in new[] { ("cap01", Cap01Blueprint.Build()), ("quarteirao", NoirBlockBlueprint.Build()) })
{
    var moods = new System.Collections.Generic.Dictionary<string, MoodSettings>();
    foreach (Mood m in Enum.GetValues(typeof(Mood))) moods[((int)m).ToString()] = Moods.Get(m);
    File.WriteAllText(Path.Combine(dir, file + ".json"), JsonSerializer.Serialize(new { blueprint = bp, moods }, opts));
    Console.WriteLine($"{file}: {bp.Pieces.Count} peças, {bp.Lights.Count} luzes, {bp.Zones.Count} zonas");
}

/// <summary>Só x, y e z: a propriedade "normalized" faria o JSON recursar para sempre.</summary>
class VectorConverter : System.Text.Json.Serialization.JsonConverter<UnityEngine.Vector3>
{
    public override UnityEngine.Vector3 Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o) => throw new NotSupportedException();
    public override void Write(Utf8JsonWriter w, UnityEngine.Vector3 v, JsonSerializerOptions o)
    {
        w.WriteStartObject();
        w.WriteNumber("x", v.x);
        w.WriteNumber("y", v.y);
        w.WriteNumber("z", v.z);
        w.WriteEndObject();
    }
}
