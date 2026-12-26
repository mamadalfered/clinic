using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;

namespace Clinic.Tests.Domain;

/// <summary>قواعد دامنهٔ مالی: محاسبهٔ فاکتور، پرداخت، و کیف پول.</summary>
public class BillingDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 13, 9, 0, 0, DateTimeKind.Utc);

    private static Invoice MakeInvoice(decimal discount = 0) =>
        Invoice.Create(Guid.NewGuid(), null, "INV1",
            new[]
            {
                new InvoiceItemInput("ویزیت", null, 1, 200000),
                new InvoiceItemInput("ژل", null, 2, 50000),
            }, discount, null, Now);

    [Fact]
    public void Invoice_ComputesTotals()
    {
        var invoice = MakeInvoice();
        Assert.Equal(300000, invoice.Subtotal);
        Assert.Equal(300000, invoice.Total);
    }

    [Fact]
    public void Invoice_AppliesDiscount()
    {
        var invoice = MakeInvoice(discount: 50000);
        Assert.Equal(250000, invoice.Total);
    }

    [Fact]
    public void Invoice_PartialThenPaid()
    {
        var invoice = MakeInvoice();
        invoice.ApplyPayment(100000, Now);
        Assert.Equal(InvoiceStatuses.PartiallyPaid, invoice.Status);
        Assert.Equal(200000, invoice.Remaining);

        invoice.ApplyPayment(200000, Now);
        Assert.Equal(InvoiceStatuses.Paid, invoice.Status);
    }

    [Fact]
    public void Invoice_RejectsDiscountOverSubtotal() =>
        Assert.Throws<AppValidationException>(() => MakeInvoice(discount: 400000));

    [Fact]
    public void Payment_OnlineStartsPending_ConfirmIdempotent()
    {
        var payment = Payment.Create(Guid.NewGuid(), null, null, 100000, "online", true, null, Now, "auth-1");
        Assert.Equal(PaymentStatuses.Pending, payment.Status);

        payment.Confirm("ref-1", Now);
        Assert.Equal(PaymentStatuses.Paid, payment.Status);
        Assert.Equal("ref-1", payment.GatewayRefId);

        payment.Confirm("ref-2", Now); // دوباره تأیید نباید مبلغ/وضعیت را عوض کند
        Assert.Equal(PaymentStatuses.Paid, payment.Status);
    }

    [Fact]
    public void Patient_CreditAddAndUse()
    {
        var patient = Patient.Create("زهرا", "09120000001", null, null, null, null, Now);
        patient.AddCredit(150000, Now);
        Assert.Equal(150000, patient.CreditBalance);

        patient.UseCredit(100000, Now);
        Assert.Equal(50000, patient.CreditBalance);

        Assert.Throws<AppValidationException>(() => patient.UseCredit(100000, Now)); // کسر بیشتر از موجودی
    }
}
