namespace NFSU1ProfileMaster;

/// <summary>
/// Copie di sicurezza: prima di ogni operazione che modifica profili o salvataggi, i file coinvolti (.ugd, .cfg, .opt e Profiles.usr)
/// vengono copiati in una cartella nuova sul Desktop. Se la copia fallisce l'operazione non parte.
/// </summary>
/// <summary>La copia di sicurezza non e' riuscita: l'operazione che la richiedeva non viene eseguita.</summary>
public sealed class BackupFailedException : IOException
{
    public BackupFailedException(Exception inner) : base("backup failed", inner) { }
}

public static class BackupService
{
    public static string Root { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "NFSU1_Backups");

    /// <summary>L'ultima cartella di backup creata (per mostrarla all'utente).</summary>
    public static string? LastFolder { get; private set; }

    private static string Clean(string s) => new string(s.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '_').ToArray());

    /// <summary>Copia i file esistenti in &lt;Root&gt;\&lt;data&gt;_&lt;motivo&gt;_&lt;etichetta&gt;. Ritorna la cartella, o null se non c'era nulla da copiare.</summary>
    public static string? Make(string reason, string label, IEnumerable<string> files)
    {
        try
        {
            return MakeCore(reason, label, files);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new BackupFailedException(ex);
        }
    }

    private static string? MakeCore(string reason, string label, IEnumerable<string> files)
    {
        var existing = files.Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (existing.Count == 0) return null;
        string baseName = $"{DateTime.Now:yyyyMMdd_HHmmss}_{Clean(reason)}" + (label.Length > 0 ? "_" + Clean(label) : "");
        string dir = Path.Combine(Root, baseName);
        for (int i = 2; Directory.Exists(dir); i++) dir = Path.Combine(Root, baseName + "_" + i);
        Directory.CreateDirectory(dir);
        foreach (var f in existing)
        {
            string dest = Path.Combine(dir, Path.GetFileName(f));
            File.Copy(f, dest, overwrite: false);
            if (new FileInfo(dest).Length != new FileInfo(f).Length) throw new IOException("backup size mismatch");
        }
        LastFolder = dir;
        return dir;
    }
}
