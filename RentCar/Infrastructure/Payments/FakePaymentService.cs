using System;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using Microsoft.AspNetCore.SignalR;
using RentCar.Hubs;
using RentCar.Web.Infrastructure.Database;
using System.Collections.Generic;

namespace RentCar.Web.Infrastructure.Payments
{
    public class FakePaymentService : IPaymentService
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly IHubContext<PaymentHub> _hubContext;

        public FakePaymentService(IDbConnectionFactory dbFactory, IHubContext<PaymentHub> hubContext)
        {
            _dbFactory = dbFactory;
            _hubContext = hubContext;
        }

        public async Task<CheckoutInitResult> InitializeCheckoutAsync(int reservationId)
        {
            try
            {
                using var connection = await _dbFactory.CreateConnectionAsync();

                // 1. Rezervasyon bilgilerini al
                var reservation = await GetReservationDetailsAsync(connection, reservationId);
                if (reservation == null)
                    throw new InvalidOperationException("Rezervasyon bulunamadı.");

                // 2. Rezervasyon durumunu kontrol et
                if (reservation.Status != "Pending")
                    throw new InvalidOperationException("Bu rezervasyon ödeme için uygun değil.");

                // 3. Benzersiz conversation ID oluştur
                var conversationId = Guid.NewGuid().ToString("N");

                // 4. Ödeme işlemini veritabanına kaydet
                await SavePaymentTransactionAsync(connection, reservationId, conversationId);

                // 5. Fake checkout form HTML oluştur
                var checkoutForm = CreateFakeCheckoutForm(reservation, conversationId);

                // 6. Admin paneline bildirim gönder
                try
                {
                    await NotifyAdminsAsync(reservation, conversationId, "Fake Ödeme Başlatıldı");
                }
                catch (Exception hubEx)
                {
                    Console.WriteLine($"SignalR Error: {hubEx.Message}");
                }

                return new CheckoutInitResult(true, conversationId, checkoutForm);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Fake InitializeCheckoutAsync Error: {ex.Message}");
                throw new InvalidOperationException($"Ödeme başlatılamadı: {ex.Message}");
            }
        }

        public async Task<PaymentResult> HandleCallbackAsync(string token)
        {
            using var connection = await _dbFactory.CreateConnectionAsync();

            try
            {
                // Token'dan conversation ID'yi al (fake sistemde token = conversationId)
                var conversationId = token;

                // Ödeme işlemini başarılı olarak işaretle
                await UpdatePaymentTransactionAsync(connection, conversationId, "Success", "Fake payment successful");

                // Rezervasyon durumunu güncelle
                var reservation = await GetReservationByConversationIdAsync(connection, conversationId);
                if (reservation != null)
                {
                    await UpdateReservationStatusAsync(connection, reservation.Id, "Paid");
                }

                // Admin paneline bildirim gönder
                await NotifyAdminsAsync(reservation, conversationId, "Fake Ödeme Başarılı - Admin Onayı Bekleniyor");

                return new PaymentResult(true, "Ödeme başarılı! Admin onayı bekleniyor.", reservation?.Id ?? 0);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Fake HandleCallbackAsync Error: {ex.Message}");
                return new PaymentResult(false, $"Ödeme işlenirken hata oluştu: {ex.Message}");
            }
        }

        private async Task<dynamic?> GetReservationDetailsAsync(IDbConnection connection, int reservationId)
        {
            return await connection.QueryFirstOrDefaultAsync(@"
                SELECT r.Id, r.StartAt, r.EndAt, r.PriceTotal, r.Status,
                       v.Brand, v.Model, v.Plate, v.DailyPrice,
                       b.City, b.Name AS BranchName
                FROM Reservations r
                JOIN Vehicles v ON v.Id = r.VehicleId
                JOIN Branches b ON b.Id = r.PickupBranchId
                WHERE r.Id = @reservationId", new { reservationId });
        }

        private async Task SavePaymentTransactionAsync(IDbConnection connection, int reservationId, string conversationId)
        {
            await connection.ExecuteAsync(@"
                INSERT INTO PaymentTransactions (ReservationId, ConversationId, Status, Provider, RawResponse, CreatedAt)
                VALUES (@reservationId, @conversationId, 'Pending', 'Fake', 'Fake payment initiated', UTC_TIMESTAMP())",
                new { reservationId, conversationId });
        }

        private string CreateFakeCheckoutForm(dynamic reservation, string conversationId)
        {
            var totalPrice = reservation.PriceTotal.ToString("N2");
            var vehicleInfo = $"{reservation.Brand} {reservation.Model} ({reservation.Plate})";
            var branchInfo = $"{reservation.BranchName} - {reservation.City}";
            var dateRange = $"{reservation.StartAt:dd.MM.yyyy} - {reservation.EndAt:dd.MM.yyyy}";

            return $@"
<!DOCTYPE html>
<html lang='tr'>
<head>
    <meta charset='UTF-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <title>Güvenli Ödeme - RentCar</title>
    <style>
        body {{
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            margin: 0;
            padding: 20px;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            min-height: 100vh;
            display: flex;
            align-items: center;
            justify-content: center;
        }}
        .payment-container {{
            background: white;
            border-radius: 20px;
            padding: 40px;
            box-shadow: 0 20px 60px rgba(0,0,0,0.2);
            max-width: 500px;
            width: 100%;
        }}
        .header {{
            text-align: center;
            margin-bottom: 30px;
        }}
        .header h1 {{
            color: #2c3e50;
            margin: 0 0 10px 0;
            font-size: 28px;
        }}
        .header p {{
            color: #7f8c8d;
            margin: 0;
            font-size: 16px;
        }}
        .reservation-summary {{
            background: #f8f9fa;
            border-radius: 15px;
            padding: 20px;
            margin-bottom: 30px;
        }}
        .summary-item {{
            display: flex;
            justify-content: space-between;
            margin-bottom: 10px;
            padding: 5px 0;
        }}
        .summary-item:last-child {{
            margin-bottom: 0;
            border-top: 2px solid #e9ecef;
            padding-top: 15px;
            font-weight: bold;
            font-size: 18px;
        }}
        .form-group {{
            margin-bottom: 20px;
        }}
        .form-group label {{
            display: block;
            margin-bottom: 8px;
            color: #2c3e50;
            font-weight: 600;
        }}
        .form-group input {{
            width: 100%;
            padding: 15px;
            border: 2px solid #e9ecef;
            border-radius: 10px;
            font-size: 16px;
            transition: border-color 0.3s ease;
            box-sizing: border-box;
        }}
        .form-group input:focus {{
            outline: none;
            border-color: #667eea;
        }}
        .card-row {{
            display: grid;
            grid-template-columns: 2fr 1fr 1fr;
            gap: 15px;
        }}
        .pay-button {{
            width: 100%;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            border: none;
            padding: 18px;
            border-radius: 10px;
            font-size: 18px;
            font-weight: 600;
            cursor: pointer;
            transition: transform 0.3s ease;
        }}
        .pay-button:hover {{
            transform: translateY(-2px);
        }}
        .security-info {{
            text-align: center;
            margin-top: 20px;
            color: #7f8c8d;
            font-size: 14px;
        }}
        .security-info i {{
            color: #27ae60;
            margin-right: 5px;
        }}
    </style>
</head>
<body>
    <div class='payment-container'>
        <div class='header'>
            <h1>🔒 Güvenli Ödeme</h1>
            <p>Kredi kartı bilgilerinizi girin</p>
        </div>

        <div class='reservation-summary'>
            <div class='summary-item'>
                <span>Araç:</span>
                <span>{vehicleInfo}</span>
            </div>
            <div class='summary-item'>
                <span>Şube:</span>
                <span>{branchInfo}</span>
            </div>
            <div class='summary-item'>
                <span>Tarih:</span>
                <span>{dateRange}</span>
            </div>
            <div class='summary-item'>
                <span>Toplam:</span>
                <span>₺{totalPrice}</span>
            </div>
        </div>

        <form id='paymentForm' action='/Web/Payments/Callback' method='post'>
            <input type='hidden' name='token' value='{conversationId}'>
            
            <div class='form-group'>
                <label for='cardNumber'>Kart Numarası</label>
                <input type='text' id='cardNumber' name='cardNumber' placeholder='1234 5678 9012 3456' maxlength='19' required>
            </div>

            <div class='form-group'>
                <label for='cardHolder'>Kart Sahibi</label>
                <input type='text' id='cardHolder' name='cardHolder' placeholder='Ad Soyad' required>
            </div>

            <div class='card-row'>
                <div class='form-group'>
                    <label for='expiryMonth'>Son Kullanma Ay</label>
                    <input type='text' id='expiryMonth' name='expiryMonth' placeholder='MM' maxlength='2' required>
                </div>
                <div class='form-group'>
                    <label for='expiryYear'>Son Kullanma Yıl</label>
                    <input type='text' id='expiryYear' name='expiryYear' placeholder='YY' maxlength='2' required>
                </div>
                <div class='form-group'>
                    <label for='cvv'>CVV</label>
                    <input type='text' id='cvv' name='cvv' placeholder='123' maxlength='3' required>
                </div>
            </div>

            <button type='submit' class='pay-button'>
                ₺{totalPrice} Öde
            </button>
        </form>

        <div class='security-info'>
            <i class='fas fa-shield-alt'></i>
            SSL ile korumalı güvenli ödeme
        </div>
    </div>

    <script>
        // Kart numarası formatı
        document.getElementById('cardNumber').addEventListener('input', function(e) {{
            let value = e.target.value.replace(/\\s/g, '');
            value = value.replace(/\\D/g, '');
            value = value.replace(/(\\d{{4}})/g, '$1 ').trim();
            e.target.value = value;
        }});

        // Ay formatı (01-12)
        document.getElementById('expiryMonth').addEventListener('input', function(e) {{
            let value = e.target.value.replace(/\\D/g, '');
            if (value > 12) value = 12;
            if (value < 1) value = '';
            e.target.value = value;
        }});

        // Yıl formatı (25-99)
        document.getElementById('expiryYear').addEventListener('input', function(e) {{
            let value = e.target.value.replace(/\\D/g, '');
            if (value < 25) value = 25;
            if (value > 99) value = 99;
            e.target.value = value;
        }});

        // CVV sadece rakam
        document.getElementById('cvv').addEventListener('input', function(e) {{
            e.target.value = e.target.value.replace(/\\D/g, '');
        }});

        // Form submit
        document.getElementById('paymentForm').addEventListener('submit', function(e) {{
            e.preventDefault();
            
            // Basit validasyon
            const cardNumber = document.getElementById('cardNumber').value.replace(/\\s/g, '');
            const cardHolder = document.getElementById('cardHolder').value.trim();
            const expiryMonth = document.getElementById('expiryMonth').value;
            const expiryYear = document.getElementById('expiryYear').value;
            const cvv = document.getElementById('cvv').value;

            if (cardNumber.length !== 16) {{
                alert('Lütfen geçerli bir kart numarası girin');
                return;
            }}

            if (cardHolder.length < 3) {{
                alert('Lütfen kart sahibi adını girin');
                return;
            }}

            if (expiryMonth < 1 || expiryMonth > 12) {{
                alert('Lütfen geçerli bir ay girin');
                return;
            }}

            if (expiryYear < 25 || expiryYear > 99) {{
                alert('Lütfen geçerli bir yıl girin');
                return;
            }}

            if (cvv.length !== 3) {{
                alert('Lütfen geçerli bir CVV girin');
                return;
            }}

            // Form gönder
            this.submit();
        }});
    </script>
</body>
</html>";
        }

        private async Task<dynamic?> GetReservationByConversationIdAsync(IDbConnection connection, string conversationId)
        {
            return await connection.QueryFirstOrDefaultAsync(@"
                SELECT r.Id, r.Status
                FROM Reservations r
                JOIN PaymentTransactions pt ON pt.ReservationId = r.Id
                WHERE pt.ConversationId = @conversationId
                LIMIT 1", new { conversationId });
        }

        private async Task UpdateReservationStatusAsync(IDbConnection connection, int reservationId, string status)
        {
            await connection.ExecuteAsync(@"
                UPDATE Reservations 
                SET Status = @status, UpdatedAt = UTC_TIMESTAMP()
                WHERE Id = @reservationId", new { status, reservationId });
        }

        private async Task UpdatePaymentTransactionAsync(IDbConnection connection, string conversationId, string status, string response)
        {
            await connection.ExecuteAsync(@"
                UPDATE PaymentTransactions 
                SET Status = @status, RawResponse = @response, UpdatedAt = UTC_TIMESTAMP()
                WHERE ConversationId = @conversationId", new { status, response, conversationId });
        }

        private async Task NotifyAdminsAsync(dynamic? reservation, string conversationId, string message)
        {
            try
            {
                await _hubContext.Clients.All.SendAsync("PaymentNotification", new
                {
                    Type = "Fake Payment",
                    Message = message,
                    ConversationId = conversationId,
                    ReservationId = reservation?.Id,
                    Timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Admin notification error: {ex.Message}");
            }
        }
    }
}
