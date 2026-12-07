using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<OrderDbContext>(o => o.UseSqlite("Data Source=orders.db"));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    db.Database.EnsureCreated();
    if (!db.Customers.Any())
    {
        db.Customers.Add(new Customer { Name = "Ada", Email = "ada@example.com", IsActive = true, CreatedAt = DateTime.UtcNow });
        db.SaveChanges();
    }
}

app.MapOrderEndpoints();
app.Run();