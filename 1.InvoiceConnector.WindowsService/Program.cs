using InvoiceConnector.WindowsService;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWindowsService(options => options.ServiceName = "Chift Invoice Connector");
builder.Services.AddInvoiceConnector();

var host = builder.Build();
host.Run();
