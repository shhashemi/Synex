using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Synex.Server.Auth;
using Synex.Server.Email;
using Xunit;

namespace Synex.Tests.Server;

public sealed class DevLoginCodeTests
{
    private sealed class FakeEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;

        public string ApplicationName { get; set; } = "tests";

        public string ContentRootPath { get; set; } = string.Empty;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    // The sender that prints codes must exist only in a local run without SMTP.
    [Theory]
    [InlineData("Development", null, typeof(LoggingEmailSender))]
    [InlineData("Development", "smtp.example.com", typeof(SmtpEmailSender))]
    [InlineData("Production", null, typeof(SmtpEmailSender))]
    [InlineData("Staging", null, typeof(SmtpEmailSender))]
    public void CodesAreLoggedOnlyInDevelopmentWithoutSmtp(string environment, string? host, Type expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([
                new("Smtp:Host", host),
                new("Otp:HashKey", new string('k', 32)),
            ])
            .Build();

        var services = new ServiceCollection().AddEmailAuth(configuration, new FakeEnvironment(environment));

        var sender = Assert.Single(services, s => s.ServiceType == typeof(IEmailSender));
        Assert.Equal(expected, sender.ImplementationType);
    }
}
