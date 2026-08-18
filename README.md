# ApiWebDotNetCore

API REST de cadastro de produtos, construída em ASP.NET Core com Entity Framework Core e SQL Server.

> **Projeto de estudo.** O objetivo é aprender, na prática, como as peças de uma API .NET se encaixam: roteamento por controllers, injeção de dependência, mapeamento objeto-relacional, migrations e documentação OpenAPI. O código é comentado de forma deliberadamente extensa — os comentários registram dúvidas reais que surgiram durante o desenvolvimento e suas respostas. Não é um modelo de código de produção; veja [Limitações conhecidas](#limitações-conhecidas).

## Objetivo

Implementar um CRUD completo sobre uma única entidade (`Produto`), cobrindo o ciclo inteiro:

- Modelagem da entidade com validação por atributos
- Criação do schema no banco via migrations do EF Core
- Exposição das operações como endpoints HTTP com os verbos e códigos de status corretos
- Documentação interativa gerada automaticamente a partir do código

## Stack

| Componente | Versão | Papel |
|---|---|---|
| .NET | 10.0 | Runtime e SDK |
| ASP.NET Core | 10.0 | Framework web |
| Entity Framework Core | 10.0.11 | ORM e migrations |
| SQL Server 2025 | Developer Edition | Banco de dados |
| Scalar.AspNetCore | 2.16.20 | Interface de documentação da API |

### Dependências NuGet

```
Microsoft.AspNetCore.OpenApi          10.0.11
Microsoft.EntityFrameworkCore         10.0.11
Microsoft.EntityFrameworkCore.Design  10.0.11
Microsoft.EntityFrameworkCore.SqlServer 10.0.11
Microsoft.EntityFrameworkCore.Tools   10.0.11
Scalar.AspNetCore                     2.16.20
```

Uma observação sobre a documentação da API: a partir do .NET 9, o Swashbuckle (Swagger UI) deixou de vir nos templates de projeto. O pacote `Microsoft.AspNetCore.OpenApi`, que passou a ocupar seu lugar, **gera o documento OpenAPI** (o JSON que descreve os endpoints), mas não fornece interface visual. O Scalar cobre essa segunda parte. São papéis complementares, e não substitutos: `MapOpenApi()` publica o JSON e `MapScalarApiReference()` serve a interface que o consome.

## Estrutura

```
ApiWebDotNetCore/
├── Controllers/
│   └── ProdutoController.cs      Endpoints do CRUD
├── Data/
│   └── AppDbContext.cs           DbContext e mapeamento do DbSet
├── Migrations/                   Migrations geradas pelo EF Core
├── Models/
│   └── ProdutoModel.cs           Entidade Produto
├── Properties/
│   └── launchSettings.json       Perfis de execução e portas
├── appsettings.json              Connection string
└── Program.cs                    Composição da aplicação e pipeline HTTP
```

## Modelo de dados

A entidade `Produto` é mapeada para a tabela `Produtos`:

| Propriedade | Tipo C# | Coluna SQL | Observação |
|---|---|---|---|
| `Id` | `int` | `int IDENTITY(1,1)` | Chave primária, gerada pelo banco |
| `Nome` | `string` | `nvarchar(100)` | |
| `Descricao` | `string` | `nvarchar(500)` | |
| `QuantidadeEstoque` | `int` | `int` | |
| `CodigoDeBarras` | `string` | `nvarchar(13)` | Tamanho de um código EAN-13 |
| `Marca` | `string` | `nvarchar(60)` | |

Os tamanhos vêm dos atributos `[MaxLength]` em `ProdutoModel`. Sem eles, o EF Core geraria todas as colunas de texto como `nvarchar(max)` — o padrão quando o tamanho não é declarado. Isso funciona, mas tem custo real: colunas `max` não podem ser indexadas e são armazenadas fora da linha de dados.

Com o atributo `[ApiController]` presente no controller, esses mesmos `[MaxLength]` também passam a ser validados automaticamente nas requisições: um `Nome` com 200 caracteres é rejeitado com **400 Bad Request** antes de a execução chegar ao corpo da action.

## Conexão com o banco

A connection string fica em `appsettings.json`, na seção `ConnectionStrings`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "server=localhost; database=WebApiDotNetCore; trusted_connection=true; trustservercertificate=true"
  }
}
```

O registro do contexto acontece em `Program.cs`:

```csharp
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});
```

Os parâmetros, um a um:

- **`server=localhost`** — instância padrão do SQL Server (`MSSQLSERVER`) na máquina local. Uma instância nomeada exigiria a forma `localhost\SQLEXPRESS`.
- **`trusted_connection=true`** — autenticação integrada do Windows. O usuário logado no sistema é usado para autenticar no banco, sem senha na connection string.
- **`trustservercertificate=true`** — necessário em ambiente local. A partir do `Microsoft.Data.SqlClient` 4.0, a criptografia da conexão passou a ser exigida por padrão, e o certificado de uma instalação local é autoassinado, portanto não confiável para o Windows. Sem esse parâmetro, a conexão falha com erro de cadeia de certificados.

## Como executar

**Pré-requisitos:** SDK do .NET 10 e uma instância local do SQL Server.

1. Clonar o repositório e entrar na pasta do projeto.

2. Ajustar `server` e `database` em `appsettings.json`, se a sua instância for diferente.

3. Criar o banco e o schema aplicando as migrations:

```bash
dotnet ef database update
```

Pelo Console do Gerenciador de Pacotes do Visual Studio, o equivalente é `Update-Database`.

4. Executar a API:

```bash
dotnet run
```

Endereços definidos em `launchSettings.json`:

- HTTP — `http://localhost:5129`
- HTTPS — `https://localhost:7059`

5. Abrir a documentação interativa em `/scalar/v1`, onde é possível disparar requisições para todos os endpoints:

```
https://localhost:7059/scalar/v1
```

O documento OpenAPI puro fica em `/openapi/v1.json`. Ambos são registrados apenas no ambiente de desenvolvimento.

## Endpoints

Rota base: `/api/Produto`

| Verbo | Rota | Ação | Sucesso | Erro |
|---|---|---|---|---|
| `GET` | `/api/Produto` | Lista todos os produtos | `200 OK` | — |
| `GET` | `/api/Produto/{id}` | Busca um produto por Id | `200 OK` | `404 Not Found` |
| `POST` | `/api/Produto` | Cria um produto | `201 Created` | `400 Bad Request` |
| `PUT` | `/api/Produto/{id}` | Atualiza um produto | `204 No Content` | `404 Not Found` |
| `DELETE` | `/api/Produto/{id}` | Remove um produto | `204 No Content` | `404 Not Found` |

### Exemplo — criação

```http
POST /api/Produto
Content-Type: application/json

{
  "nome": "Mouse Gamer",
  "descricao": "Mouse óptico com 6 botões programáveis",
  "quantidadeEstoque": 50,
  "codigoDeBarras": "9876543210987",
  "marca": "Logitech"
}
```

Resposta:

```http
HTTP/1.1 201 Created
Location: https://localhost:7059/api/Produto/1

{
  "id": 1,
  "nome": "Mouse Gamer",
  "descricao": "Mouse óptico com 6 botões programáveis",
  "quantidadeEstoque": 50,
  "codigoDeBarras": "9876543210987",
  "marca": "Logitech"
}
```

O `Id` não é enviado na requisição — é gerado pelo banco. A criação responde `201 Created` (e não `200 OK`) acompanhado do cabeçalho `Location`, que informa ao cliente a URL onde o recurso recém-criado pode ser consultado.

## Limitações conhecidas

Pontos em que o projeto se afasta de forma consciente do que se faria em uma API de produção. Estão documentados por serem justamente o próximo passo do aprendizado:

- **Ausência de DTOs.** Os endpoints recebem e devolvem a entidade `ProdutoModel` diretamente. Isso acopla o contrato público da API ao modelo de persistência e abre espaço para *over-posting* — no `PUT`, por exemplo, o cliente pode enviar no corpo um `Id` diferente do informado na rota.
- **Operações síncronas.** `ToList()`, `Find()` e `SaveChanges()` bloqueiam a thread enquanto aguardam o banco. As versões assíncronas (`ToListAsync()`, `FindAsync()`, `SaveChangesAsync()`) são o padrão em APIs reais, por liberarem a thread durante a espera de I/O.
- **Acesso a dados direto no controller.** Não há camada de serviço ou repositório: o `DbContext` é consumido dentro das actions. Aceitável em um CRUD de uma entidade, insustentável conforme as regras de negócio crescem.
- **Sem tratamento global de exceções.** Uma falha de banco resulta em `500` sem resposta padronizada.
- **Sem testes automatizados.**
- **Sem autenticação ou autorização.** `UseAuthorization()` está no pipeline, mas nenhum endpoint é protegido.
