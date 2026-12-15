using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MultiTenant.ApiCore.Swagger
{
    internal class SwaggerDefaultValues : IOperationFilter
    {
        /// <summary>
        /// Applies API version metadata (deprecation, defaults, required flags) to the generated operation.
        /// </summary>
        /// <param name="operation">The operation to apply the filter to.</param>
        /// <param name="context">The current operation filter context.</param>
        public void Apply(
            OpenApiOperation operation,
            OperationFilterContext context)
        {
            var apiDescription = context.ApiDescription;

            operation.Deprecated |= apiDescription.IsDeprecated;

            foreach (var responseType in apiDescription.SupportedResponseTypes)
            {
                var responseKey = responseType.IsDefaultResponse ? "default" : responseType.StatusCode.ToString();

                if (operation.Responses is null
                    || !operation.Responses.TryGetValue(responseKey, out var response)
                    || response.Content is null)
                {
                    continue;
                }

                foreach (var contentType in response.Content.Keys.ToList())
                {
                    if (!responseType.ApiResponseFormats.Any(x => x.MediaType == contentType))
                    {
                        response.Content.Remove(contentType);
                    }
                }
            }

            if (operation.Parameters is null)
            {
                return;
            }

            foreach (var parameter in operation.Parameters.OfType<OpenApiParameter>())
            {
                var description = apiDescription.ParameterDescriptions.FirstOrDefault(p => p.Name == parameter.Name);

                if (description is null)
                {
                    continue;
                }

                parameter.Description ??= description.ModelMetadata?.Description;

                if (parameter.Schema is OpenApiSchema schema
                    && schema.Default is null
                    && description.DefaultValue is not null
                    && description.ModelMetadata is not null)
                {
                    var json = JsonSerializer.Serialize(description.DefaultValue, description.ModelMetadata.ModelType);
                    schema.Default = JsonNode.Parse(json);
                }

                parameter.Required |= description.IsRequired;
            }
        }
    }
}
