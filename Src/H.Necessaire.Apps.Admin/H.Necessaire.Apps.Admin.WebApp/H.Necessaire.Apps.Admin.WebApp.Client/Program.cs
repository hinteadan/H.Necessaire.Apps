using H.Necessaire.Operations.Versioning.Concrete;
using H.Necessaire.Runtime.UI.Razor;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace H.Necessaire.Apps.Admin.WebApp.Client
{
    internal class Program
    {
        internal class DepsGroup : ImADependencyGroup
        {
            public void RegisterDependencies(ImADependencyRegistry dependencyRegistry)
            {
                dependencyRegistry.Register<ImAVersionProvider>(() => new EmbeddedResourceVersionProvider(typeof(Program).Assembly));
            }
        }

        internal class ClientSideApp : HRazorApp
        {
            public static readonly ClientSideApp Instance = new ClientSideApp();
        }

        static async Task Main(string[] args)
        {
            var builder = WebAssemblyHostBuilder.CreateDefault(args);

            builder
                .Services
                .WithHRazorRuntime<ClientSideApp>(
                    ClientSideApp.Instance,
                    isHttpClientCooklessCertless: true,
                    deps: reg => reg.Register<DepsGroup>(() => new DepsGroup())
                );

            await builder.Build().RunAsync();
        }
    }
}
