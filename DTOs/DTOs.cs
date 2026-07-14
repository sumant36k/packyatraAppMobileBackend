using System;

namespace MoveIt.DTOs
{
    // --- AUTH & SUPERVISOR ---
    // Inside MoveIt.API.DTOs
    public class LoginRequestDto
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
    public class AuthResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public SupervisorDto? Supervisor { get; set; }
    }
    public class SupervisorDto
    {
        public int SupervisorID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
    }

    // --- TICKETS (Supervisor App) ---
    public class TicketSummaryDto
    {
        public int TicketID { get; set; }
        public string TicketNo { get; set; } = string.Empty;
        public string FromLocation { get; set; } = string.Empty;
        public string ToLocation { get; set; } = string.Empty;
        public decimal BookingAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime PickupDate { get; set; }
    }
    public class TicketDetailDto
    {
        public int TicketID { get; set; }
        public string TicketNo { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string FromLocation { get; set; } = string.Empty;
        public string ToLocation { get; set; } = string.Empty;
        public decimal BookingAmount { get; set; }
        public DateTime PickupDate { get; set; }
        public string MovingType { get; set; } = string.Empty;
        public decimal TotalVolume { get; set; }
        public string? VehicleNumber { get; set; }
        public string? DriverName { get; set; }
        public string? DriverPhone { get; set; }
    }
    public class UpdateStatusRequestDto
    {
        public string Status { get; set; } = string.Empty;
        public int SupervisorId { get; set; }
        public string Notes { get; set; } = string.Empty;
    }

    // --- BOOKING, USERS & INVENTORY ---
    public class UserDto
    {
        public int UserID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
    public class BookingDto
    {
        public int BookingID { get; set; }
        public int UserID { get; set; }
        public DateTime PickupDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
    }
    public class InventoryItemDto
    {
        public int ItemID { get; set; }
        public string Category { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public double SizeCFT { get; set; }
    }
    public class PaymentDto
    {
        public int PaymentID { get; set; }
        public int BookingID { get; set; }
        public decimal AmountPaid { get; set; }
        public DateTime PaymentDate { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
    }
}