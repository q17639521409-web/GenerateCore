using GenerateCore.Cli.Commands;
using Spectre.Console.Cli;

var app = new CommandApp();
app.Configure(config =>
{
    config.SetApplicationName("gcore");
    config.SetApplicationVersion("0.1.0");

    config.AddCommand<NewCommand>("new")
          .WithDescription("生成一个新的微服务项目（项目名 + 数据库地址 → 可运行骨架）")
          .WithExample("new", "OrderService", "-db", "PORT=5432;DATABASE=order_db;HOST=localhost;USER ID=order;PASSWORD=pwd")
          .WithExample("new", "OrderService", "-db", "DataSource=order.db", "-t", "sqlite");

    config.AddBranch("add", add =>
    {
        add.SetDescription("在已有服务里增量生成代码");
        add.AddCommand<AddEntityCommand>("entity")
           .WithDescription("生成实体 + 服务接口/实现 + 控制器四件套")
           .WithExample("add", "entity", "Order", "--table", "order_mstr", "--schema", "plat");
        add.AddCommand<AddEventCommand>("event")
           .WithDescription("生成事件定义 + 处理器骨架")
           .WithExample("add", "event", "OrderCreated");
    });

    config.AddCommand<DbFirstCommand>("db-first")
          .WithDescription("从 PostgreSQL 逆向表结构，生成实体四件套")
          .WithExample("db-first", "--tables", "plat.order_mstr,plat.order_det");
});

return app.Run(args);