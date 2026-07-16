using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Order_Management_System.Models;
using Order_Management_System.Services;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Order_Management_System
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                });

            builder.Services.AddEndpointsApiExplorer();

            //builder.Services.AddSwaggerGen();

            builder.Services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter your valid token in the text input below.\r\n\r\nExample: \"eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...\""
                });

                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                    }
                });

                options.SwaggerDoc(
                    "v1",
                    new OpenApiInfo { 
                        Title = "Order Management System API",
                        Version = "v1" ,
                        Description = "A comprehensive API for managing customers, orders, products, and invoices with JWT authentication and Role-Based Access Control (RBAC).",
                        Contact = new OpenApiContact
                        {
                            Name = "Habiba Mohamed Mahmoud",
                            Email = "habiibamohamed259@gmail.com",
                            Url = new Uri("https://github.com/Habeeba00") 
                        }
                    });

                options.EnableAnnotations();
            });

            builder.Services.AddDbContext<Data.OrderManagementDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddIdentity<Models.ApplicationUser, Microsoft.AspNetCore.Identity.IdentityRole>()
                .AddEntityFrameworkStores<Data.OrderManagementDbContext>();


            builder.Services.AddScoped<Services.IDiscountService,Services.DiscountService>();
            builder.Services.AddScoped<Services.IEmailService, Services.EmailService>();
            builder.Services.AddScoped(typeof(Repositories.IRepository<>), typeof(Repositories.GenericRepository<>));



            builder.Services.AddAuthentication(options =>

                {
                // Force Identity to use JWT instead of cookies
                options.DefaultAuthenticateScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    options.SaveToken = true;
                    options.RequireHttpsMetadata = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,

                        ValidIssuer = builder.Configuration["JWT:IssuerIP"],
                        ValidAudience = builder.Configuration["JWT:AudienceIP"],

                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(builder.Configuration["JWT:SecretKey"]))
                    };
                });




            //
            builder.Services.AddCors(options =>
            {
                options.AddDefaultPolicy(builder =>
                {
                    builder.AllowAnyOrigin()
                           .AllowAnyMethod()
                           .AllowAnyHeader();
                });
            });

            builder.Services.Configure<Helpers.EmailSettings>(
            builder.Configuration.GetSection("EmailSettings"));


            var app = builder.Build();

            app.UseMiddleware<Middleware.ExceptionHandlingMiddleware>();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseCors();

            app.MapControllers();

           
            app.Run();
        }
    }
}
