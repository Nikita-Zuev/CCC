using Lab10.Domain;

namespace Lab10.Tests;
public sealed class OrderTests
{
    [Fact] public void Pay_WithItems_ChangesStatusToPaid() { var o = new Order(); o.AddItem(new Product("Keyboard", 2499m), 1); o.Pay(); Assert.Equal(OrderStatus.Paid, o.Status); }
    [Fact] public void Pay_CancelledOrder_ThrowsAndKeepsStatus() { var o = new Order(); o.AddItem(new Product("Mouse", 399m), 1); o.Cancel(); Assert.Throws<DomainRuleViolationException>(() => o.Pay()); Assert.Equal(OrderStatus.Cancelled, o.Status); }
    [Fact] public void Pay_WithoutItems_ThrowsAndKeepsStatus() { var o = new Order(); Assert.Throws<DomainRuleViolationException>(() => o.Pay()); Assert.Equal(OrderStatus.Created, o.Status); }
    [Theory, InlineData(0), InlineData(-1)] public void AddItem_InvalidQuantity_Throws(int q) { var o = new Order(); Assert.Throws<ArgumentOutOfRangeException>(() => o.AddItem(new Product("Mouse", 399m), q)); Assert.Empty(o.Items); }
}
