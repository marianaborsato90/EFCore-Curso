using System.Collections.Immutable;
using System.Text.Json.Serialization;
using FuscaFilmes.API.DbContexts;
using FuscaFilmes.API.Entities;
using FuscaFilmes.API.Models;
using Humanizer;
using Microsoft.AspNetCore.Http.Json; //referencia para JsonOptions
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<Context>(        //Configuração para usar injeção de dependencia (class context recebe isso) (acessando o arquivo de config")
    options => options.UseSqlite(builder.Configuration["ConnectionStrings:FuscaFilmesStr"])
                    .LogTo(Console.WriteLine, LogLevel.Information)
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

app.MapGet("/diretores/agregacao{name}", (string name, Context context) =>   //utilizando o conceito de minimal APIs, end point
{
    //return context.Diretores
    //        .Include(diretor => diretor.Filmes)   
    //        //.Select(diretor => diretor.Name)
    //        .FirstOrDefault(diretor => diretor.Name.Contains(name))             
    //        ?? new Diretor {Id = 5555, Name ="Marina"};
    
    return context.Diretores
            .Include(diretor => diretor.Filmes)   //exemplos anteriores: usar OrderBy + Last || OrderByDescending + First
            .Select(diretor => diretor.Name)
            .FirstOrDefault()             //OrderBy || Descending x FirstDefault || LastDefault (precisam operar com um Orderby ex),
            ?? "Marina";
})
.WithOpenApi();

app.MapGet("/diretores/where/{id}", (int id,   
    Context context) =>   
{
    return context.Diretores
            .Include(diretor => diretor.Filmes)
            .Where(diretor => diretor.Id == id)
            .ToList();
}) 
.WithOpenApi();

app.MapGet("/filmes", (Context context) =>
{
    return context.Filmes
            .Include(filme => filme.Diretor)
            .OrderByDescending(filme => filme.Ano)  //OrderBy ou OrderByDescending
            .ThenBy(filme => filme.Titulo)       //ThenBy ou ThenByDescending   //IOrderedQueryable
            .ToList();
})
.WithOpenApi();

app.MapGet("/filmes/{id}", (int id,
    Context context) =>
{
    return context.Filmes
            .Where(filme => filme.Id == id)
            .Include(filme => filme.Diretor).ToList();
})
.WithOpenApi();

app.MapGet("/filmesEFFunctions/byName/{titulo}", (string titulo,
    Context context) =>
{
    //return context.Filmes
    //        .Where(filme => filme.Titulo.Contains(titulo))
    //        .Include(filme => filme.Diretor).ToList();

    return context.Filmes
            .Where(filme =>
                EF.Functions.Like(filme.Titulo, $"%titulo%")   //mais performático
            )
            .Include(filme => filme.Diretor).ToList();
})
.WithOpenApi();

app.MapGet("/filmesLinQ/byName/{titulo}", (string titulo,   
    Context context) =>
{
        return context.Filmes
                .Where(filme => filme.Titulo.Contains(titulo))
                .Include(filme => filme.Diretor).ToList();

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

app.MapDelete("/filmes/{filmeId}", (Context context, int filmeId) =>
{
    context.Filmes
        .Where(filme => filme.Id == filmeId)
        .ExecuteDelete<Filme>();
})
.WithOpenApi();

app.MapPatch("/filmesUpdate", (Context context, FilmeUpdate filmeUpdate) =>
{
    var filme = context.Filmes.Find(filmeUpdate.Id);

    if (filme == null)            //deve possuir um estado
    {
        return Results.NotFound("Filme não encontrado");
    }

    filme.Titulo = filmeUpdate.Titulo;
    filme.Ano = filmeUpdate.Ano;

    context.Filmes.Update(filme);
    context.SaveChanges();

    return Results.Ok($"Filme com ID {filmeUpdate.Id} atualizado com sucesso");
})
.WithOpenApi();

app.MapPatch("/filmesExecuteUpdate", (Context context, FilmeUpdate filmeUpdate) =>
{
    var linhasAfetadas = context.Filmes
        .Where(filme => filme.Id == filmeUpdate.Id)
        .ExecuteUpdate(setter => setter
            .SetProperty(f => f.Titulo, filmeUpdate.Titulo)
            .SetProperty(f => f.Ano, filmeUpdate.Ano)
        );

    if (linhasAfetadas > 0)
    {
        return Results.Ok($"Você teve um total de {linhasAfetadas} Linha(s) afetada(s)");
    }
    else
    {
        return Results.NoContent();
    }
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

