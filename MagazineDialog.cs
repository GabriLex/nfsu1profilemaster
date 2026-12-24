using Nfsu1;

namespace NFSU1ProfileMaster;

/// <summary>Scelta delle copertine da sbloccare e dell'auto da mettere in foto.</summary>
public sealed class MagazineDialog : Form
{
    private readonly Nfsu1Save _save;
    private readonly List<CoverCar> _cars = new();
    private readonly CheckedListBox _covers = new();
    private readonly ComboBox _car = new();
    private readonly CheckBox _replace = new();

    public int[] SelectedCovers => _covers.CheckedIndices.Cast<int>().ToArray();
    public byte[] SelectedCar => _cars[_car.SelectedIndex].Record;
    public bool ReplacePhoto => _replace.Checked;

    public MagazineDialog(Nfsu1Save save)
    {
        _save = save;
        Text = Strings.Get("mag_title");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Bg;
        ForeColor = Theme.TxtWhite;
        Font = Theme.Impact(10);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(500, 520);

        _covers.SetBounds(12, 12, 476, 250);
        _covers.CheckOnClick = true;
        _covers.IntegralHeight = false;
        _covers.BackColor = Theme.PanelBg;
        _covers.ForeColor = Theme.TxtWhite;
        for (int i = 0; i < MagazineService.Count; i++)
        {
            string state = MagazineService.IsAwarded(save, i)
                ? $"{Strings.Get("mag_have")} - {MagazineService.CarName(MagazineService.CoverPhoto(save, i))}"
                : Strings.Get("mag_missing");
            _covers.Items.Add($"{MagazineService.Name(i)}   ({state})");
        }
        Controls.Add(_covers);

        AddButton("mag_all", 12, 268, 234, () => CheckAll(true));
        AddButton("mag_nothing", 254, 268, 234, () => CheckAll(false));

        Controls.Add(new Label { Text = Strings.Get("mag_car"), Left = 12, Top = 310, Width = 476, Height = 20 });
        _car.SetBounds(12, 332, 476, 28);
        _car.DropDownStyle = ComboBoxStyle.DropDownList;
        _car.BackColor = Theme.PanelBg;
        _car.ForeColor = Theme.TxtWhite;
        Controls.Add(_car);
        foreach (var c in MagazineService.OwnedCars(save)) AddCar(c, false);
        foreach (var p in CarPatches.Library)
            AddCar(new CoverCar($"{Strings.Get("mag_builtin")}: {p.Name}", MagazineService.FromPatch(save, p.Blocks)), false);
        if (_car.Items.Count > 0) _car.SelectedIndex = 0;

        AddButton("mag_from_save", 12, 368, 234, FromSave);
        AddButton("mag_from_patch", 254, 368, 234, FromPatchFile);

        _replace.SetBounds(12, 408, 476, 24);
        _replace.Text = Strings.Get("mag_replace");
        Controls.Add(_replace);
        Controls.Add(new Label { Text = Strings.Get("mag_note"), Left = 12, Top = 436, Width = 476, Height = 36 });

        AddButton("ok", 12, 478, 234, Accept);
        var cancel = AddButton("cancel", 254, 478, 234, Close);
        CancelButton = cancel;
    }

    private Button AddButton(string key, int x, int y, int w, Action onClick)
    {
        var b = Theme.MakeButton(Strings.Get(key), Theme.TxtWhite, Theme.BtnNorm, Theme.Border, Theme.BtnHov, Theme.BorderLt, 10);
        b.SetBounds(x, y, w, 32);
        b.Click += (_, _) => onClick();
        Controls.Add(b);
        return b;
    }

    private void CheckAll(bool on)
    {
        for (int i = 0; i < _covers.Items.Count; i++) _covers.SetItemChecked(i, on);
    }

    private void AddCar(CoverCar c, bool select)
    {
        _cars.Add(c);
        _car.Items.Add(c.Label);
        if (select) _car.SelectedIndex = _car.Items.Count - 1;
    }

    private void Accept()
    {
        if (SelectedCovers.Length == 0 || _car.SelectedIndex < 0)
        {
            ThemedDialog.Show(this, Strings.Get("t_warn"), Strings.Get("mag_choose"), DialogKind.Warn);
            return;
        }
        DialogResult = DialogResult.OK;
    }

    /// <summary>Aggiunge alla lista le auto di un altro salvataggio.</summary>
    private void FromSave()
    {
        using var dlg = new OpenFileDialog { Filter = "NFSU1 (*.ugd)|*.ugd|*.*|*.*", CheckFileExists = true };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var other = Nfsu1Save.Load(dlg.FileName);
            var found = MagazineService.OwnedCars(other, Path.GetFileName(dlg.FileName) + " - ");
            for (int i = 0; i < found.Count; i++) AddCar(found[i], i == 0);
        }
        catch (InvalidDataException) { Error("msg_invalid"); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Error("msg_io"); }
    }

    /// <summary>Auto personalizzata da un file di patch (stesso formato della scheda AUTO).</summary>
    private void FromPatchFile()
    {
        using var dlg = new OpenFileDialog { Filter = "Patch (*.json;*.txt;*.py)|*.json;*.txt;*.py|*.*|*.*", CheckFileExists = true };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var car = MagazineService.FromPatch(_save, CarPatches.ParseFile(dlg.FileName));
            AddCar(new CoverCar($"{Path.GetFileName(dlg.FileName)}: {MagazineService.CarName(car)}", car), true);
        }
        catch (InvalidDataException) { Error("cp_err_patch"); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Error("msg_io"); }
    }

    private void Error(string key) => ThemedDialog.Show(this, Strings.Get("t_error"), Strings.Get(key), DialogKind.Error);
}
