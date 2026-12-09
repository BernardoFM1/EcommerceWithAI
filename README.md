# EcommerceWithAI

Projeto incremental para praticar construção de e-commerce com ASP.NET Core, PostgreSQL, testes de integração, Vue.js e IA. O escopo cresce por etapas; esta primeira entrega cobre catálogo simples, criação de pedido e disputa concorrente pelo estoque.

## Etapa 1: pedido e estoque

### Regra de negócio

- `POST /orders` cria um pedido para um produto e quantidade entre 1 e 99.
- A baixa é feita por um único `UPDATE` condicional no PostgreSQL (`stock >= quantidade`), dentro da mesma transação que grava o pedido.
- Se duas compras disputarem a última unidade, só uma atualização afeta a linha. Essa solicitação recebe `201 Created`; a outra recebe `409 Conflict`. Produto inexistente recebe `404`.
- O preço usado no pedido é copiado do produto no momento da compra. O cliente não informa o preço.
- A criação ainda não é idempotente: repetir uma solicitação válida pode criar outro pedido se ainda houver estoque. A próxima etapa tratará esse caso com chave de idempotência.

### API

- `GET /health` — verificação simples da API.
- `GET /products` — lista produtos e estoque atual. Três produtos de demonstração são inseridos quando o catálogo está vazio.
- `POST /orders` — corpo: `{"productId": 1, "quantity": 1}`.

### Rodar com Docker

Requer Docker Desktop em execução:

```powershell
docker compose up --build
```

API em `http://localhost:8080`; PostgreSQL exposto em `localhost:5432`. Para encerrar: `docker compose down`. Para também apagar os dados locais: `docker compose down -v`.

### Testar a disputa pela última unidade

O teste de integração usa PostgreSQL real em um container, inicia duas compras ao mesmo tempo e confere que uma ordem foi criada, o estoque chegou a zero e a outra tentativa foi recusada:

```powershell
dotnet test tests/Ecommerce.Api.Tests/Ecommerce.Api.Tests.csproj
```

O teste requer Docker Desktop em execução e imagens disponíveis. Para compilar sem rodar o teste, use `dotnet build src/Ecommerce.Api/Ecommerce.Api.csproj`; para compilar também o projeto de testes, use `dotnet build tests/Ecommerce.Api.Tests/Ecommerce.Api.Tests.csproj`.

### Estado técnico e validação

O schema inicial é criado pela API com `EnsureCreated` para manter a primeira etapa pequena. Antes de mudanças evolutivas de schema ou uso persistente além do protótipo, isso deve ser substituído por migrações versionadas do EF Core. A conexão local padrão é `Host=localhost;Port=5432;Database=ecommerce;Username=app;Password=app`; em execução via Compose ela aponta para o serviço `db`. As credenciais do Compose são somente para desenvolvimento local.

Próximas etapas planejadas: idempotência, interface Vue, integração delimitada com Gemini e pipeline simples de CI.
