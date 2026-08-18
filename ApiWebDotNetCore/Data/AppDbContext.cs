using ApiWebDotNetCore.Models;
using Microsoft.EntityFrameworkCore;

// Conexão com o banco de dados

namespace ApiWebDotNetCore.Data
{
    public class AppDbContext : DbContext
    {
        // Constructor that accepts DbContextOptions and passes them to the base DbContext class
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {

        }

        // Define a DbSet for the ProdutoModel
        public DbSet<ProdutoModel> Produtos { get; set; }
    }
}
