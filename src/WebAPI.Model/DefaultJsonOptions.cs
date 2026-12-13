using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Jobbr.Server.WebAPI.Model
{
    /// <summary>
    /// Static class for containing the default options for JSON.
    /// </summary>
    public static class DefaultJsonOptions
    {
        /// <summary>
        /// Default options for JSON.
        /// </summary>
        public static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNameCaseInsensitive = true,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { RemoveTriggerTypeProperty } }
        };

        // The type discriminator of JobTriggerDtoBase already is "triggerType". Since .NET 10, System.Text.Json
        // refuses polymorphic types whose derived types have a property with the same name.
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
