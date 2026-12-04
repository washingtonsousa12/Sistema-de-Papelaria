using System.Globalization;
using PapelariaApp.UI;

namespace PapelariaApp;

static class Program
{
    [STAThread]
    static void Main()
    {
        var culture = CultureInfo.GetCultureInfo("pt-BR");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        ApplicationConfiguration.Initialize();
        Application.Run(new LoginForm());
    }
}