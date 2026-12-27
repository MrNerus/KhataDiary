using KhataDiary.Applications.ChartOfAccounts;
using KhataDiary.Domains.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace KhataDiary.Controllers;

[ApiController]
[Route("api/company/{companyCode}/chart-of-accounts")]
public sealed class ChartOfAccountsController(
    IChartOfAccountService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        string companyCode,
        [FromQuery] bool includeInactive = false,
        [FromQuery] string? levelType = null,
        [FromQuery] string? search = null,
        CancellationToken ct = default)
    {
        try
        {
            var result = await service.GetAllAsync(
                companyCode, includeInactive, levelType, search, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("tree")]
    public async Task<IActionResult> GetTree(
        string companyCode,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default)
    {
        try
        {
            var result = await service.GetTreeAsync(companyCode, includeInactive, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(
        string companyCode,
        int id,
        CancellationToken ct = default)
    {
        try
        {
            var result = await service.GetByIdAsync(companyCode, id, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}/children")]
    public async Task<IActionResult> GetChildren(
        string companyCode,
        int id,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default)
    {
        try
        {
            var result = await service.GetChildrenAsync(
                companyCode, id, includeInactive, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        string companyCode,
        [FromBody] CreateChartOfAccountDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var result = await service.CreateAsync(companyCode, dto, ct);

            return CreatedAtAction(
                nameof(GetById),
                new { companyCode = result.CompanyCode, id = result.Id },
                result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        string companyCode,
        int id,
        [FromBody] UpdateChartOfAccountDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var result = await service.UpdateAsync(companyCode, id, dto, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        string companyCode,
        int id,
        CancellationToken ct = default)
    {
        try
        {
            await service.DeleteAsync(companyCode, id, ct);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
