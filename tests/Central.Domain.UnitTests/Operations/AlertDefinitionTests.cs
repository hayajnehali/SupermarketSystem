using Central.Domain.Operations.Alerts;
using Xunit;

namespace Central.Domain.UnitTests.Operations;

/// <summary>
/// يختبر قواعد إسناد التنبيه والتسليم والإقرار والإغلاق داخل جذر تعريف التنبيه.
/// </summary>
public sealed class AlertDefinitionTests
{
    [Fact]
    public void Event_requires_unique_key_enabled_delivery_channel_and_ack_before_close()
    {
        var definition = AlertDefinition.Create("STOCK-LOW", "مخزون منخفض", AlertImportance.High, [AlertDeliveryChannel.InApp], Guid.NewGuid());
        var at = DateTime.UtcNow; var alert = definition.RecordEvent(Guid.NewGuid(), "InventoryBalance", Guid.NewGuid(), Guid.NewGuid(), "مخزون", "كمية منخفضة", at, Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(() => definition.RecordEvent(alert.EventKey, "InventoryBalance", null, null, "مكرر", "مكرر", at, Guid.NewGuid()));
        var recipient = definition.AssignRecipient(alert.Id, Guid.NewGuid(), null, at);
        Assert.Throws<InvalidOperationException>(() => definition.RecordDelivery(alert.Id, recipient.Id, AlertDeliveryChannel.Email, at, AlertDeliveryStatus.Sent, false, at));
        definition.RecordDelivery(alert.Id, recipient.Id, AlertDeliveryChannel.InApp, at, AlertDeliveryStatus.Failed, true, failureReason: "تعذر التسليم");
        definition.Acknowledge(alert.Id, recipient.Id, recipient.EmployeeId, at.AddSeconds(1));
        Assert.Throws<InvalidOperationException>(() => definition.Acknowledge(alert.Id, recipient.Id, recipient.EmployeeId, at.AddSeconds(2)));
        definition.RecordAction(alert.Id, recipient.Id, AlertActionType.Resolved, "تم الحل", recipient.EmployeeId, at.AddSeconds(2));
        Assert.Equal(AlertEventStatus.Resolved, alert.Status);
        definition.CloseEvent(alert.Id);
        Assert.Equal(AlertEventStatus.Closed, alert.Status);
    }
}
