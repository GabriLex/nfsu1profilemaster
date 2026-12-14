// Patch delle auto di NFS Underground: blocchi di byte (offset + dati) che cambiano il modello dell'auto in un salvataggio.
// Formati letti: JSON {"0x07680": "27 00 ..."} e dizionario Python (PATCHES = { 0x07680: "27 00 ...", ... }).
// Il byte 0x6390 e' l'indice dell'auto (0 = Focus ... 20 = Skyline).
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Nfsu1;

public sealed record PatchBlock(int Offset, byte[] Data);
public sealed record CarPatchInfo(string Id, string Name, int CarIndex, IReadOnlyList<PatchBlock> Blocks);

public static class CarPatches
{
    /// <summary>Offset e lunghezze dei blocchi standard e aggiuntivi usati per identificare e personalizzare l'auto.</summary>
    public static readonly (int Offset, int Length)[] Standard =
    {
        (0x7680, 16), (0x7690, 16), (0x6300, 16), (0x6310, 16),
        (0x6330, 16), (0x63B0, 16), (0x6630, 16), (0x6640, 16),
        (0x65D0, 10), (0x65E0, 16), (0x6400, 128), (0x6380, 48),
        (0x6200, 16), (0x6480, 16), (0x6490, 32),
    };

    public const int MaxBlocks = 64, MaxBytes = 4096;

    public static IReadOnlyList<CarPatchInfo> Library { get; } = BuildLibrary();

    private static List<CarPatchInfo> BuildLibrary()
    {
        var list = new List<CarPatchInfo>();
        foreach (var (id, name, blocks) in CarPatchData.Cars.Concat(StoryCarPatchData.Cars))
        {
            var bl = blocks.Select(b => new PatchBlock(b.Offset, ParseHex(b.Hex))).ToList();
            var head = bl.First(b => b.Offset == 0x6380);
            list.Add(new CarPatchInfo(id, name, head.Data[Nfsu1Save.CarIndexOffset - 0x6380], bl));
        }
        return list.OrderBy(c => c.CarIndex).ThenBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    // Per mostrare il modello base nella scheda principale, preferisci la voce standard
    // quando piu' patch (standard e storia) condividono lo stesso indice.
    public static CarPatchInfo? ByIndex(int carIndex) =>
        Library.FirstOrDefault(c => c.CarIndex == carIndex && CarPatchData.Cars.Any(x => x.Id == c.Id))
        ?? Library.FirstOrDefault(c => c.CarIndex == carIndex);
    public static CarPatchInfo? ById(string id) => Library.FirstOrDefault(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    // ───── lettura ─────

    private static byte[] ParseHex(string hex)
    {
        string h = Regex.Replace(hex, @"\s+", "");
        if (h.Length == 0 || h.Length % 2 != 0) throw new FormatException("hex");
        return Convert.FromHexString(h);
    }

    private static int ParseOffset(string key)
    {
        string k = key.Trim();
        if (k.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) k = k[2..];
        return int.Parse(k, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }

    public static List<PatchBlock> ParseFile(string path) => ParseText(File.ReadAllText(path));

    public static List<PatchBlock> ParseText(string text)
    {
        var blocks = new List<PatchBlock>();
        string t = text.TrimStart('\uFEFF').Trim();
        try
        {
            if (t.StartsWith('{') && t.Contains("\"0x", StringComparison.OrdinalIgnoreCase))
            {
                var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(t) ?? throw new InvalidDataException("empty");
                foreach (var kv in dict) blocks.Add(new PatchBlock(ParseOffset(kv.Key), ParseHex(kv.Value)));
            }
            else
            {
                int p = t.IndexOf("PATCHES", StringComparison.Ordinal);
                if (p >= 0) t = t[p..];
                foreach (Match m in Regex.Matches(t, "0x([0-9A-Fa-f]+)\\s*:\\s*(\\((?:[^)]*)\\)|\"[^\"]*\")"))
                {
                    string hex = string.Concat(Regex.Matches(m.Groups[2].Value, "\"([^\"]*)\"").Select(x => x.Groups[1].Value));
                    blocks.Add(new PatchBlock(int.Parse(m.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture), ParseHex(hex)));
                }
            }
        }
        catch (Exception ex) when (ex is JsonException or FormatException or OverflowException)
        {
            throw new InvalidDataException("format", ex);
        }
        if (blocks.Count == 0) throw new InvalidDataException("empty");
        return blocks;
    }

    /// <summary>Controlla che i blocchi stiano dentro l'area dati del salvataggio (mai intestazione o hash), senza sovrapporsi e di dimensione ragionevole.</summary>
    public static void Validate(IReadOnlyList<PatchBlock> blocks)
    {
        if (blocks.Count is 0 or > MaxBlocks) throw new InvalidDataException("blocks");
        var sorted = blocks.OrderBy(b => b.Offset).ToList();
        int total = 0;
        for (int i = 0; i < sorted.Count; i++)
        {
            var b = sorted[i];
            if (b.Data.Length == 0) throw new InvalidDataException("empty block");
            if (b.Offset < Nfsu1Save.HashStart || (long)b.Offset + b.Data.Length > Nfsu1Save.HashOffset) throw new InvalidDataException("range");
            if (i > 0 && b.Offset < sorted[i - 1].Offset + sorted[i - 1].Data.Length) throw new InvalidDataException("overlap");
            total += b.Data.Length;
        }
        if (total > MaxBytes) throw new InvalidDataException("size");
    }

    // ───── scrittura ─────

    /// <summary>I 10 blocchi dell'auto cosi' come sono nel salvataggio (per fare una patch a partire da un salvataggio).</summary>
    public static List<PatchBlock> Extract(Nfsu1Save save) =>
        Standard.Select(s => new PatchBlock(s.Offset, save.Data.AsSpan(s.Offset, s.Length).ToArray())).ToList();

    private static string Spaced(byte[] d) => string.Join(" ", d.Select(x => x.ToString("X2", CultureInfo.InvariantCulture)));

    /// <summary>Stesso formato dei file di patch originali (JSON, a capo CRLF, rientro di 4 spazi).</summary>
    public static string ToJson(IReadOnlyList<PatchBlock> blocks)
    {
        var sb = new StringBuilder("{\r\n");
        for (int i = 0; i < blocks.Count; i++)
            sb.Append("    \"0x").Append(blocks[i].Offset.ToString("X5", CultureInfo.InvariantCulture)).Append("\": \"").Append(Spaced(blocks[i].Data))
              .Append('"').Append(i < blocks.Count - 1 ? "," : "").Append("\r\n");
        return sb.Append('}').ToString();
    }

    public static string ToPythonText(IReadOnlyList<PatchBlock> blocks)
    {
        var sb = new StringBuilder("PATCHES = {\r\n");
        foreach (var b in blocks)
            sb.Append("    0x").Append(b.Offset.ToString("X5", CultureInfo.InvariantCulture)).Append(": \"").Append(Spaced(b.Data)).Append("\",\r\n");
        return sb.Append('}').ToString();
    }
}
