using API.Errors;
using API.Exceptions;
using Application.Common.Interfaces;
using Application;
using Infrastructure.Identity;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Data;
using Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using WebApi.Middlewares;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

            var builder = WebApplication.CreateBuilder(args);

            // Configuration precedence is the framework default: appsettings →
            // appsettings.{Environment} → user secrets (Development only, using
            // the UserSecretsId in API.csproj) → environment variables →
            // command line. Production must supply Jwt__SecretKey and friends
            // as environment variables; never call AddUserSecrets() here, as
            // that would let a local secrets file override real env vars.

            // ==========================
            // 1. Controllers & Swagger
            // ==========================
            builder.Services.AddControllers()
                .ConfigureApiBehaviorOptions(options =>
                {
                    // Model-binding failures ([ApiController] automatic 400)
                    // use the same Problem Details contract as controller
                    // results and the global exception handler.
                    options.InvalidModelStateResponseFactory = ModelValidationProblem.Create;
                });
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddMemoryCache();

            // Central exception handling (IExceptionHandler + Problem Details).
            // Registered before anything else so every downstream failure is
            // converted into a safe, consistent response.
            builder.Services.AddGlobalExceptionHandling();
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo { Title = "SLFM", Version = "v1" });

                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Please enter your JWT token like this: Bearer {your_token}"
                });

                options.AddSecurityRequirement(_ =>
                    new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecuritySchemeReference("Bearer"),
                            new List<string>()
                        }
                    });
            });

            builder.Services.AddLogging();
            builder.Services.AddAutoMapper(cfg =>
                cfg.AddMaps(typeof(ApplicationAssemblyMarker).Assembly));

            // ==========================
            // 2. Database & Core Services
            // ==========================
            builder.Services.AddDbContext<AppDbContext>(options =>
            {
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
            });

            builder.Services.AddInfrastructure(builder.Configuration);
            // AddApplication registers MediatR (handlers + pipeline behaviors).
            // Do not call AddMediatR here as well: a second scan registers every
            // notification handler twice, so each domain event runs its side
            // effects twice.
            builder.Services.AddApplication(builder.Configuration);

            // ==========================
            // 3. Identity Setup
            // ==========================
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 6;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

            builder.Services.AddScoped<IIdentityService, IdentityService>();
            builder.Services.AddScoped<ITokenService, TokenService>();

            // ==========================
            // 4. Token Blacklist (distributed cache)
            // ==========================
            // Redis when configured (survives restarts and is shared across
            // instances); the in-process distributed memory cache otherwise so
            // local development needs no extra infrastructure.
            var redisConnection = builder.Configuration["Redis:ConnectionString"];
            if (!string.IsNullOrWhiteSpace(redisConnection))
            {
                builder.Services.AddStackExchangeRedisCache(options =>
                {
                    options.Configuration = redisConnection;
                    options.InstanceName = "slfms:";
                });
            }
            else
            {
                builder.Services.AddDistributedMemoryCache();
            }

            builder.Services.AddSingleton<ITokenBlacklistService, TokenBlacklistService>();

            // ==========================
            // 5. JWT Authentication
            // ==========================
            var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
            var jwtOptions = jwtSection.Get<JwtOptions>();

            // Fail fast with an actionable message. Without a signing key the
            // JwtBearer handler throws an opaque ArgumentNullException on the
            // first authenticated request instead of at startup.
            if (jwtOptions is null || string.IsNullOrWhiteSpace(jwtOptions.SecretKey))
            {
                throw new InvalidOperationException(
                    "Missing 'Jwt:SecretKey'. Configure it for development with " +
                    "`dotnet user-secrets set \"Jwt:SecretKey\" \"<at-least-32-characters>\"` " +
                    "inside the API project, or set the 'Jwt__SecretKey' environment variable in production.");
            }

            if (jwtOptions.SecretKey.Length < 32)
            {
                throw new InvalidOperationException(
                    "'Jwt:SecretKey' must be at least 32 characters: HS256 needs a 256-bit key.");
            }

            builder.Services.Configure<JwtOptions>(jwtSection);

            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidAudience = jwtOptions.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
                    ClockSkew = TimeSpan.Zero
                };
            });

            // ==========================
            // 6. CORS Angular Frontend)
            // ==========================
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAngular", policy =>
                {
                    policy.WithOrigins("http://localhost:4200")
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials();
                });
            });

            builder.Services.AddAuthorization();

            var app = builder.Build();

            // Optional, opt-in schema bootstrap for containerised runs. It is
            // disabled by default and enabled by docker-compose
            // (Database__AutoMigrate=true) so the API can start against a fresh
            // SQL Server container without a separate migration step.
            if (builder.Configuration.GetValue<bool>("Database:AutoMigrate"))
            {
                using var scope = app.Services.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                dbContext.Database.Migrate();
            }

            // ==========================
            // 7. Middleware Pipeline
            // ==========================
            // Outermost middleware: catches every exception from the rest of the
            // pipeline and returns a Problem Details payload. This intentionally
            // replaces both the old custom middleware and the Developer
            // Exception Page, so development and production share one contract.
            app.UseExceptionHandler();

            // Fills in the same contract for error responses produced without a
            // body by the framework itself: authentication challenges (401),
            // authorization failures (403), routing 404/405, etc.
            app.UseStatusCodePages(ApiProblemDetails.WriteStatusCodeProblemAsync);

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseCors("AllowAngular");

            app.UseAuthentication();

            app.UseMiddleware<BlacklistMiddleware>();

            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}
