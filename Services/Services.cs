using Dapper;
using Microsoft.AspNetCore.Http;
using MoveIt.DTOs;
using MoveIt.Database;

using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Threading.Tasks;

namespace MoveIt.Services
{
    // --- INTERFACES ---
   
    public interface ITicketService
    {
        Task<IEnumerable<object>> GetTicketsForSupervisorAsync(int supervisorId);
        //Task<IEnumerable<TicketSummaryDto>> GetTicketsForSupervisorAsync(int supervisorId);
        Task<TicketDetailDto?> GetTicketDetailAsync(int ticketId);
        Task<bool> UpdateTicketStatusAsync(int ticketId, string status, int supervisorId, string notes);
    }
    public interface IAttachmentService { Task<bool> UploadAttachmentAsync(string ticketId, IFormFile file, string uploadPath); }
    public interface IEarningsService { Task<decimal> GetTotalEarningsForSupervisorAsync(int supervisorId); }
    public interface IBookingService { Task<IEnumerable<BookingDto>> GetAllBookingsAsync(); }
    public interface IInventoryService { Task<IEnumerable<InventoryItemDto>> GetMasterInventoryAsync(); }
    public interface IPaymentService { Task<IEnumerable<PaymentDto>> GetPaymentsByBookingIdAsync(int bookingId); }

    // --- IMPLEMENTATIONS ---
    // Inside MoveIt.API.Services

    public interface IAuthService
    {
        Task<SupervisorDto?> ValidateSupervisorAsync(string username, string password);
    }

    public class SqlAuthService : IAuthService
    {
        private readonly IDbConnectionFactory _db;
        public SqlAuthService(IDbConnectionFactory db) { _db = db; }

        public async Task<SupervisorDto?> ValidateSupervisorAsync(string username, string password)
        {
            using var conn = _db.CreateConnection();

            // Querying UserAdmin and mapping the columns to match the frontend's expected DTO
            const string query = @"
    SELECT 
        UserId AS SupervisorID, 
        FirstName + ' ' + LastName AS Name, 
        Email, 
        Mobile AS PhoneNumber 
    FROM [dbo].[UserAdmin] 
    WHERE (FirstName = @Username OR Mobile = @Username OR Email = @Username) 
    AND Password = @Password 
    AND Active = 1;";

            return await conn.QueryFirstOrDefaultAsync<SupervisorDto>(query,
                new { Username = username, Password = password });
        }
    }

    public class SqlTicketService : ITicketService
    {
        private readonly IDbConnectionFactory _db;
        public SqlTicketService(IDbConnectionFactory db) { _db = db; }

        public async Task<IEnumerable<object>> GetTicketsForSupervisorAsync(int supervisorId)
        {
            using var conn = _db.CreateConnection();

            // We fetch the data and immediately project it into the exact structure
            // that DashboardScreen.jsx is expecting.
            const string query = @"
        SELECT 
            t.TicketNo AS Id,
            t.Status,
            CONVERT(varchar, b.PickupDate, 106) AS PickupDate,
            ts.SlotTime AS PickupTime,
            u.Name AS CustomerName,
            u.PhoneNumber AS CustomerPhone,
            t.FromLocation,
            t.ToLocation
        FROM [dbo].[Tickets] t
        INNER JOIN [dbo].[Booking] b ON t.BookingID = b.BookingID
        LEFT JOIN [dbo].[Users] u ON t.UserID = u.UserID
        LEFT JOIN [dbo].[TimeSlot] ts ON b.PickupTimeSlotID = ts.SlotID
        WHERE t.AssignedSupervisorID = @SupervisorId";

            var rawTickets = await conn.QueryAsync(query, new { SupervisorId = supervisorId });

            return rawTickets.Select(row => new
            {
                id = row.Id, // Matches ticket.id
                status = row.Status?.ToString().ToLower() ?? "pending", // Matches ticket.status
                pickupDate = row.PickupDate, // Matches ticket.pickupDate
                pickupTime = row.PickupTime ?? "TBD", // Matches ticket.pickupTime
                customer = new
                {
                    name = row.CustomerName ?? "Customer",
                    phone = row.CustomerPhone ?? ""
                }, // Matches ticket.customer.name
                from = new
                {
                    address = row.FromLocation ?? "Address pending",
                    city = "Bengaluru" // Add logic to split string if needed
                }, // Matches ticket.from.address
                to = new
                {
                    address = row.ToLocation ?? "Address pending",
                    city = "Bengaluru"
                } // Matches ticket.to.address
            });
        }
        public async Task<TicketDetailDto?> GetTicketDetailAsync(int ticketId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<TicketDetailDto>(@"
                SELECT t.TicketID, t.TicketNo, t.Status, t.FromLocation, t.ToLocation, t.BookingAmount, 
                       b.PickupDate, b.MovingType, b.TotalVolume, v.VehicleNumber, v.DriverName, v.DriverPhone
                FROM [dbo].[Tickets] t INNER JOIN [dbo].[Booking] b ON t.BookingID = b.BookingID
                LEFT JOIN [dbo].[Vehicles] v ON t.VehicleId = v.Id WHERE t.TicketID = @Id", new { Id = ticketId });
        }

        public async Task<bool> UpdateTicketStatusAsync(int ticketId, string status, int supervisorId, string notes)
        {
            using var conn = _db.CreateConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                int rows = await conn.ExecuteAsync("UPDATE [dbo].[Tickets] SET Status = @Status, UpdatedAt = GETDATE() WHERE TicketID = @Id", new { Status = status, Id = ticketId }, tx);
                if (rows == 0) { tx.Rollback(); return false; }
                await conn.ExecuteAsync("INSERT INTO [dbo].[TicketUpdates] (TicketID, Status, UpdatedBy, UpdateTimestamp, Notes) VALUES (@Id, @Status, @SupId, GETDATE(), @Notes)", new { Id = ticketId, Status = status, SupId = supervisorId, Notes = notes }, tx);
                tx.Commit(); return true;
            }
            catch { tx.Rollback(); throw; }
        }
    }

    public class SqlAttachmentService : IAttachmentService
    {
        private readonly IDbConnectionFactory _db;
        public SqlAttachmentService(IDbConnectionFactory db) { _db = db; }

        public async Task<bool> UploadAttachmentAsync(string ticketId, IFormFile file, string uploadPath)
        {
            if (file == null || file.Length == 0) return false;

            if (!Directory.Exists(uploadPath))
            {
                Directory.CreateDirectory(uploadPath);
            }

            string storedName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
            string filePath = Path.Combine(uploadPath, storedName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            using var conn = _db.CreateConnection();

            // THE FIX: A smart SQL script that finds the correct Integer ID first
            string query = @"
                DECLARE @InternalId INT;
                
                -- 1. Find the integer ID using the string TicketNo
                SELECT @InternalId = TicketID FROM [dbo].[Tickets] WHERE TicketNo = @TicketNo;

                -- 2. Only insert if we found a match
                IF @InternalId IS NOT NULL
                BEGIN
                    INSERT INTO [dbo].[TicketAttachment] 
                        (TicketId, OriginalFileName, StoredFileName, FilePath, FileSize, UploadedOn) 
                    VALUES 
                        (@InternalId, @Orig, @Stored, @Path, @Size, GETDATE());
                END";

            int rows = await conn.ExecuteAsync(query,
                new
                {
                    TicketNo = ticketId, // The string from the frontend (e.g., "TKT-LIVE-001")
                    Orig = file.FileName,
                    Stored = storedName,
                    Path = filePath,
                    Size = file.Length
                });

            return rows > 0;
        }
    }

    public class SqlEarningsService : IEarningsService
    {
        private readonly IDbConnectionFactory _db;
        public SqlEarningsService(IDbConnectionFactory db) { _db = db; }
        public async Task<decimal> GetTotalEarningsForSupervisorAsync(int supervisorId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QuerySingleAsync<decimal>("SELECT ISNULL(SUM(BookingAmount), 0) FROM [dbo].[Tickets] WHERE AssignedSupervisorID = @Id AND Status = 'Completed'", new { Id = supervisorId });
        }
    }

    public class SqlBookingService : IBookingService
    {
        private readonly IDbConnectionFactory _db;
        public SqlBookingService(IDbConnectionFactory db) { _db = db; }
        public async Task<IEnumerable<BookingDto>> GetAllBookingsAsync()
        {
            using var conn = _db.CreateConnection(); return await conn.QueryAsync<BookingDto>("SELECT * FROM [dbo].[Booking]");
        }
    }

    public class SqlInventoryService : IInventoryService
    {
        private readonly IDbConnectionFactory _db;
        public SqlInventoryService(IDbConnectionFactory db) { _db = db; }
        public async Task<IEnumerable<InventoryItemDto>> GetMasterInventoryAsync()
        {
            using var conn = _db.CreateConnection(); return await conn.QueryAsync<InventoryItemDto>("SELECT * FROM [dbo].[MasterInventory]");
        }
    }

    public class SqlPaymentService : IPaymentService
    {
        private readonly IDbConnectionFactory _db;
        public SqlPaymentService(IDbConnectionFactory db) { _db = db; }
        public async Task<IEnumerable<PaymentDto>> GetPaymentsByBookingIdAsync(int bookingId)
        {
            using var conn = _db.CreateConnection(); return await conn.QueryAsync<PaymentDto>("SELECT * FROM [dbo].[Payment] WHERE BookingID = @Id", new { Id = bookingId });
        }
    }
}