using Application.Features.Invoices.Commands.AddItem;
using Application.Features.Invoices.Commands.Cancel;
using Application.Features.Invoices.Commands.Create;
using Application.Features.Invoices.Commands.Issue;
using Application.Features.Invoices.Commands.Pay;
using Application.Tests.Fakes;
using Domain.Invoices;
using Domain.Invoices.Enums;
using Domain.Invoices.ValueObjects;
using FluentAssertions;

namespace Application.Tests.Features.Invoices;

/// <summary>
/// Handler-level tests for the Invoice module: tracked reads for write flows,
/// propagation of aggregate failures (instead of silently succeeding) and the
/// Draft -> Issued -> Paid/Cancelled lifecycle.
/// </summary>
public class InvoiceHandlerTests
{
    private readonly FakeInvoiceRepository _repo = new();
    private readonly FakeUnitOfWork _uow = new();

    private static Invoice NewInvoice() => Invoice.Create().Value;

    private static Invoice IssuedInvoice()
    {
        var invoice = Invoice.Create().Value;
        invoice.AddItem("Laptop", 100, 1);
        invoice.Issue();
        return invoice;
    }

    private static Invoice PaidInvoice()
    {
        var invoice = IssuedInvoice();
        invoice.Pay();
        return invoice;
    }

    // ───────────────────── Create ─────────────────────

    [Fact]
    public async Task Create_Should_AddDraftAndSave()
    {
        var handler = new CreateInvoiceCommandHandler(_uow, _repo);

        var result = await handler.Handle(new CreateInvoiceCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _repo.Added.Should().ContainSingle();
        _repo.Added[0].Status.Should().Be(InvoiceStatus.Draft);
        _uow.SaveCount.Should().Be(1);
    }

    // ───────────────────── Add item ─────────────────────

    [Fact]
    public async Task AddItem_Should_UseTrackedRead_AndPersist()
    {
        var invoice = NewInvoice();
        _repo.Seed(invoice);
        var handler = new AddInvoiceItemCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new AddInvoiceItemCommand(invoice.Id, "  Laptop  ", 100, 2),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _repo.TrackedLookups.Should().Be(1);
        invoice.Items.Should().ContainSingle();
        invoice.Items.Single().Description.Should().Be("Laptop");
        invoice.TotalPrice.Should().Be(200);
        _uow.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task AddItem_MissingInvoice_Should_ReturnNotFound()
    {
        var handler = new AddInvoiceItemCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new AddInvoiceItemCommand(InvoiceId.New(), "Laptop", 100, 1),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InvoiceErrors.NotFound);
        _uow.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task AddItem_OnIssuedInvoice_Should_PropagateNotDraft()
    {
        var invoice = IssuedInvoice();
        _repo.Seed(invoice);
        var handler = new AddInvoiceItemCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new AddInvoiceItemCommand(invoice.Id, "Mouse", 20, 1),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InvoiceErrors.NotDraft);
        invoice.Items.Should().ContainSingle();
        _uow.SaveCount.Should().Be(0);
    }

    // ───────────────────── Issue ─────────────────────

    [Fact]
    public async Task Issue_EmptyInvoice_Should_ReturnEmpty()
    {
        var invoice = NewInvoice();
        _repo.Seed(invoice);
        var handler = new IssueInvoiceCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new IssueInvoiceCommand(invoice.Id), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InvoiceErrors.Empty);
        invoice.Status.Should().Be(InvoiceStatus.Draft);
        _uow.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Issue_WithItems_Should_SetIssuedAndSave()
    {
        var invoice = NewInvoice();
        invoice.AddItem("Laptop", 100, 1);
        _repo.Seed(invoice);
        var handler = new IssueInvoiceCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new IssueInvoiceCommand(invoice.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        invoice.Status.Should().Be(InvoiceStatus.Issued);
        _uow.SaveCount.Should().Be(1);
    }

    // ───────────────────── Pay ─────────────────────

    [Fact]
    public async Task Pay_DraftInvoice_Should_PropagateNotIssued()
    {
        var invoice = NewInvoice();
        invoice.AddItem("Laptop", 100, 1);
        _repo.Seed(invoice);
        var handler = new PayInvoiceCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new PayInvoiceCommand(invoice.Id), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InvoiceErrors.NotIssued);
        invoice.Status.Should().Be(InvoiceStatus.Draft);
        _uow.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Pay_IssuedInvoice_Should_SetPaidAndSave()
    {
        var invoice = IssuedInvoice();
        _repo.Seed(invoice);
        var handler = new PayInvoiceCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new PayInvoiceCommand(invoice.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        invoice.Status.Should().Be(InvoiceStatus.Paid);
        _uow.SaveCount.Should().Be(1);
    }

    // ───────────────────── Cancel ─────────────────────

    [Fact]
    public async Task Cancel_DraftInvoice_Should_SetCancelledAndSave()
    {
        var invoice = NewInvoice();
        _repo.Seed(invoice);
        var handler = new CancelInvoiceCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new CancelInvoiceCommand(invoice.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        invoice.Status.Should().Be(InvoiceStatus.Cancelled);
        _uow.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Cancel_PaidInvoice_Should_PropagatePaid()
    {
        var invoice = PaidInvoice();
        _repo.Seed(invoice);
        var handler = new CancelInvoiceCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new CancelInvoiceCommand(invoice.Id), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InvoiceErrors.Paid);
        invoice.Status.Should().Be(InvoiceStatus.Paid);
        _uow.SaveCount.Should().Be(0);
    }
}
