using CryptoMonitor.Infrastructure.Notifications;
using CryptoMonitor.Infrastructure.Notifications.Services;
using Microsoft.Extensions.Options;
using Moq;
using Telegram.Bot;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;

namespace CryptoMonitor.Tests.Notifications;

public class TelegramNotificationSenderUnitTests
{
    private readonly Mock<ITelegramBotClient> _botClientMock;
    private readonly TelegramNotificationSender _sender;

    public TelegramNotificationSenderUnitTests()
    {
        _botClientMock = new Mock<ITelegramBotClient>();

        var options = Options.Create(new TelegramOptions
        {
            BotToken = "test-token",
            ChatId = "123456789"
        });

        _sender = new TelegramNotificationSender(_botClientMock.Object, options);
    }

    [Theory]
    [InlineData("", typeof(ArgumentException))]
    [InlineData(" ", typeof(ArgumentException))]
    [InlineData(null, typeof(ArgumentNullException))]
    public async Task SendAsync_InvalidMessage_ThrowsExpectedException(string? message, Type expectedExceptionType)
    {
        // Act
        var exception = await Record.ExceptionAsync(() => _sender.SendAsync(message!));

        // Assert
        Assert.NotNull(exception);
        Assert.Equal(expectedExceptionType, exception.GetType());
        Assert.Equal("message", ((ArgumentException)exception).ParamName);

        _botClientMock.Verify(client => client.SendRequest<Message>(It.IsAny<IRequest<Message>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendAsync_ValidMessage_ForwardsCancellationToken()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        _botClientMock.Setup(client => client.SendRequest<Message>(
                It.IsAny<IRequest<Message>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Message());

        // Act
        await _sender.SendAsync("CryptoMonitor test notification", cancellationToken);

        // Assert
        _botClientMock.Verify(client => client.SendRequest<Message>(It.IsAny<IRequest<Message>>(), cancellationToken), Times.Once);
    }
}