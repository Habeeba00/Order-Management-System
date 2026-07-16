using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Order_Management_System.Models;
using Order_Management_System.Repositories;
using Swashbuckle.AspNetCore.Annotations;

namespace Order_Management_System.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json")]
    [Consumes("application/json")]
    public class ProductController : ControllerBase
    {
        private readonly IRepository<Product> _productRepo;

        public ProductController(IRepository<Product> productRepo)
        {
            _productRepo = productRepo;
        }


        [HttpGet]
        [SwaggerOperation(
        Summary = "Get all products",
        Description = "Retrieves a complete list of all products currently available in the database.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Products retrieved successfully", typeof(IEnumerable<Product>))]
        public IActionResult GetAll() => Ok(_productRepo.GetAll());



        [HttpGet("{id}")]
        [SwaggerOperation(
            Summary = "Get product by ID",
            Description = "Retrieves the details of a specific product by its unique identifier."
        )]
        [SwaggerResponse(StatusCodes.Status200OK, "Product found", typeof(Product))]
        [SwaggerResponse(StatusCodes.Status404NotFound, "Product with the specified ID was not found")]
        public IActionResult GetById(int id)
        {
            var product = _productRepo.GetByID(id);
            return product == null ? NotFound() : Ok(product);
        }



        [HttpPost]
        [Authorize(Roles = "Admin")]
        [SwaggerOperation(Summary = "Create product", Description = "Admin-only access to add a new product.")]
        [SwaggerResponse(StatusCodes.Status201Created, "Product created", typeof(Product))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized, "Unauthorized")]
        [SwaggerResponse(StatusCodes.Status403Forbidden, "Forbidden")]
        public IActionResult Create([FromBody] Product product)
        {
            _productRepo.Add(product);
            _productRepo.Save();
            return CreatedAtAction(nameof(GetById), new { id = product.ProductId }, product);
        }


        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        [SwaggerOperation(Summary = "Update product", Description = "Admin-only access to update product details.")]
        [SwaggerResponse(StatusCodes.Status204NoContent, "Update successful")]
        [SwaggerResponse(StatusCodes.Status404NotFound, "Product not found")]
        [SwaggerResponse(StatusCodes.Status401Unauthorized, "Unauthorized")]
        [SwaggerResponse(StatusCodes.Status403Forbidden, "Forbidden")]
        public IActionResult Update(int id, [FromBody] Product updatedProduct)
        {
            var product = _productRepo.GetByID(id);
            if (product == null) return NotFound();

            product.Name = updatedProduct.Name;
            product.Price = updatedProduct.Price;
            product.Stock = updatedProduct.Stock;

            _productRepo.Update(product);
            _productRepo.Save();
            return NoContent();
        }
    }
}