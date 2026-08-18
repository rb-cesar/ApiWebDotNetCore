using ApiWebDotNetCore.Data;
using ApiWebDotNetCore.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ApiWebDotNetCore.Controllers
{
    // [Route("api/[controller]")] define o prefixo do caminho de TODAS as actions desta classe.
    // O token [controller] é trocado pelo nome da classe sem o sufixo "Controller" >> "api/Produto".
    //
    // [ApiController] liga um conjunto de comportamentos automáticos. O mais relevante aqui é a
    // validação de modelo: corpo ausente, JSON malformado ou violação de [MaxLength] são convertidos
    // em 400 Bad Request pelo framework ANTES de a execução entrar no método.
    [Route("api/[controller]")]
    [ApiController]
    public class ProdutoController : ControllerBase
    {
        // Injeção de dependência. O AppDbContext é registrado em Program.cs (AddDbContext) e o
        // ASP.NET Core cria uma instância nova a cada requisição, entregando-a por este construtor.
        private readonly AppDbContext _context;
        public ProdutoController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public ActionResult<List<ProdutoModel>> BuscarProdutos()
        {
            var produtos = _context.Produtos.ToList();
            return Ok(produtos);
        }

        [HttpGet("{id}")]
        // [Route("{id}")] >> Outra forma de adicionar params. Não sei dizer qual dos dois é a convenção.
        //
        // R: A convenção atual é [HttpGet("{id}")] — a que já está em uso.
        //    A diferença não é apenas de estilo: [Route] define SOMENTE o caminho, sem dizer nada
        //    sobre o verbo HTTP. Um [Route("{id}")] sozinho faria a action responder a qualquer
        //    verbo (GET, POST, DELETE...). [HttpGet("{id}")] declara as duas coisas de uma vez.
        //    O par [HttpGet] + [Route("{id}")] também funciona, mas gasta duas linhas para dizer
        //    o mesmo. O [Route] sozinho segue tendo uso legítimo no topo da classe, para o prefixo.
        public ActionResult<ProdutoModel> BuscarProdutoPorId(int id)
        {
            var produto = _context.Produtos.Find(id);

            // Validação simples
            if (produto == null)
            {
                return NotFound("Registro não localizado");
            }

            return Ok(produto);
        }


        [HttpPost]
        public ActionResult<ProdutoModel> CriarProduto(ProdutoModel produtoModel)
        {
            // Validação simples de novo produto.
            //
            // R: Esta verificação é praticamente inalcançável. Por causa do [ApiController] no topo
            //    da classe, um corpo nulo ou inválido já teria virado 400 Bad Request antes daqui.
            //    Não faz mal manter, mas saiba que os [MaxLength] do ProdutoModel já são aplicados
            //    automaticamente pelo framework, de graça.
            if (produtoModel == null)
            {
                return BadRequest("Ocorreu um erro na solicitação!");
            }

            // Adicionar em memória e salvar no banco.
            // Não sei o porquê de adicionar e salvar. Na minha mente as duas ações são uma só.
            //
            // R: São operações de naturezas diferentes, e a separação é proposital.
            //
            //    Add() NÃO toca no banco. Ele apenas registra o objeto no change tracker do EF
            //    — uma lista em memória de alterações pendentes — marcando-o como "Added".
            //    Nenhum SQL é executado nesse momento.
            //
            //    SaveChanges() é quem abre uma transação, traduz tudo que está pendente em SQL,
            //    envia ao servidor e confirma.
            //
            //    O ganho aparece com mais de uma operação: dois Add e um Remove seguidos de um
            //    único SaveChanges viram UMA transação e UMA ida ao banco — ou tudo funciona, ou
            //    nada é gravado. Se SaveChanges estivesse embutido no Add, seriam três viagens de
            //    rede e três transações independentes; uma falha no meio deixaria o banco
            //    inconsistente.
            //
            //    Consequência prática importante aqui: antes do SaveChanges, produtoModel.Id vale 0.
            //    O Id é gerado pelo SQL Server (coluna IDENTITY) e só depois o EF lê o valor gerado
            //    e preenche o objeto de volta. É por isso que o CreatedAtAction, mais abaixo,
            //    funciona — ele vem DEPOIS do SaveChanges. Invertido, geraria uma URL com id=0.
            _context.Produtos.Add(produtoModel);
            _context.SaveChanges();

            // Não sei por que chamar o método assim.
            // Não conheço o uso do "new { chave = valor }", é uma classe?
            // Variável "produtoModel" como terceiro argumento, porquê? Não era só retornar "OK(produtoModel)"?
            //
            // R1: "new { id = ... }" é um TIPO ANÔNIMO — e sim, é uma classe de verdade, só que sem
            //     nome. O compilador gera nos bastidores uma classe com uma propriedade somente
            //     leitura chamada "id". Ela existe no assembly compilado, mas não há nome que se
            //     possa escrever no código, e por isso esse tipo de objeto exige "var".
            //     Serve para punhados de pares chave/valor descartáveis, em que criar uma classe
            //     nomeada seria exagero.
            //
            //     Aqui ele funciona como saco de valores de rota: o ASP.NET Core precisa montar a
            //     URL do endpoint BuscarProdutoPorId, que tem um parâmetro {id} na rota. O NOME da
            //     propriedade precisa bater com o nome do parâmetro da rota — "new { produtoId = ... }"
            //     não conseguiria montar a URL.
            //
            // R2: Ok(produtoModel) funcionaria, mas devolveria 200 OK, que significa apenas
            //     "deu certo". CreatedAtAction devolve 201 Created — "deu certo E criei um recurso
            //     novo" — mais um cabeçalho Location apontando para onde o recurso agora vive:
            //
            //         HTTP/1.1 201 Created
            //         Location: https://localhost:7059/api/Produto/4
            //
            //     Para um cliente da API (front-end, app) isso é informação padronizada e útil:
            //     ele sabe que houve criação e sabe onde buscar aquilo depois.
            //
            //     Os três argumentos são:
            //       1o  nameof(BuscarProdutoPorId)      >> qual action sabe buscar esse recurso
            //       2o  new { id = produtoModel.Id }    >> os valores para montar a URL dela
            //       3o  produtoModel                    >> o CORPO da resposta
            //
            //     Ou seja, o terceiro argumento é exatamente o que Ok(produtoModel) faria. O
            //     CreatedAtAction não substitui isso: ele ACRESCENTA o status correto e o Location
            //     por cima. O cliente recebe o produto já com o Id preenchido, sem segunda requisição.
            //
            // R3: nameof(BuscarProdutoPorId) em vez da string "BuscarProdutoPorId" — os dois
            //     compilam igual, mas nameof é verificado pelo compilador. Renomeando o método, a
            //     string literal continuaria compilando e quebraria só em tempo de execução.
            return CreatedAtAction(nameof(BuscarProdutoPorId), new { id = produtoModel.Id }, produtoModel);
        }

        [HttpPut("{id}")]
        public ActionResult<ProdutoModel> EditarProduto(ProdutoModel produtoModel, int id)
        {
            var produto = _context.Produtos.Find(id);

            if (produto == null)
            {
                return NotFound("Registro não localizado");
            }

            // Não tem um jeito melhor de fazer isso? É verboso demais
            //
            // R: Tem, e a verbosidade cresce junto com o número de propriedades. Três caminhos,
            //    do mais simples ao mais estruturado:
            //
            //    1) O próprio EF copia tudo de uma vez, casando as propriedades pelo nome:
            //
            //           _context.Entry(produto).CurrentValues.SetValues(produtoModel);
            //
            //       Uma linha no lugar de cinco. Cuidado: ele também copiaria o Id se o cliente
            //       mandasse um no corpo — ver a observação sobre DTO logo abaixo.
            //
            //    2) Uma biblioteca de mapeamento (AutoMapper, Mapperly) quando houver muitas
            //       classes e o mapeamento virar repetitivo em todo o projeto.
            //
            //    3) O caminho recomendado em API real: receber um DTO (ex.: ProdutoUpdateDto) em
            //       vez da própria entidade. Hoje este método aceita um ProdutoModel completo, o
            //       que permite ao cliente enviar no corpo um Id diferente do Id da rota — problema
            //       conhecido como over-posting. Um DTO expõe apenas os campos que podem ser
            //       alterados e elimina a ambiguidade.
            //
            //    Manter a cópia manual, como está, é perfeitamente legítimo para aprender: deixa
            //    explícito quais campos são atualizados.
            produto.Nome = produtoModel.Nome;
            produto.Descricao = produtoModel.Descricao;
            produto.Marca = produtoModel.Marca;
            produto.QuantidadeEstoque = produtoModel.QuantidadeEstoque;
            produto.CodigoDeBarras = produtoModel.CodigoDeBarras;


            // Atualizando em memória e salvando
            //
            // R: O Update() aqui é redundante. A variável "produto" veio de Find(), então já está
            //    sendo rastreada pelo change tracker; o EF detecta sozinho quais propriedades
            //    mudaram e um SaveChanges() puro bastaria. O Update() é necessário apenas para
            //    entidades "desanexadas" — objetos criados à mão ou vindos de outro contexto, que
            //    o EF ainda não conhece. Deixar não causa erro: apenas marca o objeto inteiro como
            //    modificado, em vez de só os campos alterados.
            _context.Produtos.Update(produto);
            _context.SaveChanges();

            // NoContent() devolve 204 — "deu certo, e não há corpo para retornar". É a resposta
            // convencional de um PUT bem-sucedido. Note que o tipo declarado é
            // ActionResult<ProdutoModel>, mas nenhum ProdutoModel é devolvido; não é erro, apenas
            // uma incoerência de assinatura. ActionResult (sem o genérico) descreveria melhor
            // este método e o DeletarProduto.
            return NoContent();
        }

        [HttpDelete("{id}")]
        public ActionResult<ProdutoModel> DeletarProduto(int id)
        {
            var produto = _context.Produtos.Find(id);

            if (produto == null)
            {
                return NotFound("Resgistro não localizado!");
            }

            _context.Produtos.Remove(produto);
            _context.SaveChanges();

            return NoContent();
        }
    }
}
