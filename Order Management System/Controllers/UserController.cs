using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Linq; 
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Order_Management_System.DTOs;
using Order_Management_System.Models;
using Order_Management_System.Repositories;
using Swashbuckle.AspNetCore.Annotations;
using static Order_Management_System.DTOs.AuthDTO;

namespace Order_Management_System.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IConfiguration _configuration;
        private readonly IRepository<Customer> _customerRepo;
        public UserController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IConfiguration configuration,
            IRepository<Customer> customerRepo
            )
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _configuration = configuration;
            _customerRepo = customerRepo;
        }

        [HttpPost("register")]
        [SwaggerOperation(
        Summary = "Register a new user account",
        Description = "Registers a new system user. Self-registration is restricted exclusively to 'Customer' and 'Supplier' roles."
        )]
        [SwaggerResponse(StatusCodes.Status200OK, "User created successfully!")]
        [SwaggerResponse(StatusCodes.Status400BadRequest, "Returned if credentials fail validation, if the username already exists, or if an unauthorized role selection (such as Admin) is requested.")]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var allowedRoles = new List<string> { "Admin","Customer"};

            if (!allowedRoles.Contains(dto.Role))
            {
                return BadRequest($"Invalid role. You can only register as: {string.Join(", ", allowedRoles)}");
            }

            var existingUser = await _userManager.FindByNameAsync(dto.Username);
            if (existingUser != null)
                return BadRequest("Username already exists.");

            ApplicationUser user = new ApplicationUser() 
            {
                UserName = dto.Username,
                Email = dto.Email
            };

            IdentityResult result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                return BadRequest($"Failed to create user: {errors}");
            }

            if (!await _roleManager.RoleExistsAsync(dto.Role))
            {
                await _roleManager.CreateAsync(new IdentityRole(dto.Role));
            }

            await _userManager.AddToRoleAsync(user, dto.Role);

            if (dto.Role == "Customer")
            {
                var customerProfile = new Customer
                {
                    Name = dto.Username, 
                    Email = dto.Email   
                };

                _customerRepo.Add(customerProfile);
                _customerRepo.Save();
            }

            return Ok(new { Message = "User registered successfully!" });
        }


        [HttpPost("login")]
        [SwaggerOperation(
        Summary = "Authenticate user and return token",
        Description = "Authenticates a user's credentials. On success, it returns a JWT authentication token containing the user's role claims."
        )]
        [SwaggerResponse(StatusCodes.Status200OK, "Authentication successful. Returns bearer JWT token.", typeof(object))]
        [SwaggerResponse(StatusCodes.Status400BadRequest, "Returned if the payload fails validation requirements.")]
        [SwaggerResponse(StatusCodes.Status401Unauthorized, "Returned if the username or password credentials are incorrect.")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = await _userManager.FindByNameAsync(dto.Username);
            if (user == null)
                return Unauthorized("Invalid username or password.");

            var isPasswordValid = await _userManager.CheckPasswordAsync(user, dto.Password);
            if (!isPasswordValid)
                return Unauthorized("Invalid username or password.");

            var userRoles = await _userManager.GetRolesAsync(user);

            var authClaims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.UserName),
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            foreach (var role in userRoles)
            {
                authClaims.Add(new Claim(ClaimTypes.Role, role));
            }

            var authSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["JWT:SecretKey"])); //[cite: 15]

            var token = new JwtSecurityToken(
                issuer: _configuration["JWT:IssuerIP"], 
                audience: _configuration["JWT:AudienceIP"], 
                expires: DateTime.Now.AddHours(3),
                claims: authClaims,
                signingCredentials: new SigningCredentials(authSigningKey, SecurityAlgorithms.HmacSha256)
            );

            return Ok(new
            {
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                Expiration = token.ValidTo
            });
        }
    }
}