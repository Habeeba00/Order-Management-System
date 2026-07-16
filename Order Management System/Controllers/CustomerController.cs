using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Order_Management_System.DTOs;
using Order_Management_System.Models;
using Order_Management_System.Repositories;
using Swashbuckle.AspNetCore.Annotations;
using Microsoft.AspNetCore.Authorization;

namespace Order_Management_System.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json")] 
    [Consumes("application/json")] 
    [SwaggerTag("Manage customers and their order history")]
    public class CustomerController : ControllerBase
    {
        private readonly IRepository<Customer> _customerRepository;
        private readonly IRepository<Order> _orderRepository;
        private readonly IRepository<OrderItem> _orderItemRepository;

        public CustomerController(IRepository<Customer> customerRepository, IRepository<Order> orderRepository
            , IRepository<OrderItem> orderItemRepository)
        {
            _customerRepository = customerRepository;
            _orderRepository = orderRepository;
            _orderItemRepository = orderItemRepository;
        }



        [HttpGet]
        [Authorize(Roles = "Admin")]
        [SwaggerOperation(
        Summary = "Get all customers",
        Description = "Retrieves a complete list of all customers in the system. Restricted to Administrators."
        )]
        [SwaggerResponse(StatusCodes.Status200OK, "Returns the list of customers", typeof(IEnumerable<Customer>))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized, "Authentication is required. Token is missing or invalid.")]
        [SwaggerResponse(StatusCodes.Status403Forbidden, "Access denied. Only users with the 'Admin' role can access this endpoint.")]
        public IActionResult GetAll()
        {

            var customers = _customerRepository.GetAll();
            return Ok(customers);
        }




        [HttpPost]
        [SwaggerOperation(Summary = "Create a new customer", Description = "Registers a new customer in the database.")]
        [SwaggerResponse(StatusCodes.Status201Created, "Customer created successfully", typeof(Customer))]
        [SwaggerResponse(StatusCodes.Status400BadRequest, "Invalid customer data provided")]
        [SwaggerResponse(StatusCodes.Status403Forbidden, "Access denied. Only users with the 'Admin' role can access this endpoint.")]

        public IActionResult Create([FromBody] CreateCustomerDto dto)
        {
            var customer = new Customer
            {
                Name = dto.Name,
                Email = dto.Email
            };

            _customerRepository.Add(customer);
            _customerRepository.Save();

            return CreatedAtAction(nameof(GetById), new { id = customer.CustomerId }, customer);
        }





        [HttpGet("{id}")]
        [Authorize]
        [SwaggerOperation(Summary = "Get customer by ID", Description = "Retrieves detailed information for a specific customer.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Customer details found", typeof(Customer))]
        [SwaggerResponse(StatusCodes.Status404NotFound, "Customer not found")]
        public IActionResult GetById(int id)
        {
            var customer = _customerRepository.GetByID(id);
            if (customer == null)
            {
                return NotFound($"Customer with ID {id} not found.");
            }
            return Ok(customer);
        }




        [HttpGet("{customerId}/orders")]
        [Authorize]
        [SwaggerOperation(Summary = "Get customer orders", Description = "Retrieves a history of all orders placed by the specified customer.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Returns the list of customer orders", typeof(IEnumerable<OrderResponseDto>))]
        [SwaggerResponse(StatusCodes.Status404NotFound, "Customer not found")]
        public IActionResult GetCustomerOrders(int customerId)
        {
            var customer = _customerRepository.GetByID(customerId);
            if (customer == null)
            {
                return NotFound($"Customer with ID {customerId} not found.");
            }

            var customerOrders = _orderRepository.GetAll()
                                                 .Where(o => o.CustomerId == customerId)
                                                 .ToList();

            if (!customerOrders.Any())
            {
                return Ok(new { Message = "This customer doesn't have any orders yet." });
            }

            var orderIds = customerOrders.Select(o => o.OrderId).ToList();

            var relatedOrderItems = _orderItemRepository.GetAll()
                                                        .Where(oi => orderIds.Contains(oi.OrderId))
                                                        .ToList();

            var responseDtos = customerOrders.Select(order => new OrderResponseDto
            {
                OrderId = order.OrderId,
                OrderDate = order.OrderDate,
                CustomerId = order.CustomerId,
                TotalAmount = order.TotalAmount,
                PaymentMethod = order.PaymentMethod,
                Status = order.Status,
                Items = relatedOrderItems
                            .Where(oi => oi.OrderId == order.OrderId)
                            .Select(oi => new OrderItemResponseDto
                            {
                                ProductId = oi.ProductId,
                                Quantity = oi.Quantity,
                                UnitPrice = oi.UnitPrice,
                                Discount = oi.Discount
                            }).ToList()
            }).ToList();

            return Ok(responseDtos);
        }
    }
}