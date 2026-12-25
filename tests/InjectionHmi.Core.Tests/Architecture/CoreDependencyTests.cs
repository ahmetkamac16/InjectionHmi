using System.Reflection;
using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Tests.Architecture;

/// <summary>
/// Bağımlılık kuralını korur: Core hiçbir dış katmana ve altyapı kütüphanesine bağlanamaz.
/// </summary>
public sealed class CoreDependencyTests
{
    [Theory]
    [InlineData("InjectionHmi.Infrastructure")]
    [InlineData("InjectionHmi.WinForms")]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.Data.SqlClient")]
    [InlineData("System.Windows.Forms")]
    public void CoreAssembly_DoesNotReference_ForbiddenAssembly(string forbiddenAssemblyPrefix)
    {
        AssemblyName[] referencedAssemblies = typeof(IClock).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(
            referencedAssemblies,
            assembly => assembly.Name is not null
                && assembly.Name.StartsWith(forbiddenAssemblyPrefix, StringComparison.Ordinal));
    }
}
