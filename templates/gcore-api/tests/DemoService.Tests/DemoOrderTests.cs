using DemoService.Domain.Orders;
using Xunit;

namespace DemoService.Tests;

public class DemoOrderTests
{
    [Fact(DisplayName = "Create 生成主键并登记领域事件")]
    public void Create_GeneratesIdAndRaisesEvent()
    {
        var order = DemoOrder.Create("测试订单");

        Assert.False(string.IsNullOrWhiteSpace(order.Id));
        Assert.Equal("测试订单", order.OrderName);
        Assert.NotNull(order.CrtDatetime);

        var @event = Assert.Single(order.DomainEvents);
        var created = Assert.IsType<DemoOrderCreatedEvent>(@event);
        Assert.Equal(order.Id, created.OrderId);
    }
}