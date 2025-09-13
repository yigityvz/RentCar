namespace RentCar.Web.Domain;

public class PaymentTransaction
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public string Provider { get; set; } = "iyzico";
    public string ConversationId { get; set; } = Guid.NewGuid().ToString("N");
    public string? Token { get; set; }
    public string? PaymentId { get; set; }
    public string Status { get; set; } = "Init"; // Init/Success/Failure
    public string RawResponse { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
