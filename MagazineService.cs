// Copertine magazine di NFS Underground. Offset (nel file .ugd) ricavati dall'analisi statica di Speed.exe.
// NON verificato nel gioco.
using System.Buffers.Binary;

namespace Nfsu1;

/// <summary>Un'auto utilizzabile come foto di copertina: record da 0x338 byte.</summary>
public sealed record CoverCar(string Label, byte[] Record);

public static class MagazineService
{
    public const int Count = 27;
    public const int CarLength = 0x338;
    public const int CareerCar = 0x6307;          // auto carriera
    private const int MagBase = 0x76AF, MagSize = 0x454;
    private const int GivenFlags = 0xEBA7;        // 16 flag "incarico gia' assegnato" (TASK_1..16)
    private const int Presets = 0x003F, PresetCount = 10;
    private const int Customs = 0x206F, CustomCount = 20, CustomSize = 0x348;
    private const int CustomUsed = 0x620F;

    public static string Name(int i) => i < 11 ? $"RACE_{Check(i) + 1}" : $"TASK_{Check(i) - 10}";
    private static int Check(int i) => i is >= 0 and < Count ? i : throw new ArgumentOutOfRangeException(nameof(i));
    private static int Record(int i) => MagBase + MagSize * Check(i);

    public static bool IsAwarded(Nfsu1Save s, int i) => s.Data[Record(i)] != 0;
    public static bool IsAchieved(Nfsu1Save s, int i) => s.Data[Record(i) + 1] != 0;
    public static byte[] CoverPhoto(Nfsu1Save s, int i) => Slice(s, Record(i) + 4);

    public static string CarName(byte[] record)
    {
        int index = record[Nfsu1Save.CarIndexOffset - CareerCar];
        return CarPatches.ByIndex(index)?.Name ?? $"#{index}";
    }

    private static byte[] Slice(Nfsu1Save s, int offset) => s.Data.AsSpan(offset, CarLength).ToArray();

    // Uno slot vuoto ha al massimo l'hash del nome (byte 4..7).
    private static bool IsEmpty(byte[] r) => r.Where((b, i) => b != 0 && i is < 4 or >= 8).Any() == false;

    /// <summary>Le auto presenti nel salvataggio: carriera, personalizzate, preset e foto delle copertine gia' ottenute.</summary>
    public static List<CoverCar> OwnedCars(Nfsu1Save s, string prefix = "")
    {
        var list = new List<CoverCar>();
        void Add(string label, byte[] r)
        {
            if (!IsEmpty(r) && !list.Any(c => c.Record.AsSpan(8).SequenceEqual(r.AsSpan(8))))
                list.Add(new CoverCar($"{prefix}{label}: {CarName(r)}", r));
        }
        Add("Carriera", Slice(s, CareerCar));
        uint used = BinaryPrimitives.ReadUInt32LittleEndian(s.Data.AsSpan(CustomUsed, 4));
        for (int i = 0; i < Math.Min(used, CustomCount); i++) Add($"Personalizzata {i + 1}", Slice(s, Customs + i * CustomSize));
        for (int i = 0; i < PresetCount; i++) Add($"Preset {i + 1}", Slice(s, Presets + i * CarLength));
        for (int i = 0; i < Count; i++)
            if (IsAwarded(s, i)) Add($"Copertina {Name(i)}", CoverPhoto(s, i));
        return list;
    }

    /// <summary>Applica una patch (del programma o da file) a una COPIA dell'auto carriera; il salvataggio non cambia.</summary>
    public static byte[] FromPatch(Nfsu1Save s, IReadOnlyList<PatchBlock> blocks)
    {
        CarPatches.Validate(blocks);
        var car = Slice(s, CareerCar);
        bool touched = false;
        foreach (var b in blocks)
        {
            int from = Math.Max(b.Offset, CareerCar), to = Math.Min(b.Offset + b.Data.Length, CareerCar + CarLength);
            if (from >= to) continue;
            Array.Copy(b.Data, from - b.Offset, car, from - CareerCar, to - from);
            touched = true;
        }
        return touched ? car : throw new InvalidDataException("La patch non contiene dati dell'auto.");
    }

    /// <summary>Assegna le copertine. Foto e impaginazione di una copertina gia' ottenuta cambiano solo con replacePhoto.</summary>
    public static void Unlock(Nfsu1Save s, IReadOnlyCollection<int> covers, byte[] car, bool replacePhoto)
    {
        if (car.Length != CarLength) throw new ArgumentException("Record auto di lunghezza errata.", nameof(car));
        foreach (int i in covers) Check(i);
        var photo = (byte[])car.Clone();
        Array.Copy(s.Data, CareerCar + 4, photo, 4, 4);       // l'hash del nome resta quello dell'auto carriera
        foreach (int i in covers)
        {
            int r = Record(i);
            bool blank = s.Data.AsSpan(r + MagazineLayouts.Offset, MagazineLayouts.Length).IndexOfAnyExcept((byte)0) < 0;
            bool fresh = s.Data[r] == 0 || replacePhoto;
            if (fresh) photo.CopyTo(s.Data, r + 4);
            if (fresh || blank) MagazineLayouts.Get(i).CopyTo(s.Data.AsSpan(r + MagazineLayouts.Offset));
            s.Data[r] = 1;
            if (i >= 11)                  // nelle RACE il gioco lascia il byte +1 a zero
            {
                s.Data[r + 1] = 1;
                s.Data[GivenFlags + i - 11] = 1;
            }
        }
    }
}
