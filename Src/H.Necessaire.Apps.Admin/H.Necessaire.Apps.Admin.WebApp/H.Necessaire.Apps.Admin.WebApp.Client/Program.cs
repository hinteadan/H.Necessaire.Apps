using H.Necessaire.Operations.Versioning.Concrete;
using H.Necessaire.Runtime.Integration.BlazorWasm;
using H.Necessaire.Runtime.UI.Razor;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using System.Reflection;

namespace H.Necessaire.Apps.Admin.WebApp.Client
{
    internal class Program
    {
        internal class DepsGroup(IWebAssemblyHostEnvironment hostEnvironment) : ImADependencyGroup
        {
            static readonly Assembly mainAssembly = typeof(Program).Assembly;
            readonly string baseUrl = GetBaseUrl(hostEnvironment);
            public void RegisterDependencies(ImADependencyRegistry dependencyRegistry)
            {
                dependencyRegistry.WithHsBlazorWasm();
                dependencyRegistry.Register<ImAVersionProvider>(() => new EmbeddedResourceVersionProvider(mainAssembly));
                dependencyRegistry.Register<RuntimeConfig>(() => new RuntimeConfig
                {
                    Values = [
                        "App".ConfigWith(
                            "Name".ConfigWith("H.Necessaire Admin WebApp")
                            , "Copyright".ConfigWith("Copyright © {year}. H.Necessaire Admin WebApp by Hintea Dan Alexandru. All rights reserved. {version}")
                        )
                        , "HttpBaseUrl".ConfigWith($"{baseUrl}")
                        , "HttpApiBaseUrl".ConfigWith($"{baseUrl}/api")
                        , "Cryptography".ConfigWith(
                            "CaesarCipherKey".ConfigWithSecretFromEmbeddedResources("Cryptography.CaesarCipherKey.cfg.txt", mainAssembly)
                        )
                    ],
                });
            }

            static string GetBaseUrl(IWebAssemblyHostEnvironment hostEnvironment)
            {
                string baseUrl = hostEnvironment.BaseAddress;
                if (baseUrl.EndsWith("/"))
                    baseUrl = baseUrl.Substring(0, baseUrl.Length - 1);
                return baseUrl;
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
                    deps: reg => reg.Register<DepsGroup>(() => new DepsGroup(builder.HostEnvironment))
                );

            await builder.Build().RunAsync();
        }
    }
}
