using System.ComponentModel;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.WinForms.Controls;
using InjectionHmi.WinForms.Shell;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Screens;

/// <summary>
/// Seviye 1 – Hat genel bakış: makine kutuları ve hat seviyesindeki ekipman.
/// Bir makine kutusuna tıklanınca o makinenin detay ekranı istenir.
/// </summary>
internal sealed class OverviewScreen : UserControl, IHmiScreen
{
    private const int ContentPadding = 12;
    private const int TileMargin = 8;

    private readonly FlowLayoutPanel _tilePanel = new();
    private readonly LinePanel _linePanel = new();
    private readonly Dictionary<int, MachineTile> _machineTiles = [];

    public OverviewScreen()
    {
        BackColor = HmiTheme.Background;

        _tilePanel.Dock = DockStyle.Fill;
        _tilePanel.AutoScroll = true;
        _tilePanel.Padding = new Padding(ContentPadding);
        _tilePanel.BackColor = HmiTheme.Background;

        _linePanel.Margin = new Padding(TileMargin);
        _tilePanel.Controls.Add(_linePanel);

        Controls.Add(_tilePanel);
    }

    public event EventHandler<int>? MachineSelected;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control View => this;

    public void ShowSnapshot(HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        _tilePanel.SuspendLayout();

        foreach (MachineSnapshot machine in snapshot.Machines)
        {
            if (!_machineTiles.TryGetValue(machine.Id, out MachineTile? tile))
            {
                tile = CreateTile(machine.Id);
                _machineTiles.Add(machine.Id, tile);

                // Makine kutuları hat panelinden önce gelsin.
                _tilePanel.Controls.Add(tile);
                _tilePanel.Controls.SetChildIndex(tile, _machineTiles.Count - 1);
            }

            tile.ShowMachine(machine, snapshot);
        }

        RemoveTilesOfDeletedMachines(snapshot);
        _linePanel.ShowLine(snapshot);

        _tilePanel.ResumeLayout();
    }

    private MachineTile CreateTile(int machineId)
    {
        var tile = new MachineTile { Margin = new Padding(TileMargin) };
        tile.Click += (_, _) => MachineSelected?.Invoke(this, machineId);
        return tile;
    }

    private void RemoveTilesOfDeletedMachines(HmiSnapshot snapshot)
    {
        int[] deletedMachineIds = _machineTiles.Keys
            .Where(machineId => snapshot.Machines.All(machine => machine.Id != machineId))
            .ToArray();

        foreach (int machineId in deletedMachineIds)
        {
            MachineTile tile = _machineTiles[machineId];
            _machineTiles.Remove(machineId);
            _tilePanel.Controls.Remove(tile);
            tile.Dispose();
        }
    }
}
