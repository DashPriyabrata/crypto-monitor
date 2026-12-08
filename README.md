
# CryptoMonitor

**A rule-based cryptocurrency market monitoring and alerting system built with .NET 10, Azure Functions, Binance market data, and Telegram.**

CryptoMonitor monitors cryptocurrency markets, evaluates technical indicators, identifies potential trading opportunities, and delivers structured market alerts through Telegram.

---

## Overview

Its alert lifecycle distinguishes between early warnings, confirmed signals, and directional reversals, allowing users to receive relevant market updates without being overwhelmed by repetitive notifications.

### Key Features

- **Multi-indicator analysis** — Combines EMA, RSI, MACD, ADX, volume, ATR, OBV, Bollinger Bands, support/resistance, and price action.
- **Evidence-based signals** — Each signal includes supporting, opposing, and neutral evidence.
- **Alert lifecycle management** — Tracks warning, confirmation, and reversal states.
- **Notification throttling** — Implements daily limits and cooldown periods for ordinary alerts.
- **Priority notifications** — Confirmed signals and reversals bypass ordinary notification limits.
- **Duplicate prevention** — Uses persistent state and notification claims to prevent repeated deliveries.
- **Serverless execution** — Runs periodic market evaluations using Azure Functions.
- **Telegram integration** — Delivers formatted alerts with market context and optional trade setups.
- **Test coverage** — Includes unit and storage integration tests.

---

## Architecture

CryptoMonitor follows a layered architecture that separates domain logic, technical analysis, infrastructure integrations, and execution orchestration.

```mermaid
flowchart TD
    A[Azure Functions Timer Trigger] --> B[Market Data Retrieval]
    B --> C[Binance Public REST API]
    B --> D[Market Candle Storage]
    D --> E[Market Indicator Calculator]
    E --> F[Signal Generator]
    F --> G[Alert Manager]
    G --> H[Alert Processing Service]
    H --> I[Notification Processing Service]
    I --> J[Notification Policy]
    I --> K[Notification State Storage]
    I --> L[Telegram Notification Sender]
    L --> M[Telegram Bot API]
    H --> N[Alert Tracking State]
    O[Application Insights] -.-> A
    O -.-> H
    O -.-> I
```

### Solution Structure

| Project | Responsibility |
|---|---|
| `CryptoMonitor.Domain` | Core domain models, enums, and evidence definitions |
| `CryptoMonitor.Analysis` | Technical indicators, market analysis, signal generation, alert management, and notification policies |
| `CryptoMonitor.Infrastructure` | Binance integration, Azure Storage repositories, and Telegram notifications |
| `CryptoMonitor.Functions` | Azure Functions timer trigger and application orchestration |
| `CryptoMonitor.Tests` | Unit and integration tests |

The architecture uses dependency injection to keep business logic independent of external services and infrastructure implementations.

---

## Technology Stack

| Area | Technology |
|---|---|
| Language | C# 14 |
| Framework | .NET 10 LTS |
| Application hosting | Azure Functions v4 |
| Execution model | .NET Isolated Worker |
| Market data | Binance public REST API |
| Persistence | Azure Table Storage |
| Historical data | Azure Blob Storage |
| Notifications | Telegram Bot API |
| Monitoring | Azure Application Insights |
| Testing | xUnit, Moq |
| Local storage development | Azurite |

---

## Market Monitoring

### Supported Trading Pairs

The initial monitoring configuration includes:

| Trading Pair | Market |
|---|---|
| DASH/USDT | Binance Spot |
| ZEC/USDT | Binance Spot |

The monitoring configuration is designed to support additional trading pairs.

### Evaluation Schedule

| Parameter | Configuration |
|---|---|
| Main analysis timeframe | 4 hours |
| Evaluation frequency | Every 5 minutes |
| Historical candle retrieval | Up to 1,000 candles per pair |
| Market data source | Binance public market-data endpoint |

The application periodically retrieves market data and evaluates the latest available market conditions.

Using a five-minute evaluation cycle allows the system to detect changing conditions without waiting for the next four-hour evaluation boundary.

---

## Technical Analysis

CryptoMonitor uses multiple indicators to evaluate market direction, momentum, trend strength, volatility, volume, and price structure.

### Indicators and Analysis Components

| Component | Purpose |
|---|---|
| EMA 20 / 50 / 200 | Short-, medium-, and long-term trend alignment |
| RSI (14) | Momentum and relative strength |
| MACD (12, 26, 9) | Momentum direction and confirmation |
| ADX (14) | Trend strength |
| ATR (14) | Market volatility |
| Volume | Relative trading activity |
| OBV | Volume-based directional analysis |
| Bollinger Bands (20, 2) | Volatility and price positioning |
| Support / Resistance | Identification of significant price levels |
| Price Action | Recognition of relevant candlestick patterns |
| Market Trend | Overall bullish, bearish, sideways, or unknown classification |

Indicator calculations are designed to tolerate insufficient historical data where possible. Missing indicator readings are handled explicitly rather than automatically suppressing every potential early warning.

### Signal Generation

Mandatory indicator evidence must be available for signal generation. Some additional indicators are optional for early warnings but required for stronger confirmation.

The objective is to distinguish a potentially developing opportunity from a more established market condition.

---

## Alert Lifecycle

| Alert Category | Description |
|---|---|
| Warning | An early directional signal with incomplete confirmation |
| Confirmed | A stronger signal supported by the required indicator and trend conditions |
| Reversal | A change in the previously tracked market direction |

### Alert Types

| Direction | Warning | Confirmed | Reversal |
|---|---|---|---|
| BUY | Buy Warning | Buy Confirmed | Buy Reversal |
| SELL | Sell Warning | Sell Confirmed | Sell Reversal |

This separates signal evaluation from notification delivery.

---

## Notification Management

Notification delivery is controlled independently of signal generation.

### Telegram Notifications

Alerts are delivered through a Telegram bot using structured messages.

Each notification includes:

- Alert direction and classification.
- Trading pair.
- Analysis timeframe and signal strength.
- Trigger price.
- Generation timestamp.
- Supporting, opposing, and neutral evidence.
- Trade setup information, when available.

---

## Persistence and Reliability

Azure Table Storage is used for operational state and market data persistence.

The storage layer maintains information such as:

- Historical market candles.
- Alert tracking states.
- Pair notification states.
- Daily notification budgets.
- Notification delivery claims.
- Pair notification claims.

Application Insights provides application telemetry and diagnostics.

---

## Getting Started

### Prerequisites

- .NET 10 SDK
- Azure Functions Core Tools v4
- Azurite
- A Binance market-data connection (public API; no API key required)
- A Telegram bot and destination chat
- Visual Studio or another compatible .NET development environment

### Local Development

1. Clone the repository.
2. Restore NuGet dependencies.
3. Start Azurite for local storage development.
4. Configure the required application settings and connection strings in `local.settings.json`.
5. Configure Telegram bot credentials and destination chat.
6. Build and run the Functions project locally.
7. Run the automated test suite.

---

## Deployment

The application is designed for deployment to Azure Functions using the .NET Isolated Worker model.

The intended production environment includes:

- Azure Function App (Functions runtime v4).
- Azure Storage Account.
- Azure Table Storage.
- Azure Blob Storage for historical data workflows.
- Application Insights.
- Secure application configuration for Telegram credentials and storage access.

---

## Copyright and Usage Rights

Copyright © 2026. All rights reserved.

This repository is publicly available for portfolio presentation, educational review, and inspection of the software's architecture and implementation.

**No licence is granted to copy, modify, distribute, sublicense, or commercially use this software without prior written permission from the owner.**

For permission enquiries, please contact the repository owner.
