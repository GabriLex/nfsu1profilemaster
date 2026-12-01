// Gestione dei singoli salvataggi (.ugd) dentro la cartella del gioco: elenco, clona, importa, salva come nuovo, elimina, esporta.
// Convenzione dei nomi (da nfsu1-web, MIT): <PROFILO>_<SLOT>.ugd, con "autosave" come slot automatico; il nome dello slot
// e' scritto anche dentro il file (offset 0x04: "auto" per l'autosave).
using Nfsu1;

namespace NFSU1ProfileMaster;

public sealed record SaveEntry(string Path, string FileName, string? Profile, string SlotName, string Date, bool Valid, DateTime Modified);

public static class SaveLibrary
{
    public const int MaxSlotLength = 15;

    private static string DesktopBackups =>
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "NFSU1_Backups");

    /// <summary>Dove finiscono le copie di sicurezza prima di eliminare. Si puo' cambiare nei test.</summary>
    public static string BackupRoot { get; set; } = DesktopBackups;

    /// <summary>Nome di uno slot: da 1 a 15 lettere o numeri (niente '_', che separa il profilo dallo slot).</summary>
    public static bool IsValidSlotName(string s) =>
        s.Length is >= 1 and <= MaxSlotLength && s.All(c => c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9'));

    public static string FileNameFor(string profile, string slot) => $"{profile}_{slot}.ugd";

    /// <summary>I .ugd della cartella (non ricorsivo, senza i .bak), con profilo, slot e data letti dal file.</summary>
    public static List<SaveEntry> List(string folder, IEnumerable<string> profileNames)
    {
        var known = profileNames.ToList();
        var list = new List<SaveEntry>();
        if (!Directory.Exists(folder)) return list;
        foreach (var path in Directory.GetFiles(folder, "*.ugd"))
        {
            string file = System.IO.Path.GetFileName(path);
            if (!file.EndsWith(".ugd", StringComparison.OrdinalIgnoreCase)) continue;      // *.ugd.bak non entra
            string? profile = ProfileStore.SaveOwner(file, known);
            DateTime when;
            try { when = File.GetLastWriteTime(path); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { when = DateTime.MinValue; }
            if (Nfsu1Save.TryLoad(path, out var s) && s != null) list.Add(new SaveEntry(path, file, profile, s.Name, s.Date, true, when));
            else list.Add(new SaveEntry(path, file, profile, "", "", false, when));
        }
        return list.OrderBy(e => e.Profile ?? "~", StringComparer.OrdinalIgnoreCase).ThenBy(e => e.FileName, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Scrive il salvataggio come nuovo slot di un profilo: nome dello slot dentro il file, hash ricalcolato, mai sovrascrivendo.</summary>
    private static string Write(Nfsu1Save save, string folder, string profile, string slot)
    {
        if (!IsValidSlotName(slot)) throw new ArgumentException("slot", nameof(slot));
        if (profile.Length == 0 || profile.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("profile", nameof(profile));
        string file = FileNameFor(profile, slot);
        if (Directory.GetFiles(folder).Any(p => string.Equals(System.IO.Path.GetFileName(p), file, StringComparison.OrdinalIgnoreCase)))
            throw new IOException("exists");
        save.SetName(slot);
        save.RecalculateHash();
        string path = System.IO.Path.Combine(folder, file);
        using var fs = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        fs.Write(save.Data, 0, save.Data.Length);
        return path;
    }

    /// <summary>Mette un salvataggio qualsiasi (da dove vuoi) come nuovo slot di un profilo. InvalidDataException se non e' valido.</summary>
    public static string Import(byte[] data, string folder, string profile, string slot) =>
        Write(Nfsu1Save.FromBytes(data), folder, profile, slot);

    public static string Clone(string sourcePath, string folder, string profile, string slot) =>
        Import(File.ReadAllBytes(sourcePath), folder, profile, slot);

    /// <summary>Scrive un salvataggio gia' modificato in memoria come nuovo slot; l'originale non si tocca.</summary>
    public static string SaveAs(Nfsu1Save modified, string folder, string profile, string slot) =>
        Write(modified, folder, profile, slot);

    /// <summary>Elimina un salvataggio dopo averlo copiato in BackupRoot. Ritorna la cartella della copia.</summary>
    public static string Delete(string path)
    {
        string backup = System.IO.Path.Combine(BackupRoot, $"eliminato_{DateTime.Now:yyyyMMdd_HHmmss}");
        Directory.CreateDirectory(backup);
        File.Copy(path, System.IO.Path.Combine(backup, System.IO.Path.GetFileName(path)), overwrite: true);
        File.Delete(path);
        return backup;
    }

    public static void Export(string path, string destination) => File.Copy(path, destination, overwrite: true);

    /// <summary>Uno slot proposto per un file importato: il nome scritto dentro, ripulito.</summary>
    public static string SuggestSlot(string internalName, string fileName)
    {
        string Clean(string s) => new string(s.Where(c => c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9')).ToArray());
        string n = Clean(internalName);
        if (n.Length == 0) n = Clean(System.IO.Path.GetFileNameWithoutExtension(fileName));
        if (n.Length == 0) n = "slot1";
        return n.Length > MaxSlotLength ? n[..MaxSlotLength] : n;
    }
}
