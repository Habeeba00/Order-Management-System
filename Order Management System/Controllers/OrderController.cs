using System;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Order_Management_System.DTOs;
using Order_Management_System.Models;
using Order_Management_System.Models.Enums;
using Order_Management_System.Repositories;
using Order_Management_System.Services;
using Swashbuckle.AspNetCore.Annotations;

namespace Order_Management_System.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json")] 
    [Consumes("application/json")]
    [SwaggerTag("Manage orders, processing, and retrieval.")]
    public class OrderController : ControllerBase
    {
        private readonly IRepository<Order> _orderRepo;
        private readonly IRepository<Product> _productRepo;
        private readonly IRepository<Invoice> _invoiceRepo;
        private readonly IDiscountService _discountService;
        private readonly IRepository<OrderItem> _orderItemRepo;
        private readonly IRepository<Customer> _customerRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;

        public OrderController(
            IRepository<Order> orderRepo,
            IRepository<Product> productRepo,
            IRepository<Invoice> invoiceRepo,
            IDiscountService discountService,
            IRepository<OrderItem> orderItemRepo,
            UserManager<ApplicationUser> userManager,
            IRepository<Customer> customerRepository  ,
            IEmailService emailService
            )
        {
            _orderRepo = orderRepo;
            _productRepo = productRepo;
            _invoiceRepo = invoiceRepo;
            _discountService = discountService;
            _orderItemRepo = orderItemRepo;
            _userManager = userManager;
            _customerRepository = customerRepository;
            _emailService= emailService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        [SwaggerOperation(Summary = "Get all orders", Description = "Admin-only access to view all orders.")]
        [SwaggerResponse(StatusCodes.Status200OK, "List of orders", typeof(IEnumerable<Order>))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized, "Unauthorized")]
        [SwaggerResponse(StatusCodes.Status403Forbidden, "Forbidden")]
        public IActionResult GetAll() => Ok(_orderRepo.GetAll());



        [HttpGet("{id}")]
        [Authorize]
        [SwaggerOperation(
            Summary = "Get order by ID",
            Description = "Retrieves detailed information of an order, including all related order items, calculation metrics, and pricing."
        )]
        [SwaggerResponse(StatusCodes.Status200OK, "Order details retrieved successfully", typeof(OrderResponseDto))]
        [SwaggerResponse(StatusCodes.Status404NotFound, "Order with the specified ID was not found")]
        public IActionResult GetById(int id)
        {
            var order = _orderRepo.GetByID(id);
            if (order == null) return NotFound();

            var orderItems = _orderItemRepo.GetAll()
                                           .Where(oi => oi.OrderId == id)
                                           .ToList();

            var responseDto = new OrderResponseDto
            {
                OrderId = order.OrderId,
                OrderDate = order.OrderDate,
                CustomerId = order.CustomerId,
                TotalAmount = order.TotalAmount,
                PaymentMethod = order.PaymentMethod, 
                Status = order.Status,        
                Items = orderItems.Select(oi => new OrderItemResponseDto
                {
                    ProductId = oi.ProductId,
                    Quantity = oi.Quantity,
                    UnitPrice = oi.UnitPrice,
                    Discount = oi.Discount
                }).ToList()
            };

            return Ok(responseDto);
        }




        [HttpPost]
        [Authorize(Roles = "Customer")]
        [SwaggerOperation(Summary = "Create a new order", Description = "Allows users to create a new order.")]
        [SwaggerResponse(StatusCodes.Status201Created, "Order created", typeof(OrderResponseDto))]
        [SwaggerResponse(StatusCodes.Status400BadRequest, "Bad Request")]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDto dto)
        {
            if (dto.Items == null || !dto.Items.Any())
                return BadRequest("Orders must contain at least one item.");

            var username = User.Identity.Name;

            var identityUser = await _userManager.FindByNameAsync(username);
            if (identityUser == null)
                return Unauthorized("User identity could not be verified.");

            var customerProfile = _customerRepository.GetAll()
                                                     .FirstOrDefault(c => c.Email == identityUser.Email);

            if (customerProfile == null)
                return BadRequest("You do not have a customer profile set up yet.");

            //
            int secureCustomerId = customerProfile.CustomerId;

            var order = new Order
            {
                CustomerId = secureCustomerId,
                PaymentMethod = dto.PaymentMethod,
                Status = OrderStatus.Pending,
                OrderDate = DateTime.UtcNow
            };

            decimal runningTotal = 0;

            foreach (var item in dto.Items)
            {
                var product = _productRepo.GetByID(item.ProductId);
                if (product == null)
                    return BadRequest($"Product with ID {item.ProductId} doesn't exist.");

                if (product.Stock < item.Quantity)
                    return BadRequest($"Insufficient stock for {product.Name}. Available: {product.Stock}");

                product.Stock -= item.Quantity;
                _productRepo.Update(product);

                var orderItem = new OrderItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = product.Price
                };

                runningTotal += product.Price * item.Quantity;
                order.OrderItems.Add(orderItem);
            }

            decimal discountPercentage = _discountService.CalculateDiscountPercentage(runningTotal);
            decimal discountValue = runningTotal * discountPercentage;

            order.TotalAmount = runningTotal - discountValue;

            foreach (var oi in order.OrderItems)
            {
                oi.Discount = oi.UnitPrice * oi.Quantity * discountPercentage;
            }

            _orderRepo.Add(order);
            _orderRepo.Save();

            var invoice = new Invoice
            {
                OrderId = order.OrderId,
                InvoiceDate = DateTime.UtcNow,
                TotalAmount = order.TotalAmount
            };
            _invoiceRepo.Add(invoice);
            _invoiceRepo.Save();

            var responseDto = new OrderResponseDto
            {
                OrderId = order.OrderId,
                OrderDate = order.OrderDate,
                CustomerId = order.CustomerId,
                TotalAmount = order.TotalAmount,
                PaymentMethod = order.PaymentMethod, 
                Status = order.Status,              
                Items = order.OrderItems.Select(oi => new OrderItemResponseDto
                {
                    ProductId = oi.ProductId,
                    Quantity = oi.Quantity,
                    UnitPrice = oi.UnitPrice,
                    Discount = oi.Discount
                }).ToList()
            };

            return CreatedAtAction(nameof(GetById), new { id = order.OrderId }, responseDto);
        }




        [HttpPut("{orderId}/status")]
        [Authorize(Roles = "Admin")]
        [SwaggerOperation(
         Summary = "Update order status",
         Description = "Admin-only. Updates only the order's status (e.g., Pending -> Shipped) and triggers an email notification to the customer."
         )]
        [SwaggerResponse(StatusCodes.Status200OK, "Status updated successfully", typeof(OrderResponseDto))]
        [SwaggerResponse(StatusCodes.Status404NotFound, "Order not found")]
        [SwaggerResponse(StatusCodes.Status401Unauthorized, "Unauthorized")]
        [SwaggerResponse(StatusCodes.Status403Forbidden, "Forbidden")]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, [FromBody] UpdateOrderStatusDto dto)
        {
            var order = _orderRepo.GetByID(orderId);
            if (order == null)
                return NotFound($"Order with ID {orderId} not found.");

            order.Status = dto.Status;
            _orderRepo.Update(order);
            _orderRepo.Save();

            var customer = _customerRepository.GetByID(order.CustomerId);
            if (customer != null)
            {
                await _emailService.SendOrderStatusChangedEmailAsync(
                    customer.Email, order.OrderId, order.Status.ToString());
            }

            var orderItems = _orderItemRepo.GetAll()
                                           .Where(oi => oi.OrderId == orderId)
                                           .ToList();

            var responseDto = new OrderResponseDto
            {
                OrderId = order.OrderId,
                OrderDate = order.OrderDate,
                CustomerId = order.CustomerId,
                TotalAmount = order.TotalAmount,
                PaymentMethod = order.PaymentMethod,
                Status = order.Status,
                Items = orderItems.Select(oi => new OrderItemResponseDto
                {
                    ProductId = oi.ProductId,
                    Quantity = oi.Quantity,
                    UnitPrice = oi.UnitPrice,
                    Discount = oi.Discount
                }).ToList()
            };

            return Ok(responseDto);
        }

    }
}