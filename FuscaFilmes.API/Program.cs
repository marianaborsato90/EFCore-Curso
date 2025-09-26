using System.Text.Json.Serialization;
using FuscaFilmes.API.DbContexts;
using FuscaFilmes.API.Entities;
using Microsoft.AspNetCore.Http.Json; //referencia para JsonOptions
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<Context>(        //Configuração para usar injeção de dependencia (class context recebe isso) (acessando o arquivo de config")
    options => options.UseSqlite(builder.Configuration["ConnectionStrings:FuscaFilmesStr"])   
);

//using (var context = new Context())
//{
//  context.Database.EnsureCreated();
//}

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<JsonOptions>(options =>
{
    options.SerializerOptions.AllowTrailingCommas = true; //problema sobre a virgula
    options.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles ; //problema sobre o clico "infinito" de diretor e filmes
});


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();


// abaixo tiramos o 'using var context = new Context();' de todos os end points, pois realizamos a injection 'Context context'
app.MapGet("/diretores", (Context context) =>   //isso é bo porque evitamos de ficar instanciando toda vez o new conext, assim usando injeção de dependencia
{
    return context.Diretores.Include(diretor => diretor.Filmes).ToList();
}) 
.WithOpenApi();

app.MapPost("/diretores", (Context context, Diretor diretor) =>
{
    context.Diretores.Add(diretor);
    context.SaveChanges();
})
.WithOpenApi();


app.MapPut("/diretores/{diretorId}", (Context context, int diretorId, Diretor diretorNovo) =>
{
    var diretor = context.Diretores.Find(diretorId);

    if (diretor != null)
    {
        diretor.Name = diretorNovo.Name;   // como o put é uma modificação, tecnicamente é o último obj pelo novo
        if (diretorNovo.Filmes.Count > 0)
        {
            diretor.Filmes.Clear();  //é mais fácil limpar todos e depois ir adicionado com o add como embaixo
            foreach (var filme in diretorNovo.Filmes)
            {
                diretor.Filmes.Add(filme);
            }
        }
    }

    context.SaveChanges();
})
.WithOpenApi();


app.MapDelete("/diretores/{diretorId}", (Context context, int diretorId) =>
{
    var diretor = context.Diretores.Find(diretorId);  //encontrar o diretorId, primeiro vc encontra no banco o elemento para deletar

    if (diretor != null)
        context.Diretores.Remove(diretor);

    context.SaveChanges();
})
.WithOpenApi();


app.Run();

