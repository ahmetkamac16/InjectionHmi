using InjectionHmi.Infrastructure;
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
        builder.Services.AddSingleton<MainForm>();

        return builder.Build();
    }
}
