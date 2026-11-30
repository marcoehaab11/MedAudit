using System.Globalization;
using DentalClinic.Application;
using DentalClinic.Infrastructure;
using DentalClinic.Worker;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "DentalClinic.Worker")
    .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture)
    .CreateLogger();

builder.Services.AddSerilog();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<Worker>();
builder.Services.AddHostedService<NotificationOutboxProcessorHost>();
builder.Services.AddHostedService<BookingReminderHost>();
builder.Services.AddHostedService<ClinicOperationsAlertHost>();
builder.Services.AddHostedService<FixedExpenseHost>();
builder.Services.AddScoped<DentalClinic.Infrastructure.Services.MonthlyFinancialReportIssuer>();
builder.Services.AddHostedService<MonthlyFinancialReportHost>();

var host = builder.Build();
await DentalClinic.Infrastructure.Persistence.DatabaseSecurityBootstrap.VerifyRuntimeAsync(host.Services);
await host.RunAsync();
