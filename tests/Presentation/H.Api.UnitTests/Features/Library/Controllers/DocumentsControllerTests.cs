using System.Reflection;
using Haversack.Api.Common.Hosting;
using Haversack.Api.Features.Library.Controllers;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Api.UnitTests.Features.Library.Controllers;

public sealed class DocumentsControllerTests
{
    [Fact]
    public void SavingTheContent_TakesABodyOfAMebibyteAndItsFraming()
    {
        var limit = typeof(DocumentsController)
            .GetMethod(nameof(DocumentsController.SaveContent))!
            .GetCustomAttribute<RequestBodyLimitAttribute>();

        limit.ShouldNotBeNull();
        limit.MaxRequestBodyBytes(Substitute.For<IServiceProvider>()).ShouldBe((1024 + 64) * 1024);
    }

    [Fact]
    public void OnlySavingTheContent_WidensTheInboundBodyLimit() =>
        typeof(DocumentsController)
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<RequestBodyLimitAttribute>() is not null)
            .Select(method => method.Name)
            .ShouldBe([nameof(DocumentsController.SaveContent)]);
}
