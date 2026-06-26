using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace TechnicalAssessment.Web;

public sealed class DecimalSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        // OpenAPI has no "decimal" numeric format, so the generator labels decimal as
        // "double". That's misleading for money - this swaps it for an honest "decimal".
        var type = context.JsonTypeInfo.Type;
        if (type == typeof(decimal) || type == typeof(decimal?))
        {
            schema.Format = "decimal";
        }

        return Task.CompletedTask;
    }
}
