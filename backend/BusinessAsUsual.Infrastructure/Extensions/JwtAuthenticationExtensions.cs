using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace BusinessAsUsual.Infrastructure.Extensions
{
    /// <summary>
    /// Registers JWT bearer authentication consistently across all service APIs,
    /// validating tokens issued by Platform.Application's AuthService.
    /// </summary>
    public static class JwtAuthenticationExtensions
    {
        /// <summary>
        /// Adds JWT bearer authentication configured from the "Jwt" configuration section
        /// (Issuer, Audience, Key). All service APIs share the same signing key/issuer/audience
        /// so a single token issued by Platform.API is valid across every service.
        /// </summary>
        public static IServiceCollection AddSharedJwtAuthentication(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var jwtSection = configuration.GetSection("Jwt");

            // Prefer JWT_SIGNING_KEY from the environment (populated via .env.local/.env.ci or
            // AWS Secrets Manager by ConfigLoader.LoadEnvironmentVariables) so the real signing
            // key is never committed to appsettings.json. The appsettings "Jwt:Key" placeholder
            // remains only as an obvious-to-spot local/dev fallback.
            var jwtKey = Environment.GetEnvironmentVariable("JWT_SIGNING_KEY");
            if (string.IsNullOrWhiteSpace(jwtKey))
            {
                jwtKey = jwtSection["Key"];
            }
            if (string.IsNullOrWhiteSpace(jwtKey))
            {
                throw new InvalidOperationException(
                    "JWT signing key is not configured. Set the JWT_SIGNING_KEY environment variable " +
                    "(via .env.local/.env.ci or AWS Secrets Manager) or Jwt:Key in configuration.");
            }

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwtSection["Issuer"],
                        ValidateAudience = true,
                        ValidAudience = jwtSection["Audience"],
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.FromMinutes(1)
                    };
                });

            services.AddAuthorization(options =>
            {
                // Require an authenticated user by default for every endpoint. Endpoints that
                // must remain public (health checks, tenant-reset demo endpoints, etc.) opt out
                // explicitly with [AllowAnonymous] / .AllowAnonymous().
                options.FallbackPolicy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
            });

            return services;
        }
    }
}
