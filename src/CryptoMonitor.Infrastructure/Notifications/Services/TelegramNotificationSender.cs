using CryptoMonitor.Analysis.Notifications.Interfaces;
using Microsoft.Extensions.Options;
using Telegram.Bot;
using Telegram.Bot.Types.Enums;

namespace CryptoMonitor.Infrastructure.Notifications.Services;

public sealed class TelegramNotificationSender(ITelegramBotClient botClient, IOptions<TelegramOptions> options) : ITelegramNotificationSender
{
    private readonly string _chatId = options.Value.ChatId;

    public async Task SendAsync(string message, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        await botClient.SendMessage(chatId: _chatId, text: message, parseMode: ParseMode.Html, cancellationToken: cancellationToken);
    }
}