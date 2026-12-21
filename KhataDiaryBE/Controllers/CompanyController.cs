using KhataDiary.Applications.Company;
using KhataDiary.Domains.Dtos;
using KhataDiary.Services;
using Microsoft.AspNetCore.Mvc;

namespace KhataDiary.Controllers;

[ApiController]
[Route("api/company")]
public sealed class CompanyController(ICompanyService service) : ControllerBase
{
    private readonly ICompanyService _service = service;

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateCompanyDto dto,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.CreateAsync(dto, ct);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        CancellationToken ct)
    {
        var result = await _service.GetAllAsync(ct);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(
        string id,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.GetByIdAsync(id, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(
        string id,
        [FromBody] UpdateCompanyDto dto,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.UpdateAsync(id, dto, ct);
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

    [HttpGet("{companyId}/settings")]
    public async Task<IActionResult> Get(
        string companyId,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.GetSettingByCompanyIdAsync(companyId, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPut("{companyId}/settings")]
    public async Task<IActionResult> Update(
        string companyId,
        [FromBody] UpdateCompanySettingDto dto,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.UpdateSettingAsync(
                companyId, dto, ct);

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
}