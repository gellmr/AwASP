using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using AngularWithASP.Server.Infrastructure;
using AngularWithASP.Server.Domain.Abstract;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;

namespace AngularWithASP.Server.Controllers.Admin
{
  // Controller for http endpoints that do special 'developer only' administrative actions
  // such as reset the database to its seeded baseline.
  // These http endpoints can be hit by curl using the VIP password (not in source control).
  // The endpoints are not protected by Identity / Cookie auth so anyone can try and hit them.
  // For this reason the endpoints are protected by a middleware rate limiter.
  public class AdminSpecialController : AdminBaseController
  {
    private readonly IConfiguration _config;
    private readonly MasterResetState _masterResetState;
    protected string? _vipPassword;

    public class ResetRequestModel{
      public string Password { get; set; } = string.Empty;
    }

    public AdminSpecialController(
      UserManager<AppUser> u,
      IGuestRepository g,
      IConfiguration c,
      MasterResetState masterResetState
    ) : base(u, g)
    {
      _config = c;
      _masterResetState = masterResetState;
      _vipPassword = c.GetSection("Authentication:VIP:Password").Value;
    }

    private bool IsPasswordValid(string? password)
    {
      return !string.IsNullOrEmpty(_vipPassword) && SecurePasswordEquals.FixedTimeCompare(password, _vipPassword);
    }

    /*
    Secure http endpoint to reset the database to its seeded baseline. Example usage:
    $body = @{ password = $env:Authentication__VIP__Password } | ConvertTo-Json;
    curl.exe -X POST https://site-url:PORT/api/admin-special/master-reset -H "Content-Type: application/json" -d $body
    */
    [HttpPost("admin-special/master-reset")] // POST "/api/admin-special/master-reset"
    [AllowAnonymous]
    [EnableRateLimiting("StrictRatePolicy")]
    public IActionResult MasterReset([FromBody] ResetRequestModel model) // Bind model from JSON body
    {
      // 1. Ensure the given password matches the one from our configuration
      if (!IsPasswordValid(model?.Password))
      {
        return Unauthorized(new { message = "Invalid master reset key." });
      }

      bool started = _masterResetState.StartReset();
      if (!started)
      {
        return Accepted(new { message = "Master reset is already in progress.", status = "Running" });
      }

      return Accepted(new { message = "Master reset initiated.", status = "Running" });
    }

    [HttpPost("admin-special/master-reset/status")] // POST "/api/admin-special/master-reset/status"
    [AllowAnonymous]
    [EnableRateLimiting("StrictRatePolicy")]
    public IActionResult MasterResetStatus([FromBody] ResetRequestModel model)
    {
      if (!IsPasswordValid(model?.Password))
      {
        return Unauthorized(new { message = "Invalid master reset key." });
      }

      return Ok(_masterResetState.GetStatus());
    }
  }
}