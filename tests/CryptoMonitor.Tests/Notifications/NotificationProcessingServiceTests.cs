using CryptoMonitor.Analysis.Alerts;
using CryptoMonitor.Analysis.Alerts.Interfaces;
using CryptoMonitor.Analysis.Notifications;
using CryptoMonitor.Analysis.Notifications.Interfaces;
using CryptoMonitor.Analysis.Notifications.Services;
using CryptoMonitor.Domain.Alerts;
using CryptoMonitor.Domain.Enums;
using CryptoMonitor.Domain.Notifications;
using CryptoMonitor.Domain.Trading;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace CryptoMonitor.Tests.Notifications;

public sealed class NotificationProcessingServiceTests
{
    private readonly Mock<INotificationPolicy> _notificationPolicy = new();
    private readonly Mock<IPairNotificationStateRepository> _pairNotificationStateRepository = new();
    private readonly Mock<IPairNotificationClaimRepository> _pairNotificationClaimRepository = new();
    private readonly Mock<IDailyNotificationBudgetRepository> _dailyNotificationBudgetRepository = new();
    private readonly Mock<INotificationDeliveryClaimRepository> _deliveryClaimRepository = new();
    private readonly Mock<ITelegramNotificationSender> _telegramNotificationSender = new();
    private readonly Mock<IAlertTrackingStateRepository> _alertTrackingStateRepository = new();

    private readonly NotificationOptions _options = new()
    {
        DailyOrdinaryLimit = 12,
        OrdinaryCooldownMinutes = 30,
        DeliveryClaimLeaseMinutes = 2,
        PairNotificationLeaseMinutes = 3
    };

    private NotificationProcessingService CreateSut()
    {
        return new NotificationProcessingService(
            _notificationPolicy.Object,
            _pairNotificationStateRepository.Object,
            _pairNotificationClaimRepository.Object,
            _dailyNotificationBudgetRepository.Object,
            _deliveryClaimRepository.Object,
            _telegramNotificationSender.Object,
            _alertTrackingStateRepository.Object,
            NullLogger<NotificationProcessingService>.Instance,
            Options.Create(_options));
    }

    [Fact]
    public async Task ProcessAsync_PairClaimUnavailable_ReturnsWithoutAttemptingDelivery()
    {
        // Arrange
        var alert = CreateAlert();

        _pairNotificationClaimRepository.Setup(repository => repository.TryClaimAsync(
                alert.Pair,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((PairNotificationClaim?)null);

        var sut = CreateSut();

        // Act
        var result = await sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(NotificationProcessingStatus.PairNotificationClaimUnavailable, result.Status);

        Assert.False(result.IsPriority);

        _notificationPolicy.Verify(
            policy => policy.Evaluate(
                It.IsAny<MarketAlert>(),
                It.IsAny<PairNotificationState?>(),
                It.IsAny<DailyNotificationBudgetState?>(),
                It.IsAny<DateTimeOffset>()),
            Times.Never);

        _telegramNotificationSender.Verify(sender => sender.SendAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _deliveryClaimRepository.Verify(
            repository => repository.TryClaimAsync(
                It.IsAny<Guid>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ProcessAsync_DeliveryClaimUnavailable_ReturnsWithoutSendingNotification()
    {
        // Arrange
        var alert = CreateAlert();
        var pairClaim = new PairNotificationClaim
        {
            Pair = alert.Pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        _pairNotificationClaimRepository.Setup(repository => repository.TryClaimAsync(
                alert.Pair,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(pairClaim);

        _notificationPolicy.Setup(policy => policy.Evaluate(
                alert,
                null,
                null,
                It.IsAny<DateTimeOffset>()))
            .Returns(new NotificationPolicyResult
            {
                IsAllowed = true,
                IsPriority = false
            });

        _deliveryClaimRepository.Setup(repository => repository.TryClaimAsync(
                alert.Id,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((NotificationDeliveryClaim?)null);

        var sut = CreateSut();

        // Act
        var result = await sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(NotificationProcessingStatus.DeliveryClaimUnavailable, result.Status);

        Assert.False(result.IsDelivered);

        _dailyNotificationBudgetRepository.Verify(repository => repository.TryConsumeAsync(
                It.IsAny<DateOnly>(),
                It.IsAny<int>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _telegramNotificationSender.Verify(sender => sender.SendAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _pairNotificationClaimRepository.Verify(repository => repository.ReleaseAsync(
                pairClaim,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_DailyBudgetExhausted_ReleasesDeliveryClaimWithoutSending()
    {
        // Arrange
        var alert = CreateAlert();

        var pairClaim = new PairNotificationClaim
        {
            Pair = alert.Pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        var deliveryClaim = new NotificationDeliveryClaim
        {
            AlertId = alert.Id,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(2)
        };

        _pairNotificationClaimRepository.Setup(repository => repository.TryClaimAsync(
                alert.Pair,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(pairClaim);

        _notificationPolicy.Setup(policy => policy.Evaluate(
                alert,
                null,
                null,
                It.IsAny<DateTimeOffset>()))
            .Returns(new NotificationPolicyResult
            {
                IsAllowed = true,
                IsPriority = false
            });

        _deliveryClaimRepository.Setup(repository => repository.TryClaimAsync(
                alert.Id,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deliveryClaim);

        _dailyNotificationBudgetRepository.Setup(repository => repository.TryConsumeAsync(
                It.IsAny<DateOnly>(),
                It.IsAny<int>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((DailyNotificationBudgetState?)null);

        var sut = CreateSut();

        // Act
        var result = await sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(NotificationProcessingStatus.DailyBudgetExhausted, result.Status);

        _deliveryClaimRepository.Verify(repository => repository.ReleaseAsync(
                deliveryClaim,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _telegramNotificationSender.Verify(sender => sender.SendAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _pairNotificationClaimRepository.Verify(repository => repository.ReleaseAsync(
                pairClaim,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_OrdinaryNotificationDelivered_UpdatesNotificationState()
    {
        // Arrange
        var alert = CreateAlert();

        var pairClaim = new PairNotificationClaim
        {
            Pair = alert.Pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        var deliveryClaim = new NotificationDeliveryClaim
        {
            AlertId = alert.Id,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(2)
        };

        var trackingState = new AlertTrackingState
        {
            Pair = alert.Pair,
            Interval = alert.Interval,
            Type = alert.Type,
            CurrentEpisodeId = Guid.NewGuid(),
            CurrentAlertId = alert.Id,
            HasNotifiedCurrentEpisode = false,
            EpisodeStartedAtUtc = DateTimeOffset.UtcNow,
            LastEvaluatedAtUtc = DateTimeOffset.UtcNow
        };

        var storedTrackingState = new StoredAlertTrackingState
        {
            State = trackingState,
            Version = "test-version"
        };

        SetupSuccessfulOrdinaryDelivery(alert, pairClaim, deliveryClaim, storedTrackingState);

        _deliveryClaimRepository.Setup(repository => repository.MarkDeliveredAsync(
                deliveryClaim,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var sut = CreateSut();

        // Act
        var result = await sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(NotificationProcessingStatus.Delivered, result.Status);
        Assert.True(result.IsDelivered);
        Assert.False(result.IsPriority);
        Assert.NotNull(result.DeliveredAtUtc);

        _telegramNotificationSender.Verify(sender => sender.SendAsync(
                "Test notification",
                It.IsAny<CancellationToken>()),
            Times.Once);

        _deliveryClaimRepository.Verify(repository => repository.MarkDeliveredAsync(
                deliveryClaim,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _pairNotificationStateRepository.Verify(repository => repository.SaveAsync(
                It.Is<PairNotificationState>(state =>
                    state.Pair == alert.Pair &&
                    state.LastOrdinaryNotificationAtUtc == result.DeliveredAtUtc &&
                    state.OrdinaryCooldownUntilUtc == result.DeliveredAtUtc!.Value.AddMinutes(30)),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _alertTrackingStateRepository.Verify(repository => repository.SaveAsync(
                It.Is<AlertTrackingState>(state => state.HasNotifiedCurrentEpisode),
                storedTrackingState.Version,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _pairNotificationClaimRepository.Verify(repository => repository.ReleaseAsync(
                pairClaim,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_DeliveryClaimMarkingFails_StillUpdatesNotificationState()
    {
        // Arrange
        var alert = CreateAlert();

        var pairClaim = new PairNotificationClaim
        {
            Pair = alert.Pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        var deliveryClaim = new NotificationDeliveryClaim
        {
            AlertId = alert.Id,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(2)
        };

        var trackingState = new AlertTrackingState
        {
            Pair = alert.Pair,
            Interval = alert.Interval,
            Type = alert.Type,
            CurrentEpisodeId = Guid.NewGuid(),
            CurrentAlertId = alert.Id,
            HasNotifiedCurrentEpisode = false,
            EpisodeStartedAtUtc = DateTimeOffset.UtcNow,
            LastEvaluatedAtUtc = DateTimeOffset.UtcNow
        };

        var storedTrackingState = new StoredAlertTrackingState
        {
            State = trackingState,
            Version = "test-version"
        };

        SetupSuccessfulOrdinaryDelivery(alert, pairClaim, deliveryClaim, storedTrackingState);

        _deliveryClaimRepository.Setup(repository => repository.MarkDeliveredAsync(
                deliveryClaim,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var sut = CreateSut();

        // Act
        var result = await sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(NotificationProcessingStatus.StateUpdateFailed, result.Status);
        Assert.False(result.IsDelivered);
        Assert.NotNull(result.DeliveredAtUtc);

        _telegramNotificationSender.Verify(sender => sender.SendAsync("Test notification", It.IsAny<CancellationToken>()), Times.Once);

        _pairNotificationStateRepository.Verify(repository => repository.SaveAsync(
                It.Is<PairNotificationState>(state =>state.LastOrdinaryNotificationAtUtc == result.DeliveredAtUtc),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _alertTrackingStateRepository.Verify(repository => repository.SaveAsync(
                It.Is<AlertTrackingState>(state =>state.HasNotifiedCurrentEpisode), 
                storedTrackingState.Version,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _pairNotificationClaimRepository.Verify(repository => repository.ReleaseAsync(pairClaim, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_DeliveryClaimMarkingThrows_StillUpdatesNotificationState()
    {
        // Arrange
        var alert = CreateAlert();

        var pairClaim = new PairNotificationClaim
        {
            Pair = alert.Pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        var deliveryClaim = new NotificationDeliveryClaim
        {
            AlertId = alert.Id,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(2)
        };

        var trackingState = new AlertTrackingState
        {
            Pair = alert.Pair,
            Interval = alert.Interval,
            Type = alert.Type,
            CurrentEpisodeId = Guid.NewGuid(),
            CurrentAlertId = alert.Id,
            HasNotifiedCurrentEpisode = false,
            EpisodeStartedAtUtc = DateTimeOffset.UtcNow,
            LastEvaluatedAtUtc = DateTimeOffset.UtcNow
        };

        var storedTrackingState = new StoredAlertTrackingState
        {
            State = trackingState,
            Version = "test-version"
        };

        SetupSuccessfulOrdinaryDelivery(alert, pairClaim, deliveryClaim, storedTrackingState);

        _deliveryClaimRepository.Setup(repository => repository.MarkDeliveredAsync(
                deliveryClaim,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Storage unavailable."));

        var sut = CreateSut();

        // Act
        var result = await sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(NotificationProcessingStatus.StateUpdateFailed, result.Status);
        Assert.False(result.IsDelivered);
        Assert.NotNull(result.DeliveredAtUtc);

        _telegramNotificationSender.Verify(sender => sender.SendAsync("Test notification", It.IsAny<CancellationToken>()), Times.Once);

        _pairNotificationStateRepository.Verify(repository => repository.SaveAsync(
                It.Is<PairNotificationState>(state =>
                    state.LastOrdinaryNotificationAtUtc == result.DeliveredAtUtc),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _alertTrackingStateRepository.Verify(repository => repository.SaveAsync(
                It.Is<AlertTrackingState>(state =>
                    state.HasNotifiedCurrentEpisode),
                storedTrackingState.Version,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _pairNotificationClaimRepository.Verify(repository => repository.ReleaseAsync(pairClaim, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_TelegramThrows_ReportsOutcomeUnknownAndUpdatesCooldown()
    {
        // Arrange
        var alert = CreateAlert();

        var pairClaim = new PairNotificationClaim
        {
            Pair = alert.Pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        var deliveryClaim = new NotificationDeliveryClaim
        {
            AlertId = alert.Id,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(2)
        };

        _pairNotificationClaimRepository.Setup(repository => repository.TryClaimAsync(
                alert.Pair,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(pairClaim);

        _notificationPolicy.Setup(policy => policy.Evaluate(
                alert,
                null,
                null,
                It.IsAny<DateTimeOffset>()))
            .Returns(new NotificationPolicyResult
            {
                IsAllowed = true,
                IsPriority = false
            });

        _deliveryClaimRepository.Setup(repository => repository.TryClaimAsync(
                alert.Id,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deliveryClaim);

        _dailyNotificationBudgetRepository.Setup(repository => repository.TryConsumeAsync(
                It.IsAny<DateOnly>(),
                It.IsAny<int>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DailyNotificationBudgetState
            {
                DateUtc = DateOnly.FromDateTime(DateTime.UtcNow),
                OrdinaryNotificationsSent = 1,
                DailyLimit = 12,
                LastUpdatedAtUtc = DateTimeOffset.UtcNow
            });

        _telegramNotificationSender.Setup(sender => sender.SendAsync("Test notification", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Telegram API unavailable."));

        var sut = CreateSut();

        // Act
        var result = await sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(NotificationProcessingStatus.DeliveryOutcomeUnknown, result.Status);
        Assert.False(result.IsDelivered);
        Assert.False(result.IsPriority);
        Assert.Null(result.DeliveredAtUtc);

        _telegramNotificationSender.Verify(sender => sender.SendAsync("Test notification",It.IsAny<CancellationToken>()),
            Times.Once);

        _deliveryClaimRepository.Verify(repository => repository.ReleaseAsync(deliveryClaim, It.IsAny<CancellationToken>()),
            Times.Never);

        _deliveryClaimRepository.Verify(repository => repository.MarkDeliveredAsync(
                deliveryClaim,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _pairNotificationStateRepository.Verify(repository => repository.SaveAsync(
                It.Is<PairNotificationState>(state =>
                    state.Pair == alert.Pair &&
                    state.LastOrdinaryNotificationAtUtc != null &&
                    state.OrdinaryCooldownUntilUtc != null),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _alertTrackingStateRepository.Verify(repository => repository.SaveAsync(
                It.IsAny<AlertTrackingState>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _pairNotificationClaimRepository.Verify(repository => repository.ReleaseAsync(pairClaim, It.IsAny<CancellationToken>()), Times.Once);
    }


    [Fact]
    public async Task ProcessAsync_TelegramSendIsCancelled_UpdatesCooldownAndRethrowsCancellation()
    {
        // Arrange
        var alert = CreateAlert();

        var pairClaim = new PairNotificationClaim
        {
            Pair = alert.Pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        var deliveryClaim = new NotificationDeliveryClaim
        {
            AlertId = alert.Id,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(2)
        };

        var trackingState = new AlertTrackingState
        {
            Pair = alert.Pair,
            Interval = alert.Interval,
            Type = alert.Type,
            CurrentEpisodeId = Guid.NewGuid(),
            CurrentAlertId = alert.Id,
            HasNotifiedCurrentEpisode = false,
            EpisodeStartedAtUtc = DateTimeOffset.UtcNow,
            LastEvaluatedAtUtc = DateTimeOffset.UtcNow
        };

        var storedTrackingState = new StoredAlertTrackingState
        {
            State = trackingState,
            Version = "test-version"
        };

        SetupSuccessfulOrdinaryDelivery(alert, pairClaim, deliveryClaim, storedTrackingState);

        _telegramNotificationSender.Setup(sender => sender.SendAsync("Test notification", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException("Telegram send cancelled."));

        var sut = CreateSut();

        // Act
        await Assert.ThrowsAsync<OperationCanceledException>(() =>sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow));

        // Assert
        _telegramNotificationSender.Verify(sender => sender.SendAsync("Test notification", It.IsAny<CancellationToken>()), Times.Once);

        // Retain the delivery claim because the outcome is unknown.
        _deliveryClaimRepository.Verify(repository => repository.ReleaseAsync(deliveryClaim, It.IsAny<CancellationToken>()), Times.Never);

        _deliveryClaimRepository.Verify(repository => repository.MarkDeliveredAsync(
                deliveryClaim,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        // Best-effort cooldown update must still be attempted.
        _pairNotificationStateRepository.Verify(repository => repository.SaveAsync(
                It.Is<PairNotificationState>(state =>
                    state.Pair == alert.Pair &&
                    state.LastOrdinaryNotificationAtUtc != null &&
                    state.OrdinaryCooldownUntilUtc != null),
                It.Is<CancellationToken>(token => token == CancellationToken.None)),
            Times.Once);

        // Do not mark the alert episode as notified.
        _alertTrackingStateRepository.Verify(repository => repository.SaveAsync(
                It.IsAny<AlertTrackingState>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        // Pair claim must still be released.
        _pairNotificationClaimRepository.Verify(repository => repository.ReleaseAsync(
                pairClaim,
                It.Is<CancellationToken>(token => token == CancellationToken.None)),
            Times.Once);
    }


    [Fact]
    public async Task ProcessAsync_PolicyBlocksNotification_DoesNotAttemptDelivery()
    {
        // Arrange
        var alert = CreateAlert();

        var pairClaim = new PairNotificationClaim
        {
            Pair = alert.Pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        _pairNotificationClaimRepository.Setup(repository => repository.TryClaimAsync(
                alert.Pair,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(pairClaim);

        _pairNotificationStateRepository .Setup(repository => repository.GetAsync(
                alert.Pair,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((PairNotificationState?)null);

        _dailyNotificationBudgetRepository.Setup(repository => repository.GetAsync(
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((DailyNotificationBudgetState?)null);

        _notificationPolicy.Setup(policy => policy.Evaluate(
                alert,
                null,
                null,
                It.IsAny<DateTimeOffset>()))
            .Returns(new NotificationPolicyResult
            {
                IsAllowed = false,
                IsPriority = false,
                Reason = "Ordinary notification cooldown is active."
            });

        var sut = CreateSut();

        // Act
        var result = await sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(NotificationProcessingStatus.PolicyBlocked, result.Status);
        Assert.False(result.IsDelivered);
        Assert.False(result.IsPriority);

        _notificationPolicy.Verify(policy => policy.Evaluate(
                alert,
                null,
                null,
                It.IsAny<DateTimeOffset>()),
            Times.Once);

        _deliveryClaimRepository.Verify(repository => repository.TryClaimAsync(
                alert.Id,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _dailyNotificationBudgetRepository.Verify(repository => repository.TryConsumeAsync(
                It.IsAny<DateOnly>(),
                It.IsAny<int>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _telegramNotificationSender.Verify(sender => sender.SendAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _pairNotificationClaimRepository.Verify(repository => repository.ReleaseAsync(pairClaim, It.IsAny<CancellationToken>()), Times.Once);
    }


    [Fact]
    public async Task ProcessAsync_PriorityNotificationDelivered_BypassesOrdinaryLimits()
    {
        // Arrange
        var alert = CreateAlert(AlertType.BuyConfirmed);

        var pairClaim = new PairNotificationClaim
        {
            Pair = alert.Pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        var deliveryClaim = new NotificationDeliveryClaim
        {
            AlertId = alert.Id,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(2)
        };

        var trackingState = new AlertTrackingState
        {
            Pair = alert.Pair,
            Interval = alert.Interval,
            Type = alert.Type,
            CurrentEpisodeId = Guid.NewGuid(),
            CurrentAlertId = alert.Id,
            HasNotifiedCurrentEpisode = false,
            EpisodeStartedAtUtc = DateTimeOffset.UtcNow,
            LastEvaluatedAtUtc = DateTimeOffset.UtcNow
        };

        var storedTrackingState = new StoredAlertTrackingState
        {
            State = trackingState,
            Version = "test-version"
        };

        _pairNotificationClaimRepository.Setup(repository => repository.TryClaimAsync(
                alert.Pair,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(pairClaim);

        _pairNotificationStateRepository.Setup(repository => repository.GetAsync(
                alert.Pair,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((PairNotificationState?)null);

        _dailyNotificationBudgetRepository.Setup(repository => repository.GetAsync(
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((DailyNotificationBudgetState?)null);

        _notificationPolicy.Setup(policy => policy.Evaluate(
                alert,
                null,
                null,
                It.IsAny<DateTimeOffset>()))
            .Returns(new NotificationPolicyResult
            {
                IsAllowed = true,
                IsPriority = true
            });

        _deliveryClaimRepository.Setup(repository => repository.TryClaimAsync(
                alert.Id,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deliveryClaim);

        _telegramNotificationSender.Setup(sender => sender.SendAsync(
                "Test notification",
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _deliveryClaimRepository.Setup(repository => repository.MarkDeliveredAsync(
                deliveryClaim,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _alertTrackingStateRepository.Setup(repository => repository.GetAsync(
                alert.Pair,
                alert.Interval,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(storedTrackingState);

        var sut = CreateSut();

        // Act
        var result = await sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(NotificationProcessingStatus.Delivered, result.Status);
        Assert.True(result.IsDelivered);
        Assert.True(result.IsPriority);
        Assert.NotNull(result.DeliveredAtUtc);

        _telegramNotificationSender.Verify(sender => sender.SendAsync("Test notification", It.IsAny<CancellationToken>()), Times.Once);

        // Priority notifications must not consume the ordinary daily budget.
        _dailyNotificationBudgetRepository.Verify(repository => repository.TryConsumeAsync(
                It.IsAny<DateOnly>(),
                It.IsAny<int>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        // Priority notifications must not update ordinary pair cooldown.
        _pairNotificationStateRepository.Verify(repository => repository.SaveAsync(
                It.IsAny<PairNotificationState>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        // The alert episode should still be marked as notified.
        _alertTrackingStateRepository.Verify(repository => repository.SaveAsync(
                It.Is<AlertTrackingState>(state =>
                    state.HasNotifiedCurrentEpisode),
                storedTrackingState.Version,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _pairNotificationClaimRepository.Verify(repository => repository.ReleaseAsync(pairClaim, It.IsAny<CancellationToken>()), Times.Once);
    }


    [Fact]
    public async Task ProcessAsync_PairCooldownUpdateFails_StillUpdatesAlertTracking()
    {
        // Arrange
        var alert = CreateAlert();

        var pairClaim = new PairNotificationClaim
        {
            Pair = alert.Pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        var deliveryClaim = new NotificationDeliveryClaim
        {
            AlertId = alert.Id,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(2)
        };

        var trackingState = new AlertTrackingState
        {
            Pair = alert.Pair,
            Interval = alert.Interval,
            Type = alert.Type,
            CurrentEpisodeId = Guid.NewGuid(),
            CurrentAlertId = alert.Id,
            HasNotifiedCurrentEpisode = false,
            EpisodeStartedAtUtc = DateTimeOffset.UtcNow,
            LastEvaluatedAtUtc = DateTimeOffset.UtcNow
        };

        var storedTrackingState = new StoredAlertTrackingState
        {
            State = trackingState,
            Version = "test-version"
        };

        SetupSuccessfulOrdinaryDelivery(alert, pairClaim, deliveryClaim, storedTrackingState);

        _deliveryClaimRepository.Setup(repository => repository.MarkDeliveredAsync(
                deliveryClaim,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _pairNotificationStateRepository.Setup(repository => repository.SaveAsync(
                It.IsAny<PairNotificationState>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Pair state storage unavailable."));

        var sut = CreateSut();

        // Act
        var result = await sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(NotificationProcessingStatus.StateUpdateFailed, result.Status);
        Assert.False(result.IsDelivered);
        Assert.NotNull(result.DeliveredAtUtc);

        // Telegram accepted the notification.
        _telegramNotificationSender.Verify(sender => sender.SendAsync("Test notification", It.IsAny<CancellationToken>()), Times.Once);

        // Cooldown persistence was attempted.
        _pairNotificationStateRepository.Verify(repository => repository.SaveAsync(
                It.IsAny<PairNotificationState>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        // Tracking update must still be attempted despite cooldown failure.
        _alertTrackingStateRepository.Verify(repository => repository.SaveAsync(
                It.Is<AlertTrackingState>(state => state.HasNotifiedCurrentEpisode),
                storedTrackingState.Version,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _pairNotificationClaimRepository.Verify(repository => repository.ReleaseAsync(pairClaim, It.IsAny<CancellationToken>()), Times.Once);
    }


    [Fact]
    public async Task ProcessAsync_AlertTrackingUpdateFails_ReturnsStateUpdateFailed()
    {
        // Arrange
        var alert = CreateAlert();

        var pairClaim = new PairNotificationClaim
        {
            Pair = alert.Pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        var deliveryClaim = new NotificationDeliveryClaim
        {
            AlertId = alert.Id,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(2)
        };

        var trackingState = new AlertTrackingState
        {
            Pair = alert.Pair,
            Interval = alert.Interval,
            Type = alert.Type,
            CurrentEpisodeId = Guid.NewGuid(),
            CurrentAlertId = alert.Id,
            HasNotifiedCurrentEpisode = false,
            EpisodeStartedAtUtc = DateTimeOffset.UtcNow,
            LastEvaluatedAtUtc = DateTimeOffset.UtcNow
        };

        var storedTrackingState = new StoredAlertTrackingState
        {
            State = trackingState,
            Version = "test-version"
        };

        SetupSuccessfulOrdinaryDelivery(alert, pairClaim, deliveryClaim, storedTrackingState);

        _deliveryClaimRepository.Setup(repository => repository.MarkDeliveredAsync(
                deliveryClaim,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _alertTrackingStateRepository.Setup(repository => repository.SaveAsync(
                It.IsAny<AlertTrackingState>(),
                storedTrackingState.Version,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Alert tracking storage unavailable."));

        var sut = CreateSut();

        // Act
        var result = await sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(NotificationProcessingStatus.StateUpdateFailed, result.Status);
        Assert.False(result.IsDelivered);
        Assert.NotNull(result.DeliveredAtUtc);

        // Telegram delivery succeeded.
        _telegramNotificationSender.Verify(sender => sender.SendAsync("Test notification", It.IsAny<CancellationToken>()), Times.Once);

        // Cooldown update must succeed independently.
        _pairNotificationStateRepository.Verify(repository => repository.SaveAsync(
                It.Is<PairNotificationState>(state =>
                    state.Pair == alert.Pair &&
                    state.LastOrdinaryNotificationAtUtc == result.DeliveredAtUtc),
                It.IsAny<CancellationToken>()),
            Times.Once);

        // Alert tracking persistence was attempted.
        _alertTrackingStateRepository.Verify(repository => repository.SaveAsync(
                It.Is<AlertTrackingState>(state => state.HasNotifiedCurrentEpisode),
                storedTrackingState.Version,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _pairNotificationClaimRepository.Verify(repository => repository.ReleaseAsync(pairClaim, It.IsAny<CancellationToken>()), Times.Once);
    }


    [Fact]
    public async Task ProcessAsync_PairClaimReleaseFails_DoesNotOverrideDeliveryResult()
    {
        // Arrange
        var alert = CreateAlert();

        var pairClaim = new PairNotificationClaim
        {
            Pair = alert.Pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        var deliveryClaim = new NotificationDeliveryClaim
        {
            AlertId = alert.Id,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(2)
        };

        var trackingState = new AlertTrackingState
        {
            Pair = alert.Pair,
            Interval = alert.Interval,
            Type = alert.Type,
            CurrentEpisodeId = Guid.NewGuid(),
            CurrentAlertId = alert.Id,
            HasNotifiedCurrentEpisode = false,
            EpisodeStartedAtUtc = DateTimeOffset.UtcNow,
            LastEvaluatedAtUtc = DateTimeOffset.UtcNow
        };

        var storedTrackingState = new StoredAlertTrackingState
        {
            State = trackingState,
            Version = "test-version"
        };

        SetupSuccessfulOrdinaryDelivery(alert, pairClaim, deliveryClaim, storedTrackingState);

        _deliveryClaimRepository.Setup(repository => repository.MarkDeliveredAsync(
                deliveryClaim,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _pairNotificationClaimRepository.Setup(repository => repository.ReleaseAsync(
                pairClaim,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Pair claim storage unavailable."));

        var sut = CreateSut();

        // Act
        var result = await sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(NotificationProcessingStatus.Delivered, result.Status);
        Assert.True(result.IsDelivered);
        Assert.False(result.IsPriority);
        Assert.NotNull(result.DeliveredAtUtc);

        _telegramNotificationSender.Verify(sender => sender.SendAsync("Test notification", It.IsAny<CancellationToken>()), Times.Once);

        _pairNotificationStateRepository.Verify(repository => repository.SaveAsync(
                It.IsAny<PairNotificationState>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _alertTrackingStateRepository.Verify(repository => repository.SaveAsync(
                It.Is<AlertTrackingState>(state => state.HasNotifiedCurrentEpisode),
                storedTrackingState.Version,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _pairNotificationClaimRepository.Verify(repository => repository.ReleaseAsync(pairClaim, It.IsAny<CancellationToken>()), Times.Once);
    }


    [Fact]
    public async Task ProcessAsync_PriorityNotificationDeliveryFails_DoesNotUpdateOrdinaryCooldown()
    {
        // Arrange
        var alert = CreateAlert(AlertType.BuyConfirmed);

        var pairClaim = new PairNotificationClaim
        {
            Pair = alert.Pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        var deliveryClaim = new NotificationDeliveryClaim
        {
            AlertId = alert.Id,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(2)
        };

        _pairNotificationClaimRepository.Setup(repository => repository.TryClaimAsync(
                alert.Pair,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(pairClaim);

        _pairNotificationStateRepository.Setup(repository => repository.GetAsync(
                alert.Pair,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((PairNotificationState?)null);

        _dailyNotificationBudgetRepository.Setup(repository => repository.GetAsync(
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((DailyNotificationBudgetState?)null);

        _notificationPolicy.Setup(policy => policy.Evaluate(
                alert,
                null,
                null,
                It.IsAny<DateTimeOffset>()))
            .Returns(new NotificationPolicyResult
            {
                IsAllowed = true,
                IsPriority = true
            });

        _deliveryClaimRepository.Setup(repository => repository.TryClaimAsync(
                alert.Id,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deliveryClaim);

        _telegramNotificationSender.Setup(sender => sender.SendAsync(
                "Test notification",
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Telegram API unavailable."));

        var sut = CreateSut();

        // Act
        var result = await sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(NotificationProcessingStatus.DeliveryOutcomeUnknown, result.Status);
        Assert.False(result.IsDelivered);
        Assert.True(result.IsPriority);
        Assert.Null(result.DeliveredAtUtc);

        _telegramNotificationSender.Verify(sender => sender.SendAsync("Test notification", It.IsAny<CancellationToken>()), Times.Once);

        // Retain the delivery claim because the outcome is unknown.
        _deliveryClaimRepository.Verify(repository => repository.ReleaseAsync(
                deliveryClaim,
                It.IsAny<CancellationToken>()),
            Times.Never);

        _deliveryClaimRepository.Verify(repository => repository.MarkDeliveredAsync(
                deliveryClaim,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        // Priority notifications must not consume the ordinary budget.
        _dailyNotificationBudgetRepository.Verify(repository => repository.TryConsumeAsync(
                It.IsAny<DateOnly>(),
                It.IsAny<int>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        // Priority notifications must not update ordinary cooldown.
        _pairNotificationStateRepository.Verify(repository => repository.SaveAsync(
                It.IsAny<PairNotificationState>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        // No alert tracking update after an uncertain delivery.
        _alertTrackingStateRepository.Verify(repository => repository.SaveAsync(
                It.IsAny<AlertTrackingState>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _pairNotificationClaimRepository.Verify(repository => repository.ReleaseAsync(pairClaim, It.IsAny<CancellationToken>()), Times.Once);
    }


    [Fact]
    public async Task ProcessAsync_UnknownDeliveryOutcomeAndCooldownUpdateFails_PreservesUnknownOutcome()
    {
        // Arrange
        var alert = CreateAlert();

        var pairClaim = new PairNotificationClaim
        {
            Pair = alert.Pair,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(3)
        };

        var deliveryClaim = new NotificationDeliveryClaim
        {
            AlertId = alert.Id,
            ClaimToken = Guid.NewGuid(),
            ClaimedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(2)
        };

        var trackingState = new AlertTrackingState
        {
            Pair = alert.Pair,
            Interval = alert.Interval,
            Type = alert.Type,
            CurrentEpisodeId = Guid.NewGuid(),
            CurrentAlertId = alert.Id,
            HasNotifiedCurrentEpisode = false,
            EpisodeStartedAtUtc = DateTimeOffset.UtcNow,
            LastEvaluatedAtUtc = DateTimeOffset.UtcNow
        };

        var storedTrackingState = new StoredAlertTrackingState
        {
            State = trackingState,
            Version = "test-version"
        };

        SetupSuccessfulOrdinaryDelivery(alert, pairClaim, deliveryClaim, storedTrackingState);

        _telegramNotificationSender.Setup(sender => sender.SendAsync("Test notification", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Telegram API unavailable."));

        _pairNotificationStateRepository.Setup(repository => repository.SaveAsync(
                It.IsAny<PairNotificationState>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Pair state storage unavailable."));

        var sut = CreateSut();

        // Act
        var result = await sut.ProcessAsync(alert, "Test notification", DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(NotificationProcessingStatus.DeliveryOutcomeUnknown, result.Status);
        Assert.False(result.IsDelivered);
        Assert.False(result.IsPriority);
        Assert.Null(result.DeliveredAtUtc);

        // Telegram delivery was attempted.
        _telegramNotificationSender.Verify(sender => sender.SendAsync("Test notification", It.IsAny<CancellationToken>()), Times.Once);

        // Delivery claim must be retained.
        _deliveryClaimRepository.Verify(repository => repository.ReleaseAsync(
                deliveryClaim,
                It.IsAny<CancellationToken>()),
            Times.Never);

        _deliveryClaimRepository.Verify(repository => repository.MarkDeliveredAsync(
                deliveryClaim,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        // Cooldown update was attempted, but failed.
        _pairNotificationStateRepository.Verify(repository => repository.SaveAsync(
                It.IsAny<PairNotificationState>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        // Alert episode must not be marked as notified.
        _alertTrackingStateRepository.Verify(repository => repository.SaveAsync(
                It.IsAny<AlertTrackingState>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        // Pair-level claim must still be released.
        _pairNotificationClaimRepository.Verify(repository => repository.ReleaseAsync(pairClaim, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static MarketAlert CreateAlert(AlertType type = AlertType.BuyWarning)
    {
        return new MarketAlert
        {
            Id = Guid.NewGuid(),
            Pair = new TradingPair
            {
                BaseAsset = "ZEC",
                QuoteAsset = "USDT"
            },
            Interval = CandleInterval.FourHours,
            Type = type,
            Strength = SignalStrength.Weak,
            Status = AlertStatus.Active,
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TriggerPrice = 500m
        };
    }

    private void SetupSuccessfulOrdinaryDelivery(MarketAlert alert, PairNotificationClaim pairClaim, NotificationDeliveryClaim deliveryClaim,
        StoredAlertTrackingState storedTrackingState)
    {
        _pairNotificationClaimRepository.Setup(repository => repository.TryClaimAsync(
                alert.Pair,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(pairClaim);

        _notificationPolicy.Setup(policy => policy.Evaluate(
                alert,
                null,
                null,
                It.IsAny<DateTimeOffset>()))
            .Returns(new NotificationPolicyResult
            {
                IsAllowed = true,
                IsPriority = false
            });

        _deliveryClaimRepository.Setup(repository => repository.TryClaimAsync(
                alert.Id,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(deliveryClaim);

        _dailyNotificationBudgetRepository.Setup(repository => repository.TryConsumeAsync(
                It.IsAny<DateOnly>(),
                It.IsAny<int>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DailyNotificationBudgetState
            {
                DateUtc = DateOnly.FromDateTime(DateTime.UtcNow),
                OrdinaryNotificationsSent = 1,
                DailyLimit = 12,
                LastUpdatedAtUtc = DateTimeOffset.UtcNow
            });

        _alertTrackingStateRepository.Setup(repository => repository.GetAsync(
                alert.Pair,
                alert.Interval,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(storedTrackingState);
    }
}
