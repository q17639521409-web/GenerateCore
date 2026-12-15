# GenerateCore

基于 CoreFrameWebAPI 的**微服务项目生成器**：输入项目名 + 数据库地址，一键产出可运行的 .NET 9 Web API 服务骨架（Domain / Application / WebApi 三层 + 领域事件 + PostgreSQL + Swagger）。

## 组成

| 目录 | 内容 |
|---|---|
| `templates/gcore-api` | `dotnet new` 服务骨架模板（完整 DemoService 骨架，参数化项目名/连接串/端口/测试/认证开关） |
| `src/GenerateCore.Cli` | `gcore` 命令行工具（一键生成、服务内增量生成、PG 逆向实体） |
| `docs/` | 设计文档与实现规格 |

框架本体（DDD 基类、进程内事件总线、工作区单元事件派发、跨服务 HTTP 发布）在 **CoreFrameWebAPI** 仓库，作为 NuGet 包被生成的项目引用。

## 安装模板

```bash
dotnet new install <本仓库路径>/templates/gcore-api
```

## 生成一个服务

```bash
# 方式一：gcore CLI（推荐，自动分配端口、随机生成 JWT Secret、写入端口登记表）
dotnet run --project src/GenerateCore.Cli -- new OrderService \
  -d "PORT=5432;DATABASE=order_db;HOST=localhost;USER ID=order;PASSWORD=pwd"

# SQLite 版本
dotnet run --project src/GenerateCore.Cli -- new OrderService \
  -d "DataSource=order.db" -t sqlite
  
dotnet run --project src/GenerateCore.Cli -- new TESTWEBAPI `
  -o "C:\Achong\M\Project\Del\TESTWEBAPI" `
  -d "DataSource=C:\Achong\M\Project\GitHub\Demo\demo\MyTool\DBOperator\user_log.db" `
  -t sqlite

# 方式二：直接用模板
dotnet new gcore-api -n OrderService \
  -db "PORT=5432;DATABASE=order_db;HOST=localhost;USER ID=order;PASSWORD=pwd" \
  -p 19110

# 模板的 SQLite 版本（--dbType 2）
dotnet new gcore-api -n OrderService -db "DataSource=order.db" --dbType 2 -p 19110
```

**输出目录**：不传 `-o` 时生成到当前工作目录下的 `<项目名>/`；传相对路径时相对当前工作目录解析，**传绝对路径直接用**（内部统一 `Path.GetFullPath`，端口登记表里存的也是绝对路径）。目标目录已存在且非空时会中止，不会覆盖。

**绝对路径的连接串**：用 `gcore new` 时随便写，`C:\data\order.db` 也行——连接串由 CLI 通过 JsonNode 回写，反斜杠自动转义。**用 `dotnet new gcore-api` 直接生成时要注意**：模板的 `-db` 是纯文本替换，Windows 反斜杠会写进 JSON 变成非法转义，绝对路径请改成正斜杠 `DataSource=C:/data/order.db`（SQLite 与 SqlSugar 都接受），或者用 `gcore new`。

**数据库类型**：`-t/--db-type` 取 `postgres`（默认）或 `sqlite`；模板侧对应 `--dbType`，取值是枚举数字 `4`（PostgreSQL）/ `2`（SQLite），写入 `DBS[0].DBType`。

模板参数（注意大小写，`dotnet new` 不做 kebab 转换）：

| 参数 | 别名 | 默认 | 说明 |
|---|---|---|---|
| `--dbConnection` | `-db` | 本地 PG 示例串 | 写入 `DBS[0].Connection` |
| `--port` | `-p` | 19101 | Kestrel 监听端口，同时写入 `Urls` |
| `--authEnabled` | `-au` | `false` | `Authentication:Enabled`，`true` 时启用权限校验 |
| `--dbType` | — | `4` | 数据库类型枚举：`4` PostgreSQL / `2` SQLite（`dotnet new` 不接受 `-dt` 这类多字符短名） |
| `--tests` | `-te` | `true` | `false` 时不含 tests 项目 |

## 服务内增量生成

```bash
# 四件套：实体 + 服务接口/实现 + 控制器
gcore add entity Product --table product --schema plat --project-dir ./OrderService

# 事件：Domain 定义 + Application 处理器骨架
gcore add event ProductChanged --payload ProductId --group Products --project-dir ./OrderService

# 从 PG 逆向表结构再生成四件套（需能连到数据库）
gcore db-first --tables plat.product,plat.stock_detail --project-dir ./OrderService
```

`--project-dir` 指项目根目录（含 `{服务名}.sln` 与 `src/{服务名}.Domain`）；省略时用当前目录。已存在的文件一律拒绝覆盖。

## 发布为全局工具

```bash
dotnet pack src/GenerateCore.Cli -c Release
dotnet tool install -g GenerateCore.Cli
gcore --help
```

## 框架包版本

生成的项目通过 `Directory.Packages.props` 的 `CoreFrameWebAPIVersion` 统一锁版本（当前 `1.1.0`）。框架包在 CoreFrameWebAPI 仓库 `dotnet pack` 后，可从本地 `artifacts` 目录还原（`nuget.config` 里已给出注释示例）。

## 文档

- `docs/框架结构与生成器设计方案.md` — 决策与总体架构
- `docs/实现规格-架构接口数据结构与约束.md` — 接口、数据结构、硬约束、验收用例
- `docs/实现状态与偏差.md` — 本次实现的落地情况、验证结果、与文档的偏差