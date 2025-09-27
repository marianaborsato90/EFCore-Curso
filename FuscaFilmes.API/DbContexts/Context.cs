using System;
using FuscaFilmes.API.Entities;
using Microsoft.EntityFrameworkCore;

namespace FuscaFilmes.API.DbContexts;

public class Context(DbContextOptions<Context> options) : DbContext(options) //class recebe a configuração para o context de Program.cs
{
     public DbSet<Filme> Filmes { get; set; }
    public DbSet<Diretor> Diretores { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Diretor>()
        .HasMany(e => e.Filmes)
        .WithOne(e => e.Diretor)
        .HasForeignKey(e => e.DiretorId)
        .IsRequired();
    }
}
