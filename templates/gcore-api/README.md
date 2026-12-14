# DemoService

基于 CoreFrameWebAPI 的微服务骨架（Domain / Application / WebApi 三层）。

## 启动

```bash
dotnet restore
dotnet run --project src/DemoService.WebApi
```

- 服务端口：`19101`（`appsettings.json` 的 `Urls`）
- Swagger：`http://localhost:19101/DemoService/index.html`
- 数据库：PostgreSQL，连接串见 `DBS[0].Connection`；表 `plat.demo_order` 需先建好（或用 SqlSugar CodeFirst/DbFirst）

## 分层与依赖方向

```
WebApi → Application → Domain → CoreFrameWebAPI.Abstractions
WebApi → CoreFrameWebAPI.AspNetCore → Core → Abstractions
```

禁止反向引用。Domain 只放实体/值对象/领域事件，不引 ORM 宿主包。

## 领域事件的写法（固定套路）

```csharp
_uow.BeginTran();
order = DemoOrder.Create("单号");   // 内部 AddDomainEvent
await _dal.Insert(order);
_uow.Stage(order);                  // 登记待派发
await _uow.CommitTranAsync();       // 先派发事件，全部成功才提交；任一处理器异常整体回滚
```

- 写库类事件**只走**这一条链路，不要在业务中间直接 `PublishAsync`。
- 通知类（发短信、写操作日志）可以 `ILocalEventBus.PublishAsync(...)` 直调，异常策略由 `EventBus:ExceptionPolicy` 决定。
- 新增处理器：实现 `IEventHandler<TEvent>` 放在 Application 即可，Autofac 自动注册，不要手工登记（否则会执行两次）。

## 跨服务调用

- HTTP 调用一律走命名客户端（`ServiceEndpoints` 中配置），已挂 Polly：重试 2 次、单次 5s、连败 5 次熔断 30s。
- 通知别的服务优先 `IIntegrationEventPublisher.PublishAsync(event)`，并在 `IntegrationEvents:Routes` 配一条路由。
- 接收端：`POST api/IntegrationEvents/Receive`，按 `EventId` 幂等；`IntegrationEventsController` 里按 `EventType` 补分发逻辑。

## 治理规约

1. 服务间调用必须单向，出现双向调用说明边界划错。
2. 一服务一库，要别人的数据走 API，禁止直连别人的表。
3. 认证统一 JWT；`Authentication:Enabled=false` 只允许本机开发用。
4. 服务多了以后在前面加 YARP 网关，前端只认一个域名。
5. `ResultCode`：成功 `"100000"`、失败 `"10001"`，字符串比较。

## 约定与坑

- `AppSetting` 必须最先注入，且 `AddFrameJwt` 的接收者是 `builder`。
- PG 标识符默认转小写；schema 直接写在 `[SugarTable("plat.demo_order")]` 里。
- 创建字段用 `IsOnlyIgnoreUpdate`，修改字段用 `IsOnlyIgnoreInsert`。
- `Swagger:Xmls` 的文件名必须与 build 产出的 xml 一致。