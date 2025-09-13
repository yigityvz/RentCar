using Microsoft.AspNetCore.SignalR;
using RentCar.Web.Domain;

namespace RentCar.Hubs
{
    public class PaymentHub : Hub
    {
        private static readonly HashSet<string> AdminConnections = new();

        public override async Task OnConnectedAsync()
        {
            // Admin kullanıcıları için özel grup
            if (Context.User?.IsInRole("Admin") == true)
            {
                AdminConnections.Add(Context.ConnectionId);
                await Groups.AddToGroupAsync(Context.ConnectionId, "AdminGroup");
            }
            
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            AdminConnections.Remove(Context.ConnectionId);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, "AdminGroup");
            
            await base.OnDisconnectedAsync(exception);
        }

        // Admin kullanıcılarına ödeme bildirimi gönder
        public async Task NotifyPaymentToAdmins(PaymentNotification notification)
        {
            await Clients.Group("AdminGroup").SendAsync("ReceivePaymentNotification", notification);
        }

        // Tüm admin kullanıcılarına ödeme durumu güncellemesi gönder
        public async Task NotifyPaymentStatusUpdate(int reservationId, string status, string message)
        {
            var update = new PaymentStatusUpdate
            {
                ReservationId = reservationId,
                Status = status,
                Message = message,
                Timestamp = DateTime.UtcNow
            };
            
            await Clients.Group("AdminGroup").SendAsync("ReceivePaymentStatusUpdate", update);
        }
    }

    public class PaymentNotification
    {
        public int ReservationId { get; set; }
        public string CustomerName { get; set; } = "";
        public string VehicleInfo { get; set; } = "";
        public decimal Amount { get; set; }
        public string Status { get; set; } = "";
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string Provider { get; set; } = "";
        public string PaymentId { get; set; } = "";
    }

    public class PaymentStatusUpdate
    {
        public int ReservationId { get; set; }
        public string Status { get; set; } = "";
        public string Message { get; set; } = "";
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
