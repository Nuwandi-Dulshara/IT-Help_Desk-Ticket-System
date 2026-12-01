using ITHelpDesk.Contracts;
using ITHelpDesk.Enums;
using ITHelpDesk.Services;
using ITHelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Controllers;

[ApiController]
[Route("api/categories")]
[Authorize]
public class CategoriesApiController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesApiController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetPaged([FromQuery] string? search, [FromQuery] DateTime? createdDate, [FromQuery] int page = 1)
    {
        var result = await _categoryService.GetCategoriesAsync(search, createdDate, page, pageSize: 10);
        return Ok(result);
    }

    [HttpGet("all")]
    public async Task<IActionResult> GetAll()
    {
        var items = await _categoryService.GetAllForSelectAsync();
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetDetails(int id)
    {
        var details = await _categoryService.GetDetailsAsync(id);
        return details is null ? NotFound(new ApiMessageResponse("Ticket category not found.")) : Ok(details);
    }

    [HttpGet("{id:int}/edit")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetForEdit(int id)
    {
        var category = await _categoryService.GetByIdAsync(id);
        if (category is null)
        {
            return NotFound(new ApiMessageResponse("Ticket category not found."));
        }

        return Ok(new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description
        });
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Create([FromBody] CategoryFormViewModel model)
    {
        var result = await _categoryService.CreateAsync(model);
        if (!result.Succeeded)
        {
            return BadRequest(new ApiMessageResponse(result.Message ?? "Unable to create category."));
        }

        return CreatedAtAction(nameof(GetDetails), new { id = result.Data!.Id }, new ApiMessageResponse(result.Message ?? "Category created."));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Update(int id, [FromBody] CategoryFormViewModel model)
    {
        model.Id = id;
        var result = await _categoryService.UpdateAsync(model);
        if (result.IsNotFound)
        {
            return NotFound(new ApiMessageResponse(result.Message ?? "Ticket category not found."));
        }
        if (!result.Succeeded)
        {
            return BadRequest(new ApiMessageResponse(result.Message ?? "Unable to update category."));
        }

        return Ok(new ApiMessageResponse(result.Message ?? "Category updated."));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _categoryService.DeleteAsync(id);
        if (result.IsNotFound)
        {
            return NotFound(new ApiMessageResponse(result.Message ?? "Ticket category not found."));
        }
        if (!result.Succeeded)
        {
            return BadRequest(new ApiMessageResponse(result.Message ?? "Unable to delete category."));
        }

        return Ok(new ApiMessageResponse(result.Message ?? "Category deleted."));
    }
}

