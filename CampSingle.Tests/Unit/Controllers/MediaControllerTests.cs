using CampSingle.Service.Interfaces;
using CampSingle.API.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Driver;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace CampSingle.Tests.Unit.Controllers;

public sealed class MediaControllerTests
{
    private readonly Mock<IMediaService> _serviceMock = new();
    private readonly MediaController _controller;

    public MediaControllerTests()
    {
        _controller = new MediaController(_serviceMock.Object, NullLogger<MediaController>.Instance);
    }

    [Fact]
    public async Task Delete_InvalidId_ReturnsBadRequest()
    {
        var result = await _controller.Delete(0, CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(result);
        _serviceMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Delete_AuthenticatedOwner_ReturnsOk()
    {
        SetUser("company-1", "Photography Company");
        _serviceMock.Setup(x => x.DeleteAsync(12, "company-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeleteMediaResult.Success);

        var result = await _controller.Delete(12, CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
    }

    [Theory]
    [InlineData(DeleteMediaResult.NotFound, typeof(NotFoundObjectResult))]
    [InlineData(DeleteMediaResult.Forbidden, typeof(ObjectResult))]
    public async Task Delete_ServiceResult_MapsToHttp(DeleteMediaResult serviceResult, Type resultType)
    {
        SetUser("company-1", "Photography Company");
        _serviceMock.Setup(x => x.DeleteAsync(12, "company-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(serviceResult);

        var result = await _controller.Delete(12, CancellationToken.None);

        Assert.IsType(resultType, result);
        if (serviceResult == DeleteMediaResult.Forbidden)
            Assert.Equal(StatusCodes.Status403Forbidden, ((ObjectResult)result).StatusCode);
    }

    [Fact]
    public async Task Delete_MongoFailure_ReturnsInternalServerError()
    {
        SetUser("company-1", "Photography Company");
        _serviceMock.Setup(x => x.DeleteAsync(12, "company-1", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new MongoException("Mongo failure"));

        var result = await _controller.Delete(12, CancellationToken.None);
        Assert.Equal(StatusCodes.Status500InternalServerError, ((ObjectResult)result).StatusCode);
    }

    [Fact]
    public async Task Delete_SqlFailure_ReturnsInternalServerError()
    {
        SetUser("company-1", "Photography Company");
        _serviceMock.Setup(x => x.DeleteAsync(12, "company-1", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateException("SQL failure"));

        var result = await _controller.Delete(12, CancellationToken.None);
        Assert.Equal(StatusCodes.Status500InternalServerError, ((ObjectResult)result).StatusCode);
    }

    private void SetUser(string userId, string role)
    {
        var identity = new System.Security.Claims.ClaimsIdentity(new[]
        {
            new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, userId),
            new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, role)
        }, "test");
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new System.Security.Claims.ClaimsPrincipal(identity) }
        };
    }
}
