using System;
using System.Collections.Generic;
using System.Text;

namespace CryptoMonitor.Domain.Enums
{
    public enum AlertStatus
    {
        Active,
        Confirmed,
        Invalidated,
        Expired,
        Closed
    }
}
