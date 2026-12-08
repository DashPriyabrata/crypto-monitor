using System;
using System.Collections.Generic;
using System.Text;

namespace CryptoMonitor.Domain.Enums
{
    public enum AlertType
    {
        BuyWarning,
        BuyConfirmed,
        BuyReversal,

        SellWarning,
        SellConfirmed,
        SellReversal
    }
}
