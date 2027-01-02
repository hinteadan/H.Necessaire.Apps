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
#if DEBUG
        const bool isDebug = true;
#else
        const bool isDebug = false;
#endif
        internal class DepsGroup : ImADependencyGroup
        {
            public void RegisterDependencies(ImADependencyRegistry dependencyRegistry)
            {
                dependencyRegistry.Register<ImAVersionProvider>(() => new EmbeddedResourceVersionProvider(typeof(Client.Routes).Assembly));
            }
        }

        internal class ServerSideApp : HRazorApp
        {
            public static readonly ServerSideApp Instance = new ServerSideApp().And(x => x.DependencyRegistry.Register<RuntimeConfig>(() => new RuntimeConfig
            {
                Values = [
                    "App".ConfigWith(
                        "Name".ConfigWith("H.Necessaire Admin WebApp API")
                        , "Copyright".ConfigWith("Copyright © {year}. H.Necessaire Admin WebApp by Hintea Dan Alexandru. All rights reserved. {version}")
                    )
                    , "IronMen".ConfigWith(
                        "FilePath".ConfigWith(Path.Combine("Secrets", "ironmen.json")),
                        "PassFilePath".ConfigWith(Path.Combine("Secrets", "ironmen.pass.json"))
                    )
                    , "Cryptography".ConfigWith(
                        "CaesarCipherKey".ConfigWithSecretFromEmbeddedResources("Cryptography.CaesarCipherKey.cfg.txt", typeof(Client.Routes).Assembly)
                    )
                    , "RavenDbConnections".ConfigWith(
                        "ClientCertificateFilePath".ConfigWithFilePath($"RavenDb.cert{(isDebug ? ".debug" : "")}.pfx", "Secrets")
                        , "ClientCertificatePassword".ConfigWithValueFromFile($"RavenDb.cert.pass{(isDebug ? ".debug" : "")}.cfg.txt", "Secrets")
                        , "DatabaseUrls".ConfigWith(
                            "DefaultUrl".ConfigWithValueFromFile($"RavenDb.url{(isDebug ? ".debug" : "")}.cfg.txt", "Secrets")
                        )
                        , "DatabaseNames".ConfigWith(
                            "Core".ConfigWithValueFromFile($"RavenDb.DBName.Core{(isDebug ? ".debug" : "")}.cfg.txt", "Secrets")
                            , "Default".ConfigWithValueFromFile($"RavenDb.DBName.Default{(isDebug ? ".debug" : "")}.cfg.txt", "Secrets")
                        )
                    )
                ],
            }));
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
