using System.ComponentModel.DataAnnotations;

namespace ApiWebDotNetCore.Models
{
    public class ProdutoModel
    {
        public int Id { get; set; }

        [MaxLength(100)]
        public string Nome { get; set; } = string.Empty;

        [MaxLength(500)]
        public string Descricao { get; set; } = string.Empty;
        public int QuantidadeEstoque { get; set; }

        [MaxLength(13)]
        public string CodigoDeBarras { get; set; } = string.Empty;

        [MaxLength(60)]
        public string Marca { get; set; } = string.Empty;
    }
}
