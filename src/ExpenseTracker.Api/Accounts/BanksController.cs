using System.ComponentModel.DataAnnotations;

using ExpenseTracker.Core.Accounts;

using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Accounts;

/// <summary>The bank catalog (US-ACC-02). It is the same for every user.</summary>
[ApiController]
[Route("api/banks")]
public sealed class BanksController : ControllerBase
{
    /// <summary>The banks of a country, by code. A country without a catalog has no banks.</summary>
    [HttpGet]
    [ProducesResponseType<List<BankResponse>>(StatusCodes.Status200OK)]
    public IActionResult List([FromQuery, Required] string country) =>
        Ok(BankCatalog.All
            .Where(bank => string.Equals(bank.CountryCode, country, StringComparison.OrdinalIgnoreCase))
            .OrderBy(bank => bank.Code, StringComparer.Ordinal)
            .Select(bank => new BankResponse(bank.Code, bank.Name))
            .ToList());
}
