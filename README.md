
# CryptoMonitor

A rule-based cryptocurrency market monitor built with .NET 10 and Azure Functions. It evaluates Binance market data and sends structured alerts through Telegram.

Its alert lifecycle distinguishes between early warnings, confirmed signals, and directional reversals.
## Features

- **Multi-indicator analysis**: EMA, RSI, MACD, ADX, ATR, OBV, volume, Bollinger Bands, support/resistance, and price action.
- Evidence-based warnings, confirmed signals, and reversals.
- **Notification throttling**: Notification cooldowns, daily limits, and duplicate-delivery protection.
- Azure Table Storage for market and notification state; Application Insights for telemetry.
- Unit and storage integration tests.

## Architecture

The solution separates domain models, analysis, infrastructure integrations, and Azure Functions orchestration.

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

| Project | Responsibility |
|---|---|
| `CryptoMonitor.Domain` | Domain models and evidence definitions |
| `CryptoMonitor.Analysis` | Indicators, signal generation, alerts, and notification policies |
| `CryptoMonitor.Infrastructure` | Binance, Azure Storage, and Telegram integrations |
| `CryptoMonitor.Functions` | Timer-triggered application orchestration |
| `CryptoMonitor.Tests` | Unit and integration tests |

## Run Locally

### Prerequisites

- .NET 10 SDK
- Azure Functions Core Tools v4
- Azurite
- A Binance market-data connection (public API; no API key required)
- A Telegram bot and destination chat
- Visual Studio or another compatible .NET development environment

### Steps
1. Start Azurite.
2. Configure local Function settings and credentials in `local.settings.json` (keep this file local; do not commit secrets).
3. Restore, build, and test:

   ```sh
   dotnet restore CryptoMonitor.slnx
   dotnet build CryptoMonitor.slnx
   dotnet test CryptoMonitor.slnx
   ```

4. Run the Functions project with Azure Functions Core Tools.

## Deployment

The Functions app is deployable to Azure Functions v4 using the .NET isolated worker. Configure storage and Telegram settings securely in the deployment environment. The GitHub Actions workflow deploys on pushes to `main` and manual dispatch.

## Copyright and Usage

Copyright © 2026. All rights reserved. This repository is available for portfolio presentation, educational review, and inspection. 
**No licence is granted to copy, modify, distribute, sublicense, or commercially use this software without prior written permission from the owner.**
