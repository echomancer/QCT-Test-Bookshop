
    using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NLog;

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

    namespace Bookstore
    {
        public class Program
        {
            public static void Main(string[] args)
            {
                var logger = NLog.LogManager.Setup().GetCurrentClassLogger();

                try
                {
                    var builder = WebApplication.CreateBuilder(args);

                    // Store configuration in static ConfigurationManager
                    ConfigurationManager.Configuration = builder.Configuration;

                    // Add connection strings from Web.config
                    builder.Configuration.GetSection("ConnectionStrings")["BookstoreDatabaseConnection"] =
                        builder.Configuration.GetConnectionString("BookstoreDatabaseConnection")
                        ?? "Server=(localdb)\\MSSQLLocalDB;Initial Catalog=BookStoreClassic;MultipleActiveResultSets=true;Integrated Security=SSPI;";

                    // Configure NLog
                    builder.Logging.ClearProviders();

                    // Add services to the container (formerly ConfigureServices)
                    builder.Services.AddControllersWithViews();

                    // Configure application settings from Web.config
                    builder.Services.Configure<AppSettings>(options =>
                    {
                        options.Environment = builder.Configuration["Environment"] ?? "Development";
                        options.ServicesAuthentication = builder.Configuration["Services/Authentication"] ?? "local";
                        options.ServicesDatabase = builder.Configuration["Services/Database"] ?? "local";
                        options.ServicesFileService = builder.Configuration["Services/FileService"] ?? "local";
                        options.ServicesImageValidationService = builder.Configuration["Services/ImageValidationService"] ?? "local";
                        options.ServicesLoggingService = builder.Configuration["Services/LoggingService"] ?? "local";
                        options.AuthenticationCognitoLocalClientId = builder.Configuration["Authentication/Cognito/LocalClientId"];
                        options.AuthenticationCognitoAppRunnerClientId = builder.Configuration["Authentication/Cognito/AppRunnerClientId"];
                        options.AuthenticationCognitoMetadataAddress = builder.Configuration["Authentication/Cognito/MetadataAddress"];
                        options.AuthenticationCognitoCognitoDomain = builder.Configuration["Authentication/Cognito/CognitoDomain"];
                        options.FilesBucketName = builder.Configuration["Files/BucketName"];
                        options.FilesCloudFrontDomain = builder.Configuration["Files/CloudFrontDomain"];
                    });

                    //Added Services

                    var app = builder.Build();

                    // Global exception handling middleware (replaces Application_Error)
                    app.UseExceptionHandler(errorApp =>
                    {
                        errorApp.Run(async context =>
                        {
                            var exceptionHandlerPathFeature = context.Features.Get<IExceptionHandlerPathFeature>();
                            var exception = exceptionHandlerPathFeature?.Error;

                            if (exception != null)
                            {
                                var nlogLogger = NLog.LogManager.GetCurrentClassLogger();
                                nlogLogger.Error(exception);
                            }

                            context.Response.StatusCode = 500;
                            await context.Response.WriteAsync("An error occurred.");
                        });
                    });

                    // Configure the HTTP request pipeline (formerly Configure method)
                    if (app.Environment.IsDevelopment())
                    {
                        app.UseDeveloperExceptionPage();
                    }
                    else
                    {
                        // Exception handler already configured above
                        // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                        app.UseHsts();
                    }

                    app.UseHttpsRedirection();
                    app.UseStaticFiles();

                    //Added Middleware

                    app.UseRouting();

                    app.UseAuthorization();

                    app.MapControllerRoute(
                        name: "default",
                        pattern: "{controller=Home}/{action=Index}/{id?}");

                    app.Run();
                }
                catch (Exception ex)
                {
                    logger.Error(ex, "Stopped program because of exception");
                    throw;
                }
                finally
                {
                    NLog.LogManager.Shutdown();
                }
            }
        }

        public class ConfigurationManager
        {
            public static IConfiguration Configuration { get; set; }
        }

        public class AppSettings
        {
            public string Environment { get; set; }
            public string ServicesAuthentication { get; set; }
            public string ServicesDatabase { get; set; }
            public string ServicesFileService { get; set; }
            public string ServicesImageValidationService { get; set; }
            public string ServicesLoggingService { get; set; }
            public string AuthenticationCognitoLocalClientId { get; set; }
            public string AuthenticationCognitoAppRunnerClientId { get; set; }
            public string AuthenticationCognitoMetadataAddress { get; set; }
            public string AuthenticationCognitoCognitoDomain { get; set; }
            public string FilesBucketName { get; set; }
            public string FilesCloudFrontDomain { get; set; }
        }
    }
