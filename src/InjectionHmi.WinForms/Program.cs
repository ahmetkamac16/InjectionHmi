using InjectionHmi.Core.Common;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Infrastructure;
using InjectionHmi.WinForms.Hosting;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Presenters;
using InjectionHmi.WinForms.Screens;
using InjectionHmi.WinForms.Shell;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InjectionHmi.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        using IHost host = CreateHost();

        if (!IsDatabaseReady(host.Services))
        {
            return;
        }

        host.Start();

        MainForm mainForm = host.Services.GetRequiredService<MainForm>();
        Application.Run(mainForm);

        // Giriş noktasında senkronizasyon bağlamı olmadığı için burada beklemek güvenlidir.
        // Arka plan servislerinin düzgün kapanması için host durdurulur.
        host.StopAsync().GetAwaiter().GetResult();
    }

    /// <summary>
    /// Composition root: tüm servisler burada kaydedilir.
    /// </summary>
    private static IHost CreateHost()
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory,
        });

        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddHostedService<SynchronizationHostedService>();
        builder.Services.AddHostedService<SimulationHostedService>();
        builder.Services.AddHostedService<AlarmMonitorHostedService>();
        builder.Services.AddSingleton<UserSessionContext>();

        // Ekranlar ve presenter'lar
        builder.Services.AddSingleton<AlarmAcknowledgementPresenter>();
        builder.Services.AddSingleton<MachineDetailPresenter>();
        builder.Services.AddSingleton<ShiftKpiPresenter>();
        builder.Services.AddSingleton<ProductionStatusPresenter>();
        builder.Services.AddSingleton<OperatorStationPresenter>();
        builder.Services.AddSingleton<LoginPresenter>();
        builder.Services.AddSingleton<UserAdministrationPresenter>();
        builder.Services.AddSingleton<OverviewScreen>();
        builder.Services.AddSingleton<MachineDetailScreen>();
        builder.Services.AddSingleton<OperatorStationScreen>();
        builder.Services.AddSingleton<AlarmSummaryScreen>();
        builder.Services.AddSingleton<LoginScreen>();
        builder.Services.AddSingleton<InitialSetupScreen>();
        builder.Services.AddSingleton<UserAdministrationScreen>();
        builder.Services.AddSingleton<MainForm>();

        return builder.Build();
    }

    /// <summary>
    /// Veritabanı kullanıma hazır değilse kullanıcıya nedenini gösterir.
    /// </summary>
    private static bool IsDatabaseReady(IServiceProvider services)
    {
        IDatabaseStartupCheck startupCheck = services.GetRequiredService<IDatabaseStartupCheck>();

        // Uygulama henüz açılmadığı için burada beklemek arayüzü kilitlemez.
        Result result = startupCheck.CheckAsync(CancellationToken.None).GetAwaiter().GetResult();

        if (result.IsSuccess)
        {
            return true;
        }

        MessageBox.Show(
            UiText.DescribeStartupError(result.Error),
            UiText.StartupErrorTitle,
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);

        return false;
    }
}
