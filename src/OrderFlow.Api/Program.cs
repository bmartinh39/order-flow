var builder = WebApplication.CreateBuilder(args);

builder.Services.AddTransient<TransientOp>();
builder.Services.AddScoped<ScopedOp>();
builder.Services.AddSingleton<SingletonOp>();

var app = builder.Build();

// Each type is asked for TWICE in the same request.
app.MapGet("/lifetimes", (TransientOp t1, TransientOp t2,
                          ScopedOp s1, ScopedOp s2,
                          SingletonOp g1, SingletonOp g2) => new
{
    transient = new[] { t1.Id, t2.Id },
    scoped    = new[] { s1.Id, s2.Id },
    singleton = new[] { g1.Id, g2.Id },
});

app.Run();

abstract class Operation { 
    public string Id { get; } = Guid.NewGuid().ToString()[..8]; 
}

sealed class TransientOp : Operation;
sealed class ScopedOp    : Operation;
sealed class SingletonOp : Operation;


