namespace Nfsu1;

/// <summary>Sblocca pezzi, vernici, adesivi e bodykit copiando i dati di un salvataggio completo.
/// Restano nome, data, auto, soldi, stile, statistiche e riviste; la carriera resta, salvo advanceCareer (senza, parte dei contenuti resta bloccata).</summary>
public static class UnlockAll
{
    private const int First = 0x2F, Car = 0x6307, CarLength = 0x338, Money = 0x767B;
    private const int Events = 0x6653, EventsLength = 0x72, LastEvent = Events + 0x71, MagBase = 0x76AF, MagSize = 0x454, UniqueCars = 0xF60F;
    private const int TotalStyle = 0x33, Stats = 0xF5C3, GivenFlags = 0xEBA7;

    public static void Apply(Nfsu1Save s, byte[] reference, bool advanceCareer = false)
    {
        var d = s.Data;
        if (reference.Length != d.Length) throw new InvalidDataException("unlock_ref.ugd");
        // tutto cio' che e' del giocatore viene rimesso dopo la copia
        (int Off, int Len)[] keep =
        {
            (Events, advanceCareer ? 0 : EventsLength),
            (Car, CarLength), (Money, 4), (TotalStyle, 4), (Stats, UniqueCars - Stats),
            (MagBase, 27 * MagSize), (GivenFlags, 16),
        };
        var old = keep.Select(k => d.AsSpan(k.Off, k.Len).ToArray()).ToArray();
        Array.Copy(reference, First, d, First, d.Length - 4 - First);
        for (int i = 0; i < keep.Length; i++) old[i].CopyTo(d, keep[i].Off);
        if (advanceCareer) d[LastEvent] = 0;                       // con l'ultimo evento fatto l'auto non si personalizza
        d.AsSpan(UniqueCars, 128).Fill(1);
    }

    public static byte[] Reference()
    {
        using var st = typeof(UnlockAll).Assembly.GetManifestResourceStream("unlock_ref.ugd")
            ?? throw new InvalidDataException("unlock_ref.ugd");
        using var ms = new MemoryStream();
        st.CopyTo(ms);
        return ms.ToArray();
    }
}
