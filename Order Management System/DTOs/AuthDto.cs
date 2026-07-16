namespace Order_Management_System.DTOs;
using System.ComponentModel.DataAnnotations;

    public class AuthDTO
    {
        public class RegisterDto
        {
            [Required]
            public string Username { get; set; }

            [Required, EmailAddress]
            public string Email { get; set; }

            [Required, MinLength(6)]
            public string Password { get; set; }

            // We will pass "Admin" or "Customer" here
            [Required]
            public string Role { get; set; }
        }



        public class LoginDto
        {
            [Required]
            public string Username { get; set; }

            [Required]
            public string Password { get; set; }
        }
    }

