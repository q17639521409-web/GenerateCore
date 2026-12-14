using CoreFrameWebAPI.Abstractions;

namespace DemoService.Domain.Orders;

/// <summary>
/// 示例跨服务事件：其它服务收到后按自身逻辑处理。
/// 发布端用法：<c>_publisher.PublishAsync(new DemoOrderSyncIntegrationEvent(orderId))</c>，
/// 并在 <c>IntegrationEvents:Routes</c> 配置目标服务与接收路径。
/// </summary>
public sealed record DemoOrderSyncIntegrationEvent(string OrderId) : IEvent;