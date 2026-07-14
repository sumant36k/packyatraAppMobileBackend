using System;
using System.Collections.Generic;
using System.Linq;
using MoveIt.Models;

namespace MoveIt.Services;

public class MockDataService
{
    private static readonly List<Ticket> _tickets = SeedTickets();
    private static readonly List<TicketImage> _images = new();
    private static readonly List<OtpRecord> _otps = new();
    private static readonly List<PaymentLink> _paymentLinks = new();
    private static readonly List<CustomerRating> _ratings = new();

    public List<Ticket> GetAllTickets() => _tickets;

    public Ticket? GetTicket(string id) =>
        _tickets.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public List<Ticket> GetTicketsBySupervisor(string supervisorId) =>
        _tickets.Where(t => t.SupervisorId == supervisorId).ToList();

    public bool UpdateWorkflowStep(string ticketId, string stepKey, string status)
    {
        var ticket = GetTicket(ticketId);
        if (ticket == null) return false;

        var step = ticket.WorkflowSteps.FirstOrDefault(s => s.Key == stepKey);
        if (step == null) return false;

        step.Status = status;
        if (status.Equals("done", StringComparison.OrdinalIgnoreCase))
        {
            step.CompletedAt = DateTime.UtcNow.ToString("hh:mm tt");
        }
        ticket.UpdatedAt = DateTime.UtcNow;
        return true;
    }

    public (bool valid, string message) VerifyOtp(string ticketId, string type, string code)
    {
        // Mock: correct validation OTP is always 7382
        if (code == "7382")
        {
            UpdateWorkflowStep(ticketId, type == "job_start" ? "ws-02" : "ws-12", "done");
            return (true, "OTP verified successfully");
        }
        return (false, "Incorrect OTP. Please try again.");
    }

    public OtpRecord GenerateOtp(string ticketId, string type, string phone)
    {
        var otp = new OtpRecord
        {
            Id = _otps.Count + 1,
            TicketId = ticketId,
            Type = type,
            Code = "7382", // Mock fixed OTP
            Phone = phone,
            ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        };
        _otps.Add(otp);
        return otp;
    }

    public TicketImage AddImage(TicketImage img)
    {
        img.Id = _images.Count + 1;
        _images.Add(img);

        var step = GetTicket(img.TicketId)?.WorkflowSteps.FirstOrDefault(s => s.Key == img.StepKey);
        if (step != null)
        {
            step.PhotoCount++;
            step.Photo = img.ThumbUrl; // Map thumbnail as visual fallback
        }

        return img;
    }

    public List<TicketImage> GetImages(string ticketId, string? stepKey = null)
    {
        var q = _images.Where(i => i.TicketId == ticketId);
        if (!string.IsNullOrEmpty(stepKey) && stepKey != "all")
        {
            q = q.Where(i => i.StepKey == stepKey);
        }
        return q.OrderByDescending(i => i.UploadedAt).ToList();
    }

    public int GetTodayImageCount(string ticketId)
    {
        var today = DateTime.UtcNow.Date;
        return _images.Count(i => i.TicketId == ticketId && i.UploadedAt.Date == today);
    }

    public PaymentLink CreatePaymentLink(string ticketId, string type, decimal amount)
    {
        var link = new PaymentLink
        {
            Id = _paymentLinks.Count + 1,
            TicketId = ticketId,
            Type = type,
            Amount = amount,
            GatewayLinkId = $"pay_{Guid.NewGuid():N}",
            ShortUrl = $"https://rzp.io/l/{Guid.NewGuid().ToString()[..8]}"
        };
        _paymentLinks.Add(link);
        return link;
    }

    public CustomerRating AddRating(CustomerRating rating)
    {
        rating.Id = _ratings.Count + 1;
        _ratings.Add(rating);

        var ticket = GetTicket(rating.TicketId);
        if (ticket != null)
        {
            ticket.Status = "completed";
            UpdateWorkflowStep(rating.TicketId, "ws-15", "done");
        }
        return rating;
    }

    public Supervisor? AuthenticateSupervisor(string email, string password)
    {
        // Mock Auth accepting valid moveit.com accounts
        if (email.Contains("moveit.com"))
        {
            return new Supervisor
            {
                Id = "SUP-001",
                Name = "Rajesh Kumar",
                Email = email,
                Zone = "Zone 4",
                Role = "Supervisor",
                IsActive = true
            };
        }
        return null;
    }

    private static List<Ticket> SeedTickets()
    {
        return new List<Ticket>
        {
            // Ticket 1: Priya Sharma (Premium Residential Move)
            new() {
                Id = "TKT-2024-0091",
                TrackingNumber = "MV2024062800891",
                Status = "active",
                WorkFlowCode = "WF-HH-PREMIUM-03",
                SupervisorId = "SUP-001",
                Customer = new Customer { Name = "Priya Sharma", Phone = "+91 98765 43210", Email = "priya@gmail.com" },
                FromAddress = new Address { Street = "14 Marine Drive, Bandra West", City = "Mumbai", Pincode = "400050", Lat = 19.0596, Lng = 72.8295 },
                ToAddress = new Address { Street = "Tower 3, Cyber City", City = "Gurugram", Pincode = "122002", Lat = 28.4595, Lng = 77.0266 },
                PickupDateTime = DateTime.Today.AddHours(9),
                PickupTimeWindow = "09:00 - 13:00",
                CrewCount = 3,
                Vehicle = "MH-04-AB-1234 (26ft truck)",
                DriverName = "Suresh Patil",
                DriverPhone = "+91 99887 12345",
                ConsignmentSpec = "Household + Office",
                TotalVolume = "1,240 cu ft",
                SpecialLoad = "Piano (upright), Aquarium (120L)",
                Invoice = 48500m,
                AdvancePaid = 10000m,
                BalanceDue = 38500m,
                InvoiceNumber = "INV-2024-0091",
                Items = new List<TicketItem>
                {
                    new() { Id = 1, Name = "Sofa set 3+1+1", Qty = 3, Volume = "180 cf", Weight = "210 kg", Fragile = false },
                    new() { Id = 2, Name = "Dining table (6-seater)", Qty = 1, Volume = "65 cf", Weight = "45 kg", Fragile = false },
                    new() { Id = 3, Name = "Piano (upright)", Qty = 1, Volume = "120 cf", Weight = "280 kg", Fragile = true },
                    new() { Id = 4, Name = "Wardrobe (3-door)", Qty = 2, Volume = "95 cf", Weight = "130 kg", Fragile = false },
                    new() { Id = 5, Name = "King bed + mattress", Qty = 1, Volume = "85 cf", Weight = "90 kg", Fragile = false },
                    new() { Id = 6, Name = "Aquarium (120L)", Qty = 1, Volume = "35 cf", Weight = "50 kg", Fragile = true },
                    new() { Id = 7, Name = "TV (65\\\")", Qty = 1, Volume = "40 cf", Weight = "30 kg", Fragile = true },
                    new() { Id = 8, Name = "Standard boxes", Qty = 34, Volume = "620 cf", Weight = "340 kg", Fragile = false }
                },
                WorkflowSteps = GenerateDefaultWorkflowSteps("done", 4),
                OrderTimeline = new List<OrderTimeline>
                {
                    new() { Label = "Job scheduled", Time = "27 Jun - 4:30 PM", Status = "done" },
                    new() { Label = "Vehicle initiated", Time = "28 Jun - 8:00 AM", Status = "done" },
                    new() { Label = "Site operation started", Time = "28 Jun - 9:00 AM", Status = "active" },
                    new() { Label = "Transit to destination", Time = "Est. 12:30 PM", Status = "pending" },
                    new() { Label = "Delivery confirmed", Time = "Est. 28 Jun - 6:00 PM", Status = "pending" }
                },
                InvoiceBreakdown = new List<InvoiceLineItem>
                {
                    new() { Label = "Base service", Amount = 38000m },
                    new() { Label = "Special load - Piano", Amount = 6500m },
                    new() { Label = "Extra inventory added", Amount = 1800m },
                    new() { Label = "GST 18%", Amount = 2200m }
                }
            },

            // Ticket 2: Anil Mehta (Commercial Relocation)
            new() {
                Id = "TKT-2024-0092",
                TrackingNumber = "MV2024062800892",
                Status = "scheduled",
                WorkFlowCode = "WF-OFFICE-STD-01",
                SupervisorId = "SUP-001",
                Customer = new Customer { Name = "Anil Mehta", Phone = "+91 91234 56789", Email = "anil@company.com" },
                FromAddress = new Address { Street = "Plot 22, Andheri Industrial Estate", City = "Mumbai", Pincode = "400093", Lat = 19.1158, Lng = 72.8564 },
                ToAddress = new Address { Street = "Block B, Sector 62", City = "Noida", Pincode = "201309", Lat = 28.6276, Lng = 77.3724 },
                PickupDateTime = DateTime.Today.AddHours(14),
                PickupTimeWindow = "14:00 - 18:00",
                CrewCount = 2,
                Vehicle = "MH-04-CD-5678 (14ft truck)",
                DriverName = "Ramesh Gupta",
                DriverPhone = "+91 99887 67890",
                ConsignmentSpec = "Office relocation",
                TotalVolume = "480 cu ft",
                SpecialLoad = "Server rack, UPS systems",
                Invoice = 22000m,
                AdvancePaid = 5000m,
                BalanceDue = 17000m,
                InvoiceNumber = "INV-2024-0092",
                Items = new List<TicketItem>
                {
                    new() { Id = 1, Name = "Office desks", Qty = 8, Volume = "160 cf", Weight = "200 kg", Fragile = false },
                    new() { Id = 2, Name = "Office chairs", Qty = 12, Volume = "96 cf", Weight = "120 kg", Fragile = false },
                    new() { Id = 3, Name = "Server rack", Qty = 1, Volume = "40 cf", Weight = "80 kg", Fragile = true },
                    new() { Id = 4, Name = "UPS systems", Qty = 2, Volume = "24 cf", Weight = "60 kg", Fragile = true },
                    new() { Id = 5, Name = "Filing cabinets", Qty = 4, Volume = "80 cf", Weight = "100 kg", Fragile = false },
                    new() { Id = 6, Name = "Boxes (files)", Qty = 10, Volume = "80 cf", Weight = "80 kg", Fragile = false }
                },
                WorkflowSteps = GenerateDefaultWorkflowSteps("pending", 0),
                OrderTimeline = new List<OrderTimeline>
                {
                    new() { Label = "Job scheduled", Time = "27 Jun - 6:00 PM", Status = "done" },
                    new() { Label = "Vehicle assigned", Time = "28 Jun - 10:00 AM", Status = "done" },
                    new() { Label = "Site operation", Time = "Est. 14:00 PM", Status = "pending" },
                    new() { Label = "Delivery", Time = "Est. 29 Jun", Status = "pending" }
                },
                InvoiceBreakdown = new List<InvoiceLineItem>
                {
                    new() { Label = "Base service", Amount = 16000m },
                    new() { Label = "Special load - Server rack", Amount = 3500m },
                    new() { Label = "IT equipment handling", Amount = 1200m },
                    new() { Label = "GST 18%", Amount = 1300m }
                }
            },

            // Ticket 3: Sunita Reddy (Standard Residential Move)
            new() {
                Id = "TKT-2024-0093",
                TrackingNumber = "MV2024062800893",
                Status = "transit",
                WorkFlowCode = "WF-HH-STD-02",
                SupervisorId = "SUP-001",
                Customer = new Customer { Name = "Sunita Reddy", Phone = "+91 97654 32100", Email = "sunita@gmail.com" },
                FromAddress = new Address { Street = "7/B Koramangala 4th Block", City = "Bengaluru", Pincode = "560034", Lat = 12.9344, Lng = 77.6244 },
                ToAddress = new Address { Street = "Flat 12, Whitefield Main Rd", City = "Bengaluru", Pincode = "560066", Lat = 12.9698, Lng = 77.7499 },
                PickupDateTime = DateTime.Today.AddHours(7),
                PickupTimeWindow = "07:00 - 10:00",
                CrewCount = 4,
                Vehicle = "KA-01-MN-9988 (20ft truck)",
                DriverName = "Venkat Rao",
                DriverPhone = "+91 99887 99001",
                ConsignmentSpec = "2BHK Household",
                TotalVolume = "620 cu ft",
                SpecialLoad = "None",
                Invoice = 18500m,
                AdvancePaid = 18500m,
                BalanceDue = 0m,
                InvoiceNumber = "INV-2024-0093",
                Items = new List<TicketItem>
                {
                    new() { Id = 1, Name = "Sofa (3-seater)", Qty = 1, Volume = "60 cf", Weight = "80 kg", Fragile = false },
                    new() { Id = 2, Name = "Double bed x2", Qty = 2, Volume = "90 cf", Weight = "120 kg", Fragile = false },
                    new() { Id = 3, Name = "Refrigerator", Qty = 1, Volume = "35 cf", Weight = "65 kg", Fragile = true },
                    new() { Id = 4, Name = "Washing machine", Qty = 1, Volume = "25 cf", Weight = "55 kg", Fragile = false },
                    new() { Id = 5, Name = "Standard boxes", Qty = 22, Volume = "390 cf", Weight = "220 kg", Fragile = false }
                },
                WorkflowSteps = GenerateDefaultWorkflowSteps("done", 9),
                OrderTimeline = new List<OrderTimeline>
                {
                    new() { Label = "Job scheduled", Time = "27 Jun - 5:00 PM", Status = "done" },
                    new() { Label = "Pickup complete", Time = "28 Jun - 9:30 AM", Status = "done" },
                    new() { Label = "In transit", Time = "28 Jun - 10:00 AM", Status = "active" },
                    new() { Label = "Delivery", Time = "Est. 28 Jun - 1:00 PM", Status = "pending" }
                },
                InvoiceBreakdown = new List<InvoiceLineItem>
                {
                    new() { Label = "Base service", Amount = 14000m },
                    new() { Label = "Appliance handling", Amount = 2800m },
                    new() { Label = "GST 18%", Amount = 1700m }
                }
            }
        };
    }

    private static List<WorkflowStep> GenerateDefaultWorkflowSteps(string firstStatus, int doneUpTo)
    {
        var allSteps = new List<(string Key, string Label, string Phase, string Desc)>
        {
            ("ws-01", "Job assignment", "pickup", "Job assigned to supervisor and crew."),
            ("ws-02", "OTP start label", "pickup", "Supervisor validates customer start OTP."),
            ("ws-03", "Before packing photos", "pickup", "Site documented before packing."),
            ("ws-04", "Damage photos", "pickup", "Capture existing damage."),
            ("ws-05", "Packing complete", "pickup", "Upload photos after packing."),
            ("ws-06", "Extra inventory", "pickup", "Add items not in original manifest."),
            ("ws-07", "Customer signature", "pickup", "Customer signs to confirm pickup."),
            ("ws-08", "Payment link", "pickup", "Send advance payment link."),
            ("ws-09", "Warehouse arrival", "transit", "Confirm goods at warehouse."),
            ("ws-10", "Dispatch complete", "transit", "Vehicle dispatched from warehouse."),
            ("ws-11", "Delivery arrival", "delivery", "Crew arrived at delivery address."),
            ("ws-12", "Delivery OTP", "delivery", "Customer OTP to confirm delivery."),
            ("ws-13", "Unpacking photos", "delivery", "Document unloading."),
            ("ws-14", "Final signature", "delivery", "Customer final sign off."),
            ("ws-15", "Rating feedback", "delivery", "Customer rates the service."),
            ("ws-16", "Final payment", "delivery", "Collect remaining balance.")
        };

        var workflowList = new List<WorkflowStep>();
        for (int i = 0; i < allSteps.Count; i++)
        {
            var meta = allSteps[i];
            var currentStatus = "pending";

            if (i < doneUpTo) currentStatus = "done";
            else if (i == doneUpTo) currentStatus = firstStatus;

            workflowList.Add(new WorkflowStep
            {
                Id = meta.Key,
                Key = meta.Key,
                Label = meta.Label,
                Phase = meta.Phase,
                Status = currentStatus,
                Description = meta.Desc,
                PhotoCount = currentStatus == "done" ? 2 : 0,
                CompletedAt = currentStatus == "done" ? "09:10 AM" : null
            });
        }

        return workflowList;
    }
}