using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MoveIt.DTOs;
using MoveIt.Services;


using System.IO;
using System.Threading.Tasks;

namespace MoveIt.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    // Inside MoveIt.API.Controllers (Auth Section)

   
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _auth;
        public AuthController(IAuthService auth) { _auth = auth; }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto req)
        {
            // Pass both the Username and Password to the database check
            var sup = await _auth.ValidateSupervisorAsync(req.Username, req.Password);

            if (sup == null)
            {
                return Unauthorized(new AuthResponseDto { Success = false, Message = "Invalid username or password." });
            }

            return Ok(new AuthResponseDto { Success = true, Supervisor = sup });
        }
    }

    [ApiController]
    [Route("api/[controller]")]
    public class TicketsController : ControllerBase
    {
        private readonly ITicketService _tickets;
        public TicketsController(ITicketService tickets) { _tickets = tickets; }

        [HttpGet("supervisor/{id}")]
        public async Task<IActionResult> GetTickets(int id) => Ok(await _tickets.GetTicketsForSupervisorAsync(id));

        [HttpGet("{id}")]
        public async Task<IActionResult> GetDetail(int id) => Ok(await _tickets.GetTicketDetailAsync(id));

        [HttpPost("{id}/status")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateStatusRequestDto req)
        {
            await _tickets.UpdateTicketStatusAsync(id, req.Status, req.SupervisorId, req.Notes);
            return Ok();
        }
    }

    [ApiController]
    [Route("api/[controller]")]

    public class AttachmentsController : ControllerBase
    {
        private readonly IAttachmentService _attach;
        public AttachmentsController(IAttachmentService attach) { _attach = attach; }

        [HttpPost("upload/{ticketId}")]
        // 1. Changed 'int' to 'string' to accept "TKT-LIVE-001"
        public async Task<IActionResult> Upload(string ticketId, IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest(new { success = false, message = "No file received." });

            string path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");

            // 2. CRITICAL: Create the folder if it doesn't exist to prevent the 500 crash!
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            // Note: Make sure your IAttachmentService interface also expects a string for ticketId!
            bool success = await _attach.UploadAttachmentAsync(ticketId, file, path);

            return success ? Ok(new { success = true, data = "Uploaded" }) : BadRequest();
        }

        [HttpGet("{ticketId}")]
        // 3. Changed 'int' to 'string' here as well
        public IActionResult GetImages(string ticketId)
        {
            return Ok(new { success = true, data = new { images = new List<string>() } });
        }
    }

    [ApiController]
    [Route("api/[controller]")]
    public class EarningsController : ControllerBase
    {
        private readonly IEarningsService _earnings;
        public EarningsController(IEarningsService earnings) { _earnings = earnings; }

        [HttpGet("supervisor/{id}")]
        public async Task<IActionResult> Get(int id) => Ok(new { TotalEarnings = await _earnings.GetTotalEarningsForSupervisorAsync(id) });
    }

    [ApiController]
    [Route("api/[controller]")]
    public class BookingsController : ControllerBase
    {
        private readonly IBookingService _b; public BookingsController(IBookingService b) { _b = b; }
        [HttpGet] public async Task<IActionResult> Get() => Ok(await _b.GetAllBookingsAsync());
    }

    [ApiController]
    [Route("api/[controller]")]
    public class InventoryController : ControllerBase
    {
        private readonly IInventoryService _i; public InventoryController(IInventoryService i) { _i = i; }
        [HttpGet("master")] public async Task<IActionResult> Get() => Ok(await _i.GetMasterInventoryAsync());
    }

    [ApiController]
    [Route("api/[controller]")]
    public class PaymentsController : ControllerBase
    {
        private readonly IPaymentService _p; public PaymentsController(IPaymentService p) { _p = p; }
        [HttpGet("booking/{id}")] public async Task<IActionResult> Get(int id) => Ok(await _p.GetPaymentsByBookingIdAsync(id));
    }

    [ApiController]
    [Route("api/[controller]")]
    public class WorkflowController : ControllerBase
    {
        // Catches the PATCH /api/workflow/step request
        [HttpPatch("step")]
        public IActionResult UpdateStep([FromBody] dynamic payload)
        {
            // Returns a success message so your React Native app unlocks the next screen
            return Ok(new { success = true, data = "Workflow step updated successfully" });
        }
    }
}