using System;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization.Metadata;
using Jobbr.Server.WebAPI.Model;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Jobbr.Server.WebAPI.Infrastructure
{
    /// <summary>
    /// Application startup.
    /// </summary>
    public class Startup
    {
        private readonly JobbrWebApiConfiguration _configuration;

        /// <summary>
        /// Initializes a new instance of the <see cref="Startup"/> class.
        /// </summary>
        /// <param name="configuration">Web API configuration.</param>
        public Startup(JobbrWebApiConfiguration configuration)
        {
            _configuration = configuration;
        }

        /// <summary>
        /// Configure application services.
        /// </summary>
        /// <param name="services">Service collection.</param>
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddMvc(o =>
            {
                o.Filters.Add(new ResponseCacheAttribute { NoStore = true, Location = ResponseCacheLocation.None });
            });

            services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.PropertyNamingPolicy = DefaultJsonOptions.Options.PropertyNamingPolicy;
                    options.JsonSerializerOptions.PropertyNameCaseInsensitive = DefaultJsonOptions.Options.PropertyNameCaseInsensitive;
                    options.JsonSerializerOptions.DefaultIgnoreCondition = DefaultJsonOptions.Options.DefaultIgnoreCondition;
                    options.JsonSerializerOptions.TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { RemoveTriggerTypeProperty } };
                });
        }

        /// <summary>
        /// Configure application builder.
        /// </summary>
        /// <param name="app">Application builder.</param>
        public void Configure(IApplicationBuilder app)
        {
            app.UsePathBase(new Uri(_configuration.BackendAddress).AbsolutePath);

            app.UseRouting();

            app.UseCors(options => options.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin());

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }

        private static void RemoveTriggerTypeProperty(JsonTypeInfo typeInfo)
        {
            if (typeof(JobTriggerDtoBase).IsAssignableFrom(typeInfo.Type) == false)
            {
                return;
            }

            var property = typeInfo.Properties.FirstOrDefault(p => (p.AttributeProvider as PropertyInfo)?.Name == nameof(JobTriggerDtoBase.TriggerType));

            if (property != null)
            {
                typeInfo.Properties.Remove(property);
            }
        }
    }
}
