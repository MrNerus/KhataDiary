using KhataDiary.Applications.Auth;
using KhataDiary.Domains.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace KhataDiary.Controllers;

[ApiController]
[Route("api/company/{companyCode}/users")]
public sealed class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        string companyCode,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default)
    {
        try
        {
            var result = await userService.GetAllAsync(companyCode, includeInactive, ct);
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

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(
        string companyCode,
        long id,
        CancellationToken ct = default)
    {
        try
        {
            var result = await userService.GetByIdAsync(companyCode, id, ct);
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
        [FromBody] CreateUserDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var result = await userService.CreateAsync(companyCode, dto, ct);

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
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(
        string companyCode,
        long id,
        [FromBody] UpdateUserDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var result = await userService.UpdateAsync(companyCode, id, dto, ct);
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

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(
        string companyCode,
        long id,
        CancellationToken ct = default)
    {
        try
        {
            await userService.DeleteAsync(companyCode, id, ct);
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
    }

    [HttpGet("{id:long}/roles")]
    public async Task<IActionResult> GetRoles(
        string companyCode,
        long id,
        CancellationToken ct = default)
    {
        try
        {
            var result = await userService.GetUserRolesAsync(companyCode, id, ct);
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

    [HttpPut("{id:long}/roles")]
    public async Task<IActionResult> ReplaceRoles(
        string companyCode,
        long id,
        [FromBody] AssignRolesToUserDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var result = await userService.ReplaceUserRolesAsync(companyCode, id, dto.RoleIds, ct);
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

    [HttpPost("{id:long}/roles/{roleId:long}")]
    public async Task<IActionResult> AssignRole(
        string companyCode,
        long id,
        long roleId,
        CancellationToken ct = default)
    {
        try
        {
            var result = await userService.AssignRoleAsync(companyCode, id, roleId, ct);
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

    [HttpDelete("{id:long}/roles/{roleId:long}")]
    public async Task<IActionResult> RemoveRole(
        string companyCode,
        long id,
        long roleId,
        CancellationToken ct = default)
    {
        try
        {
            var result = await userService.RemoveRoleAsync(companyCode, id, roleId, ct);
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
