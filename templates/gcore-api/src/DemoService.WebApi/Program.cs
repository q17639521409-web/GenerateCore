using Autofac;
using Autofac.Extensions.DependencyInjection;
using CoreFrameWebAPI.Abstractions;
using CoreFrameWebAPI.AspNetCore;
using CoreFrameWebAPI.Core;
using DemoService.Application.Orders;

var builder = WebApplication.CreateBuilder(args);

// ① 配置必须最先注入：框架内 AppSetting.App 读的是静态 Configuration，晚于任何 AddFrame* 会读到空值
builder.Services.AddSingleton(new AppSetting(builder.Configuration));

builder.Services.AddEndpointsApiExplorer();
builder.AddFrameJwt();                       // ② 接收者是 WebApplicationBuilder，不是 IServiceCollection
builder.Services.AddFrameAuthorization();
builder.Services.AddFrameSwagger();
builder.Services.AddFrameSqlSugar();
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();           // 集成事件接收端幂等去重
builder.Services.AddControllers();
builder.Services.AddFrameEventBus(builder.Configuration);        // 事件相关配置绑定与校验
builder.Services.AddFrameHttpClients(builder.Configuration);     // 跨服务命名客户端 + Polly

// ③ 业务程序集必须显式传给 Autofac：处理器、服务都靠这里的扫描完成注册
builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
builder.Host.ConfigureContainer<ContainerBuilder>(container =>
    container.RegisterModule(new AutofacModuleRegister(typeof(DemoOrderAppService).Assembly)));

var app = builder.Build();

app.UseRouting();
app.UseStaticHttpContexts();                 // SQL 审计日志需要取到 IP/API/User
if (app.Environment.IsDevelopment())
{
    app.UseFrameSwagger();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();