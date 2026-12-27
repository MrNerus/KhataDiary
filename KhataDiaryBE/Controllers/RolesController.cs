using KhataDiary.Applications.Auth;
using KhataDiary.Domains.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace KhataDiary.Controllers;

[ApiController]
[Route("api/company/{companyCode}/roles")]
public sealed class RolesController(IRoleService roleService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        string companyCode,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default)
    {
        try
        {
            var result = await roleService.GetAllAsync(companyCode, includeInactive, ct);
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
            var result = await roleService.GetByIdAsync(companyCode, id, ct);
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
        [FromBody] CreateRoleDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var result = await roleService.CreateAsync(companyCode, dto, ct);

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
        [FromBody] UpdateRoleDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var result = await roleService.UpdateAsync(companyCode, id, dto, ct);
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

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(
        string companyCode,
        long id,
        CancellationToken ct = default)
    {
        try
        {
            await roleService.DeleteAsync(companyCode, id, ct);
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

    [HttpGet("{id:long}/permissions")]
    public async Task<IActionResult> GetPermissions(
        string companyCode,
        long id,
        CancellationToken ct = default)
    {
        try
        {
            var result = await roleService.GetRolePermissionsAsync(companyCode, id, ct);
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

    [HttpPut("{id:long}/permissions")]
    public async Task<IActionResult> ReplacePermissions(
        string companyCode,
        long id,
        [FromBody] AssignPermissionsToRoleDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var result = await roleService.ReplaceRolePermissionsAsync(
                companyCode, id, dto.PermissionIds, ct);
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

    [HttpPost("{id:long}/permissions/{permissionId:long}")]
    public async Task<IActionResult> AssignPermission(
        string companyCode,
        long id,
        long permissionId,
        CancellationToken ct = default)
    {
        try
        {
            var result = await roleService.AssignPermissionAsync(
                companyCode, id, permissionId, ct);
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

    [HttpDelete("{id:long}/permissions/{permissionId:long}")]
    public async Task<IActionResult> RemovePermission(
        string companyCode,
        long id,
        long permissionId,
        CancellationToken ct = default)
    {
        try
        {
            var result = await roleService.RemovePermissionAsync(
                companyCode, id, permissionId, ct);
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

    [HttpPost("{id:long}/permissions/all")]
    public async Task<IActionResult> SetAllPermissions(
        string companyCode,
        long id,
        CancellationToken ct = default)
    {
        try
        {
            var result = await roleService.SetAllPermissionsAsync(companyCode, id, ct);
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

    [HttpDelete("{id:long}/permissions/all")]
    public async Task<IActionResult> RemoveAllPermissions(
        string companyCode,
        long id,
        CancellationToken ct = default)
    {
        try
        {
            var result = await roleService.RemoveAllPermissionsAsync(companyCode, id, ct);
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
