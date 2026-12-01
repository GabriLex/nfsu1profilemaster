using Nfsu1;

namespace NFSU1ProfileMaster;

public sealed record FoundSave(string Path, string Name, string Date, DateTime Modified);

/// <summary>
/// Ricerca automatica dei salvataggi .ugd di NFS Underground.
/// Cartelle tipiche (da guide della community): C:\ProgramData\NFS Underground (Windows Vista e successivi),
/// C:\Documents and Settings\All Users\Application Data\NFS Underground (XP), oppure VirtualStore se il gioco e' in Program Files.
/// </summary>
public static class SaveFinder
{
    public static List<(string Root, int Depth)> DefaultRoots()
    {
        string common = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        string user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        var roots = new List<(string, int)>
        {
            (Path.Combine(common, "NFS Underground"), 2),                                   // posizione normale
            (Path.Combine(local, "VirtualStore", "ProgramData", "NFS Underground"), 2),     // redirezione di Windows
            (Path.Combine(local, "VirtualStore", "Program Files (x86)"), 6),
            (Path.Combine(local, "VirtualStore", "Program Files"), 6),
            (Path.Combine(pf86, "EA GAMES"), 6), (Path.Combine(pf, "EA GAMES"), 6),          // cartella del gioco
            (Path.Combine(pf86, "Need For Speed Underground"), 4), (Path.Combine(pf, "Need For Speed Underground"), 4),
            (Path.Combine(docs, "EA Games"), 4), (Path.Combine(docs, "NFS Underground"), 3),
            (Path.Combine(docs, "NFS"), 3),
            (Path.Combine(user, "Desktop"), 4), (Path.Combine(user, "Downloads"), 4), (docs, 3),   // salvataggi copiati a mano
        };
        try
        {
            foreach (var d in DriveInfo.GetDrives())
                if (d.IsReady && d.DriveType == DriveType.Fixed)
                    foreach (var name in new[] { "Games", "Giochi", "EA GAMES", "NFS Underground", "Need For Speed Underground" })
                        roots.Add((Path.Combine(d.RootDirectory.FullName, name), 5));
        }
        catch { /* unita' non leggibili: si ignorano */ }
        return roots;
    }

    /// <summary>Cerca i .ugd validi (63123 byte, hash corretto) nelle cartelle date, dal piu' recente al meno recente.</summary>
    public static List<FoundSave> Find(IEnumerable<(string Root, int Depth)> roots, CancellationToken ct = default)
    {
        var found = new Dictionary<string, FoundSave>(StringComparer.OrdinalIgnoreCase);
        foreach (var (root, depth) in roots)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
            // Di default .NET salta file e cartelle nascosti/di sistema: ProgramData\NFS Underground e' nascosta, quindi va disattivato.
            var options = new EnumerationOptions
            {
                RecurseSubdirectories = depth > 0,
                MaxRecursionDepth = Math.Max(depth, 1),
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.ReparsePoint,      // niente collegamenti: evita cicli
                MatchCasing = MatchCasing.CaseInsensitive,
            };
            IEnumerable<string> files;
            try { files = Directory.EnumerateFiles(root, "*.ugd", options); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }

            foreach (var path in files)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    if (new FileInfo(path).Length != Nfsu1Save.FileSize || found.ContainsKey(path)) continue;
                    if (!Nfsu1Save.TryLoad(path, out var save) || save == null) continue;
                    found[path] = new FoundSave(path, save.Name, save.Date, File.GetLastWriteTime(path));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* file non leggibile */ }
            }
        }
        return found.Values.OrderByDescending(f => f.Modified).ToList();
    }
}
