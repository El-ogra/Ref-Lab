using System.Globalization;
using RefLab.Application.Features.Results;
using RefLab.Application.Tests.Fakes;
using RefLab.Domain.Enums;

namespace RefLab.Application.Tests.Features.Reporting;

/// <summary>
/// The culture of the documents the laboratory prints.
/// </summary>
/// <remarks>
/// <para>
/// The dates, the numbers and the amounts of a document are written in the
/// form the laboratory operates them in. The culture is a decision of the
/// workstation, and the documents the Application layer composes follow it.
/// </para>
/// <para>
/// The test asserts the mechanism rather than a fixed text: the date of the
/// document is the date of the culture, and the same date written in two
/// cultures is two different documents.
/// </para>
/// </remarks>
public sealed class ReportCultureTests
{
    private static async Task<string> ReportingDateInAsync(CultureInfo culture)
    {
        using var host = new ApplicationTestHost(culture: culture);

        var patient = TestData.CreatePatient();
        var order = TestData.CreateOrder(patient);
        var orderTest = TestData.CreateReviewedOrderTest(order);

        host.Db.Seed(patient, order, orderTest);

        await host.Sender.Send(
            new PrintResultReportCommand(orderTest.Id, ReportCategory.Individual, @"D:\out"),
            CancellationToken.None);

        var request = host.Renderer.LastRequest;

        Assert.NotNull(request);

        return request!.RequestDate ?? string.Empty;
    }

    [Fact]
    public async Task The_date_of_the_document_is_written_in_the_culture_of_the_laboratory()
    {
        var arabic = CultureInfo.GetCultureInfo("ar-EG");

        var written = await ReportingDateInAsync(arabic);

        Assert.Equal(TestData.Now.ToString("d", arabic), written);
    }

    [Fact]
    public async Task The_same_date_is_two_documents_in_two_cultures()
    {
        var arabic = await ReportingDateInAsync(CultureInfo.GetCultureInfo("ar-EG"));
        var english = await ReportingDateInAsync(CultureInfo.GetCultureInfo("en-US"));

        Assert.NotEqual(arabic, english);
    }

    [Fact]
    public void The_culture_of_an_installation_that_has_chosen_none_writes_the_date_form_of_the_product()
    {
        var provider = new RefLab.Application.Common.InvariantCultureProvider();

        Assert.Equal("yyyy-MM-dd", provider.Current.DateTimeFormat.ShortDatePattern);

        Assert.Equal(
            TestData.Now.ToString("yyyy-MM-dd"),
            TestData.Now.ToString("d", provider.Current));
    }
}
