using OnlineStore.Domain;
using Xunit;

namespace OnlineStore.Tests;

public sealed class ReturnRequestDomainTests
{
    [Fact]
    public void Approve_WithItems_ChangesStatusToApprovedAndRaisesEvent()
    {
        // Arrange
        var returnRequest = new ReturnRequest(Guid.NewGuid(), "Defective key switch");
        returnRequest.AddItem("Mechanical Keyboard", 2499m, 1);
        ReturnRequest? raisedFor = null;
        returnRequest.ReturnApproved += r => raisedFor = r;

        // Act
        returnRequest.Approve("Verified warranty defect");

        // Assert
        Assert.Equal(ReturnStatus.Approved, returnRequest.Status);
        Assert.Equal("Verified warranty defect", returnRequest.DecisionNote);
        Assert.NotNull(returnRequest.ResolvedAtUtc);
        Assert.Equal(2499m, returnRequest.RefundTotal);
        Assert.Same(returnRequest, raisedFor);
    }

    [Fact]
    public void Approve_WithoutItems_ThrowsDomainRuleViolationAndKeepsPendingStatus()
    {
        // Arrange
        var returnRequest = new ReturnRequest(Guid.NewGuid(), "Empty draft");

        // Act & Assert
        Assert.Throws<DomainRuleViolationException>(() => returnRequest.Approve());
        Assert.Equal(ReturnStatus.Pending, returnRequest.Status);
        Assert.Null(returnRequest.ResolvedAtUtc);
    }

    [Fact]
    public void Approve_AlreadyApproved_ThrowsConflictAndPreservesState()
    {
        // Arrange
        var returnRequest = new ReturnRequest(Guid.NewGuid(), "Damaged box");
        returnRequest.AddItem("Mouse", 500m, 1);
        returnRequest.Approve("Initial approval");
        var originalResolvedAt = returnRequest.ResolvedAtUtc;

        // Act & Assert
        Assert.Throws<ReturnConflictException>(() => returnRequest.Approve("Second approval"));
        Assert.Equal(ReturnStatus.Approved, returnRequest.Status);
        Assert.Equal("Initial approval", returnRequest.DecisionNote);
        Assert.Equal(originalResolvedAt, returnRequest.ResolvedAtUtc);
    }

    [Fact]
    public void Reject_AlreadyApproved_ThrowsConflictAndKeepsApprovedStatus()
    {
        // Arrange
        var returnRequest = new ReturnRequest(Guid.NewGuid(), "Wrong color");
        returnRequest.AddItem("Headset", 1800m, 1);
        returnRequest.Approve("Approved");

        // Act & Assert
        Assert.Throws<ReturnConflictException>(() => returnRequest.Reject("Changed mind"));
        Assert.Equal(ReturnStatus.Approved, returnRequest.Status);
    }

    [Fact]
    public void AddItem_ToRejectedRequest_ThrowsConflictAndDoesNotModifyItems()
    {
        // Arrange
        var returnRequest = new ReturnRequest(Guid.NewGuid(), "Out of return window");
        returnRequest.Reject("Past 14 days");

        // Act & Assert
        Assert.Throws<ReturnConflictException>(() => returnRequest.AddItem("Cable", 299m, 1));
        Assert.Empty(returnRequest.Items);
        Assert.Equal(ReturnStatus.Rejected, returnRequest.Status);
    }

    [Theory]
    [InlineData("", 100, 1)]
    [InlineData("Keyboard", 0, 1)]
    [InlineData("Keyboard", -50, 1)]
    [InlineData("Keyboard", 100, 0)]
    [InlineData("Keyboard", 100, -2)]
    public void AddItem_InvalidArguments_ThrowsAndLeavesItemsEmpty(string name, decimal price, int qty)
    {
        // Arrange
        var returnRequest = new ReturnRequest(Guid.NewGuid(), "Damaged");

        // Act & Assert
        Assert.ThrowsAny<ArgumentException>(() => returnRequest.AddItem(name, price, qty));
        Assert.Empty(returnRequest.Items);
    }
}
