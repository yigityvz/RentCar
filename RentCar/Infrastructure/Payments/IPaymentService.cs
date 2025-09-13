using System.Threading.Tasks;

namespace RentCar.Web.Infrastructure.Payments
{
    public record CheckoutInitResult(bool Success, string ConversationId, string CheckoutFormContent);

    public record PaymentResult(bool Success, string Message, int ReservationId = 0);

    public interface IPaymentService
    {
        Task<CheckoutInitResult> InitializeCheckoutAsync(int reservationId);
        Task<PaymentResult> HandleCallbackAsync(string token);
    }
}
