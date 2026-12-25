using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Simulation;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.WinForms.Localization;

namespace InjectionHmi.WinForms.Shell;

/// <summary>
/// Demo için geçici "Simülasyon" menüsü: hız, kurutucu arızası, makine başına arıza
/// senaryosu ve makine durumu. Menü her açılışta güncel durumla yeniden oluşturulur.
/// </summary>
internal sealed class SimulationMenuBuilder(ISimulationControl simulationControl, IHmiStateStore stateStore)
{
    private const double TimeScaleTolerance = 0.001;

    private static readonly double[] _timeScaleOptions = [1, 10, 60];

    private static readonly MachineFault[] _faultOptions =
    [
        MachineFault.None,
        MachineFault.CheckValveWear,
        MachineFault.MoldTemperatureControllerFailure,
        MachineFault.CoolingFailure,
    ];

    private static readonly MachineState[] _stateOptions =
    [
        MachineState.Running,
        MachineState.Idle,
        MachineState.Setup,
        MachineState.Fault,
    ];

    public ToolStripMenuItem CreateMenu()
    {
        var menu = new ToolStripMenuItem(UiText.SimulationMenu) { Enabled = simulationControl.IsEnabled };

        // Alt menüsü olmayan bir menü açılmaz; ilk açılışta gerçek öğelerle değiştirilir.
        menu.DropDownItems.Add(new ToolStripMenuItem(UiText.NoMachinesLoaded) { Enabled = false });
        menu.DropDownOpening += (_, _) => Rebuild(menu);

        return menu;
    }

    private void Rebuild(ToolStripMenuItem menu)
    {
        ToolStripItem[] oldItems = menu.DropDownItems.Cast<ToolStripItem>().ToArray();
        menu.DropDownItems.Clear();

        foreach (ToolStripItem oldItem in oldItems)
        {
            oldItem.Dispose();
        }

        menu.DropDownItems.Add(CreateSpeedMenu());
        menu.DropDownItems.Add(CreateDryerFaultItem());
        menu.DropDownItems.Add(new ToolStripSeparator());

        IReadOnlyList<MachineSnapshot> machines = stateStore.Current.Machines;

        if (machines.Count == 0)
        {
            menu.DropDownItems.Add(new ToolStripMenuItem(UiText.NoMachinesLoaded) { Enabled = false });
            return;
        }

        foreach (MachineSnapshot machine in machines)
        {
            menu.DropDownItems.Add(CreateMachineMenu(machine));
        }
    }

    private ToolStripMenuItem CreateSpeedMenu()
    {
        var speedMenu = new ToolStripMenuItem(UiText.SimulationSpeedMenu);
        double currentTimeScale = simulationControl.TimeScale;

        foreach (double timeScale in _timeScaleOptions)
        {
            var item = new ToolStripMenuItem(UiText.TimeScale(timeScale))
            {
                Checked = Math.Abs(currentTimeScale - timeScale) < TimeScaleTolerance,
            };

            item.Click += (_, _) => simulationControl.SetTimeScale(timeScale);
            speedMenu.DropDownItems.Add(item);
        }

        return speedMenu;
    }

    private ToolStripMenuItem CreateDryerFaultItem()
    {
        var item = new ToolStripMenuItem(UiText.DryerFault) { Checked = simulationControl.IsDryerFaulty };
        item.Click += (_, _) => simulationControl.SetDryerFault(!simulationControl.IsDryerFaulty);
        return item;
    }

    private ToolStripMenuItem CreateMachineMenu(MachineSnapshot machine)
    {
        var machineMenu = new ToolStripMenuItem(UiText.MachineMenu(machine.Code, machine.State));
        MachineFault currentFault = simulationControl.GetMachineFault(machine.Id);

        machineMenu.DropDownItems.Add(new ToolStripMenuItem(UiText.MachineFaultHeader) { Enabled = false });

        foreach (MachineFault fault in _faultOptions)
        {
            var item = new ToolStripMenuItem(UiText.DescribeFault(fault)) { Checked = fault == currentFault };
            item.Click += (_, _) => simulationControl.SetMachineFault(machine.Id, fault);
            machineMenu.DropDownItems.Add(item);
        }

        machineMenu.DropDownItems.Add(new ToolStripSeparator());
        machineMenu.DropDownItems.Add(new ToolStripMenuItem(UiText.MachineStateHeader) { Enabled = false });

        foreach (MachineState state in _stateOptions)
        {
            var item = new ToolStripMenuItem(UiText.DescribeMachineState(state)) { Checked = state == machine.State };
            item.Click += (_, _) => simulationControl.RequestMachineState(machine.Id, state);
            machineMenu.DropDownItems.Add(item);
        }

        return machineMenu;
    }
}
