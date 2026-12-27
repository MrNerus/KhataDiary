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
                nameof(GetByCompanyCode),
                new { companyCode = result.CompanyCode },
                result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("setup")]
    public async Task<IActionResult> Setup(
        [FromBody] SetupCompanyDto dto,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.SetupCompanyAsync(dto, ct);

            return CreatedAtAction(
                nameof(GetByCompanyCode),
                new { companyCode = result.CompanyProfile.CompanyCode },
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

    [HttpGet("{companyCode}")]
    public async Task<IActionResult> GetByCompanyCode(
        string companyCode,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.GetByCompanyCodeAsync(companyCode, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPut("{companyId}")]
    public async Task<IActionResult> Update(
        string companyId,
        [FromBody] UpdateCompanyDto dto,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.UpdateAsync(companyId, dto, ct);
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

    [HttpGet("{companyCode}/settings")]
    public async Task<IActionResult> Get(
        string companyCode,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.GetSettingByCompanyCodeAsync(companyCode, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPut("{companyCode}/settings")]
    public async Task<IActionResult> Update(
        string companyCode,
        [FromBody] UpdateCompanySettingDto dto,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.UpdateSettingAsync(
                companyCode, dto, ct);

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

    [HttpGet("{companyCode}/fiscalYears")]
    public async Task<IActionResult> GetFiscalYearsByCompanyCode(string companyCode, CancellationToken ct)
    {
        try
        {
            var result = await _service.GetFiscalYearsByCompanyCodeAsync(companyCode, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("{companyCode}/fiscalYears/{yearCode}")]
    public async Task<IActionResult> GetFiscalYearByCompanyCodeAndYearCode(string companyCode, string yearCode, CancellationToken ct)
    {
        try
        {
            var result = await _service.GetFiscalYearByCompanyCodeAndYearCodeAsync(companyCode, yearCode, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("{companyCode}/fiscalYears")]
    public async Task<IActionResult> CreateFiscalYear(string companyCode, [FromBody] CreateFiscalYearDto dto, CancellationToken ct)
    {
        try
        {
            var result = await _service.CreateFiscalYearAsync(companyCode, dto, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPut("{companyCode}/fiscalYears/{id}")]
    public async Task<IActionResult> UpdateFiscalYear(string companyCode, string yearId, [FromBody] UpdateFiscalYearDto dto, CancellationToken ct)
    {
        try
        {
            var result = await _service.UpdateFiscalYearAsync(companyCode, yearId, dto, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}