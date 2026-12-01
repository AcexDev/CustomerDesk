using CustomerDesk.Api.Data;
using CustomerDesk.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidation();
builder.AddCustomerDeskDb();
builder.Services.AddOpenApi();

var app = builder.Build();
app.MigrateDb();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "CustomerDesk API v1"));
}

app.MapCustomerEndpoints();

app.Run();
