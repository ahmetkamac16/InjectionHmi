using InjectionHmi.Core.Synchronization;
using InjectionHmi.WinForms.Localization;

namespace InjectionHmi.WinForms.Shell;

/// <summary>
/// "Operatör istasyonu" menüsü: her makine için bir öğe. Giriş ekranı gelene kadar
/// istasyon ekranları buradan açılır. Menü her açılışta güncel makine listesiyle oluşturulur.
/// </summary>
internal sealed class OperatorStationMenuBuilder(IHmiStateStore stateStore, Action<int> openStation)
{
    public ToolStripMenuItem CreateMenu()
    {
        var menu = new ToolStripMenuItem(UiText.OperatorStationMenu);

        // Alt menüsü olmayan bir menü açılmaz; ilk açılışta gerçek öğelerle değiştirilir.
        menu.DropDownItems.Add(new ToolStripMenuItem(UiText.NoMachinesLoaded) { Enabled = false });
        menu.DropDownOpening += (_, _) => Rebuild(menu);
        return menu;
    }

    private void Rebuild(ToolStripMenuItem menu)
    {
        foreach (ToolStripItem oldItem in menu.DropDownItems.Cast<ToolStripItem>().ToArray())
        {
            menu.DropDownItems.Remove(oldItem);
            oldItem.Dispose();
        }

        IReadOnlyList<MachineSnapshot> machines = stateStore.Current.Machines;

        if (machines.Count == 0)
        {
            menu.DropDownItems.Add(new ToolStripMenuItem(UiText.NoMachinesLoaded) { Enabled = false });
            return;
        }

        foreach (MachineSnapshot machine in machines.OrderBy(candidate => candidate.Code, StringComparer.Ordinal))
        {
            int machineId = machine.Id;
            var item = new ToolStripMenuItem(UiText.MachineMenu(machine.Code, machine.State));
            item.Click += (_, _) => openStation(machineId);
            menu.DropDownItems.Add(item);
        }
    }
}
