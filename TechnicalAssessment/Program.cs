using FluentValidation;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using TechnicalAssessment.Contracts;
using TechnicalAssessment.Data;
using TechnicalAssessment.Endpoints;
using TechnicalAssessment.Notifications;
using TechnicalAssessment.Options;
using TechnicalAssessment.Payments;
using TechnicalAssessment.Services;
using TechnicalAssessment.Validation;
using TechnicalAssessment.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<PaymentOptions>()
    .Bind(builder.Configuration.GetSection(PaymentOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<SmtpOptions>()
    .Bind(builder.Configuration.GetSection(SmtpOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var connectionString = builder.Configuration.GetConnectionString("OrdersDb")
    ?? throw new InvalidOperationException("Connection string 'OrdersDb' is not configured.");

builder.Services.AddSingleton<IDbConnectionFactory>(new SqlConnectionFactory(connectionString));
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();

builder.Services.AddHttpClient<CreditCardPaymentStrategy>(ConfigureCreditCardClient);
builder.Services.AddHttpClient<PayPalPaymentStrategy>(ConfigurePayPalClient);

builder.Services.AddTransient<IPaymentStrategy>(sp => sp.GetRequiredService<CreditCardPaymentStrategy>());
builder.Services.AddTransient<IPaymentStrategy>(sp => sp.GetRequiredService<PayPalPaymentStrategy>());
builder.Services.AddTransient<IPaymentStrategy, BankTransferPaymentStrategy>();
builder.Services.AddScoped<IPaymentStrategyResolver, PaymentStrategyResolver>();

builder.Services.AddScoped<IOrderNotifier, SmtpOrderNotifier>();

builder.Services.AddScoped<IOrderService, OrderService>();

builder.Services.AddScoped<IValidator<ProcessOrderRequest>, ProcessOrderRequestValidator>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddOpenApi(options => options.AddSchemaTransformer<DecimalSchemaTransformer>());

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.MapGet("/", () => Results.Redirect("/scalar/v1"));
}
else
{
    app.MapGet("/", () => "Order Processor API");
}

app.MapOrderEndpoints();
app.MapMockPaymentEndpoints();

app.Run();

static void ConfigureCreditCardClient(IServiceProvider sp, HttpClient client)
{
    var options = sp.GetRequiredService<IOptions<PaymentOptions>>().Value;
    client.BaseAddress = new Uri(options.CreditCardChargeUrl);
    client.Timeout = TimeSpan.FromSeconds(options.RequestTimeoutSeconds);
}

static void ConfigurePayPalClient(IServiceProvider sp, HttpClient client)
{
    var options = sp.GetRequiredService<IOptions<PaymentOptions>>().Value;
    client.BaseAddress = new Uri(options.PayPalChargeUrl);
    client.Timeout = TimeSpan.FromSeconds(options.RequestTimeoutSeconds);
}

public partial class Program;
