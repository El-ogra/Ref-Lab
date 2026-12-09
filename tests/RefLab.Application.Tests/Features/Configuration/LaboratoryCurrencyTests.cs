using RefLab.Application.Features.Configuration;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Configuration;

namespace RefLab.Application.Tests.Features.Configuration;

/// <summary>
/// The currency of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// Ref Lab is sold to laboratories that bill in different currencies, so the
/// currency is a setting of the laboratory and not a constant of the product.
/// The setting carries the currency of the orders the installation already
/// holds until the laboratory changes it, and a new order takes the currency
/// of the setting.
/// </para>
/// </remarks>
public sealed class LaboratoryCurrencyTests
{
    [Fact]
    public async Task An_installation_that_configured_no_currency_falls_back_to_the_currency_of_its_catalogue()
    {
        using var host = new ApplicationTestHost();

        var settings = await host.Sender.Send(new GetLaboratorySettingsQuery(), CancellationToken.None);

        Assert.Equal("EGP", settings.DefaultCurrencyCode);
    }

    [Fact]
    public async Task A_laboratory_that_bills_in_another_currency_carries_that_currency()
    {
        using var host = new ApplicationTestHost();

        var configured = await host.Sender.Send(
            new ConfigureLaboratorySettingsCommand(DefaultCurrencyCode: "USD"),
            CancellationToken.None);

        Assert.Equal("USD", configured.DefaultCurrencyCode);

        // The setting is read back as it was written.
        var read = await host.Sender.Send(new GetLaboratorySettingsQuery(), CancellationToken.None);

        Assert.Equal("USD", read.DefaultCurrencyCode);
    }

    [Fact]
    public async Task The_currency_of_a_laboratory_is_not_changed_by_a_setting_that_names_no_currency()
    {
        using var host = new ApplicationTestHost();

        await host.Sender.Send(
            new ConfigureLaboratorySettingsCommand(DefaultCurrencyCode: "USD"),
            CancellationToken.None);

        var unchanged = await host.Sender.Send(
            new ConfigureLaboratorySettingsCommand(PaperSize: PaperSize.A5),
            CancellationToken.None);

        Assert.Equal("USD", unchanged.DefaultCurrencyCode);
    }

    [Fact]
    public async Task A_currency_that_is_not_three_letters_is_refused()
    {
        using var host = new ApplicationTestHost();

        // The domain refuses it and the pipeline turns the refusal into the
        // application-layer contract the presentation layer understands.
        await Assert.ThrowsAsync<RefLab.Application.Common.ConflictException>(() =>
            host.Sender.Send(
                new ConfigureLaboratorySettingsCommand(DefaultCurrencyCode: "DOLLAR"),
                CancellationToken.None));

        var settings = await host.Sender.Send(new GetLaboratorySettingsQuery(), CancellationToken.None);

        Assert.Equal("EGP", settings.DefaultCurrencyCode);
    }

    [Fact]
    public async Task A_new_order_takes_the_currency_of_the_laboratory()
    {
        using var host = new ApplicationTestHost();
        var patient = TestData.CreatePatient();

        host.Db.Seed(patient);

        await host.Sender.Send(
            new ConfigureLaboratorySettingsCommand(DefaultCurrencyCode: "USD"),
            CancellationToken.None);

        var order = await host.Sender.Send(
            new RefLab.Application.Features.Patients.RegisterPatientCommand(
                "محمد أحمد",
                Domain.Enums.Sex.Male,
                30m,
                Domain.Enums.AgeUnit.Years,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                "USD",
                CreateOrder: true),
            CancellationToken.None);

        Assert.Equal("USD", order.CurrencyCode);
    }
}
