using Binsera.Core.Connections.Enums;

namespace Binsera.Application.Connections.Services
{
    internal static class ConnectionLabels
    {
        public static string ForSender(ConnectionStatus status, int? daysLeft)
        {
            return status switch
            {
                ConnectionStatus.Pending => daysLeft.HasValue
                    ? $"Pending · waiting {Math.Max(0, daysLeft.Value)} days"
                    : "Pending",
                ConnectionStatus.Accepted => "Connected",
                ConnectionStatus.Rejected => "Your request was not accepted",
                ConnectionStatus.Withdrawn => "Withdrawn",
                ConnectionStatus.Expired => "Expired",
                ConnectionStatus.Disconnected => "Ended",
                ConnectionStatus.Blocked => "Ended",
                _ => status.ToString()
            };
        }

        public static string ForReceiver(ConnectionStatus status, int? daysLeft)
        {
            return status switch
            {
                ConnectionStatus.Pending => daysLeft.HasValue
                    ? $"Pending · {Math.Max(0, daysLeft.Value)} days left"
                    : "Pending",
                ConnectionStatus.Accepted => "Connected",
                ConnectionStatus.Rejected => "Rejected",
                ConnectionStatus.Withdrawn => "Withdrawn",
                ConnectionStatus.Expired => "Expired",
                ConnectionStatus.Disconnected => "Ended",
                ConnectionStatus.Blocked => "Ended",
                _ => status.ToString()
            };
        }

        public static string ForConnection(ConnectionStatus status)
        {
            return status switch
            {
                ConnectionStatus.Accepted => "Connected",
                ConnectionStatus.Disconnected => "Ended",
                ConnectionStatus.Blocked => "Ended",
                _ => status.ToString()
            };
        }
    }
}
