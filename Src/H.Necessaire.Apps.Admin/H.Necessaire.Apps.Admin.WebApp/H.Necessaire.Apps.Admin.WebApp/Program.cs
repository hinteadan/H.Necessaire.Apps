using H.Necessaire.Apps.Admin.WebApp.Components;
using H.Necessaire.CLI;
using H.Necessaire.Operations.Versioning.Concrete;
using H.Necessaire.Runtime.CLI;
using H.Necessaire.Runtime.Integration.AspNetCore;
using H.Necessaire.Runtime.UI.Razor;

namespace H.Necessaire.Apps.Admin.WebApp
{
    public class Program
    {
        internal class DepsGroup : ImADependencyGroup
        {
            public void RegisterDependencies(ImADependencyRegistry dependencyRegistry)
            {
                dependencyRegistry.Register<ImAVersionProvider>(() => new EmbeddedResourceVersionProvider(typeof(Client.Routes).Assembly));
            }
        }

        internal class ServerSideApp : HRazorApp
        {
            public static readonly ServerSideApp Instance = new ServerSideApp();
        }

        public static async Task Main(string[] args)
        {
            args = args.ToNonEmptyArray();
            if ((Environment.UserInteractive || !args.IsEmpty()) && !(args?.FirstOrDefault()).Is("run"))
            {
                await new CliApp().WithEverything().With(x => x.Register<DepsGroup>(() => new DepsGroup())).Run();

                return;
            }

            var builder = WebApplication.CreateBuilder(args).WithHNecessaire(ServerSideApp.Instance.DependencyRegistry);

            // Add services to the container.
            builder.Services
                .WithHRazorRuntime<ServerSideApp>(ServerSideApp.Instance, deps: reg => reg.Register<DepsGroup>(() => new DepsGroup()))
                .AddRazorComponents()
                .AddInteractiveWebAssemblyComponents();

            var app = builder.Build().BindToHNecessaireAspNetRuntime(ServerSideApp.Instance.DependencyRegistry);

            app.ConfigureHNecessaireAspNetRuntime(app.Environment);

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
            }

            app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
            app.MapStaticAssets();
            app.MapRazorComponents<App>()
                .AddInteractiveWebAssemblyRenderMode()
                .AddAdditionalAssemblies(typeof(Client._Imports).Assembly);

            await app.RunAsync();
        }
    }
}
