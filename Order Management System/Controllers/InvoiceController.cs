using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Order_Management_System.DTOs;
using Order_Management_System.Models;
using Order_Management_System.Repositories;
using Swashbuckle.AspNetCore.Annotations;

namespace Order_Management_System.Controllers
{
    [Route("api/invoices")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class InvoicesController : ControllerBase
    {
        private readonly IRepository<Invoice> _invoiceRepo;
        private readonly IRepository<Order> _orderRepo;
        private readonly IRepository<OrderItem> _orderItemRepo;

        public InvoicesController(
            IRepository<Invoice> invoiceRepo,
            IRepository<Order> orderRepo,
            IRepository<OrderItem> orderItemRepo)
        {
            _invoiceRepo = invoiceRepo;
            _orderRepo = orderRepo;
            _orderItemRepo = orderItemRepo;
        }

        [HttpGet]
        [SwaggerOperation(Summary = "Get all invoices", Description = "Retrieves a list of all system invoices.")]
        [SwaggerResponse(StatusCodes.Status200OK, "List of invoices retrieved", typeof(IEnumerable<InvoiceResponseDto>))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized, "Authentication token missing or invalid")]
        [SwaggerResponse(StatusCodes.Status403Forbidden, "User does not have Admin role")]
        public IActionResult GetAll()
        {
            var invoices = _invoiceRepo.GetAll();
            var responseDtos = invoices.Select(invoice =>
            {
                var orderItems = _orderItemRepo.GetAll()
                                               .Where(oi => oi.OrderId == invoice.OrderId)
                                               .ToList();

                var subTotal = orderItems.Sum(oi => oi.UnitPrice * oi.Quantity);
                var discountAmount = orderItems.Sum(oi => oi.Discount);

                return new InvoiceResponseDto
                {
                    InvoiceId = invoice.InvoiceId,
                    OrderId = invoice.OrderId,
                    InvoiceDate = invoice.InvoiceDate,
                    SubTotal = subTotal,
                    DiscountAmount = discountAmount,
                    TotalAmount = invoice.TotalAmount
                };
            }).ToList();

            return Ok(responseDtos);
        }



        [HttpGet("{invoiceId}")]
        [SwaggerOperation(Summary = "Get invoice by ID", Description = "Retrieves details for a specific invoice.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Invoice found", typeof(InvoiceResponseDto))]
        [SwaggerResponse(StatusCodes.Status404NotFound, "Invoice not found")]
        [SwaggerResponse(StatusCodes.Status401Unauthorized, "Unauthorized")]
        [SwaggerResponse(StatusCodes.Status403Forbidden, "Forbidden")]
        public IActionResult GetById(int invoiceId)
        {
            var invoice = _invoiceRepo.GetByID(invoiceId);
            if (invoice == null)
            {
                return NotFound($"Invoice with ID {invoiceId} not found.");
            }

            var orderItems = _orderItemRepo.GetAll()
                                           .Where(oi => oi.OrderId == invoice.OrderId)
                                           .ToList();

            var subTotal = orderItems.Sum(oi => oi.UnitPrice * oi.Quantity);
            var discountAmount = orderItems.Sum(oi => oi.Discount);

            var responseDto = new InvoiceResponseDto
            {
                InvoiceId = invoice.InvoiceId,
                OrderId = invoice.OrderId,
                InvoiceDate = invoice.InvoiceDate,
                SubTotal = subTotal,
                DiscountAmount = discountAmount,
                TotalAmount = invoice.TotalAmount
            };

            return Ok(responseDto);
        }
    }
}