using Microsoft.Extensions.Logging;
using RefLab.Infrastructure.Configuration;
using RefLab.Infrastructure.Logging;

namespace RefLab.Infrastructure.Tests.Logging;

public sealed class EntityFrameworkLogPrivacyTests
{
    [Fact]
    public void Entity_framework_details_do_not_reach_the_log()
    {
        var directory = Path.Combine(Path.GetTempPath(), "reflab-log-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "reflab.log");

        try
        {
            using var factory = LoggerFactory.Create(builder => builder.AddProvider(new FileLoggerProvider(path)));

            var logger = factory.CreateLogger("Microsoft.EntityFrameworkCore.Update");

            logger.LogInformation("SYNTHETIC-MARKER");
            logger.LogError("SYNTHETIC-MARKER");

            var text = File.ReadAllText(path);

            Assert.DoesNotContain("SYNTHETIC-MARKER", text, StringComparison.Ordinal);
            Assert.Contains("details withheld", text, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public void A_connection_string_without_a_database_is_refused() =>
        Assert.Throws<WorkstationConfigurationException>(
            () => new WorkstationConfiguration().Validate("Server=.;Trusted_Connection=True"));

    [Fact]
    public void A_connection_string_with_a_database_is_accepted() =>
        new WorkstationConfiguration().Validate("Server=.;Database=RefLabDb;Trusted_Connection=True");
}
