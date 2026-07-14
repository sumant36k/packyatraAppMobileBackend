using System;
using System.Collections.Generic;

namespace MoveIt.Models;

// ==========================================
// 1. TICKET MODEL
// ==========================================
public class Ticket
{
    public string Id { get; set; } = string.Empty;
    public string TrackingNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "scheduled"; // scheduled | active | transit | completed
    public string WorkFlowCode { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public Customer Customer { get; set; } = new();
    public Address FromAddress { get; set; } = new();
    public Address ToAddress { get; set; } = new();
    public DateTime PickupDateTime { get; set; } = DateTime.UtcNow;
    public string PickupTimeWindow { get; set; } = string.Empty;
    public int CrewCount { get; set; }
    public string Vehicle { get; set; } = string.Empty;
    public string DriverName { get; set; } = string.Empty;
    public string DriverPhone { get; set; } = string.Empty;
    public string ConsignmentSpec { get; set; } = string.Empty;
    public string TotalVolume { get; set; } = string.Empty;
    public string SpecialLoad { get; set; } = string.Empty;
    public decimal Invoice { get; set; }
    public decimal AdvancePaid { get; set; }
    public decimal BalanceDue { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public List<TicketItem> Items { get; set; } = new();
    public List<WorkflowStep> WorkflowSteps { get; set; } = new();
    public List<OrderTimeline> OrderTimeline { get; set; } = new();
    public List<InvoiceLineItem> InvoiceBreakdown { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string SupervisorId { get; set; } = string.Empty;
}

// ==========================================
// 2. CUSTOMER MODEL
// ==========================================
public class Customer
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

// ==========================================
// 3. ADDRESS MODEL
// ==========================================
public class Address
{
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Pincode { get; set; } = string.Empty;
    public double Lat { get; set; }
    public double Lng { get; set; }
}

// ==========================================
// 4. TICKET ITEM MODEL
// ==========================================
public class TicketItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Qty { get; set; }
    public string Volume { get; set; } = string.Empty;
    public string Weight { get; set; } = string.Empty;
    public bool Fragile { get; set; }
}

// ==========================================
// 5. WORKFLOW STEP MODEL
// ==========================================
public class WorkflowStep
{
    public string Id { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Phase { get; set; } = string.Empty; // pickup | transit | delivery
    public string Status { get; set; } = "pending"; // pending | active | done
    public string? CompletedAt { get; set; }
    public int PhotoCount { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Photo { get; set; }
}

// ==========================================
// 6. ORDER TIMELINE MODEL
// ==========================================
public class OrderTimeline
{
    public string Label { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public string Status { get; set; } = "pending";
}

// ==========================================
// 7. INVOICE LINE ITEM MODEL
// ==========================================
public class InvoiceLineItem
{
    public string Label { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

// ==========================================
// 8. TICKET IMAGE MODEL
// ==========================================
public class TicketImage
{
    public int Id { get; set; }
    public string TicketId { get; set; } = string.Empty;
    public string StepKey { get; set; } = string.Empty;
    public string OriginalPath { get; set; } = string.Empty;
    public string ThumbPath { get; set; } = string.Empty;
    public string OriginalUrl { get; set; } = string.Empty;
    public string ThumbUrl { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Status { get; set; } = "processing"; // processing | done | failed
    public long FileSizeInBytes { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public string UploadedBy { get; set; } = string.Empty;
}

// ==========================================
// 9. OTP RECORD MODEL
// ==========================================
public class OtpRecord
{
    public int Id { get; set; }
    public string TicketId { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // job start | delivery
    public string Code { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ==========================================
// 10. PAYMENT LINK MODEL
// ==========================================
public class PaymentLink
{
    public int Id { get; set; }
    public string TicketId { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // advance | balance | full
    public decimal Amount { get; set; }
    public string GatewayLinkId { get; set; } = string.Empty;
    public string ShortUrl { get; set; } = string.Empty;
    public string Status { get; set; } = "pending"; // pending | paid | expired
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }
}

// ==========================================
// 11. SUPERVISOR MODEL
// ==========================================
public class Supervisor
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Zone { get; set; } = string.Empty;
    public string Role { get; set; } = "Supervisor";
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

// ==========================================
// 12. CUSTOMER RATING MODEL
// ==========================================
public class CustomerRating
{
    public int Id { get; set; }
    public string TicketId { get; set; } = string.Empty;
    public int Stars { get; set; }
    public string Feedback { get; set; } = string.Empty;
    public decimal TipAmount { get; set; }
    public Dictionary<string, int> AspectRatings { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}