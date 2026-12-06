using CustomerDesk.Api.Responses;
using CustomerDesk.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CustomerDesk.Api.Contracts.Customers;
using CustomerDesk.Api.Validation;


namespace CustomerDesk.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/customers")]
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _customerService;
    private readonly IRequestValidator<CreateCustomerDto> _createCustomerValidator;

    private readonly IRequestValidator<UpdateCustomerDto> _updateCustomerValidator;
    private readonly IRequestValidator<PatchCustomerDto> _patchCustomerValidator;
    private readonly ILogger<CustomersController> _logger;

    public CustomersController(
        ICustomerService customerService,
        IRequestValidator<CreateCustomerDto> createCustomerValidator,
        IRequestValidator<UpdateCustomerDto> updateCustomerValidator,
        IRequestValidator<PatchCustomerDto> patchCustomerValidator,
        ILogger<CustomersController> logger)
    {
        _customerService = customerService;
        _createCustomerValidator = createCustomerValidator;
        _updateCustomerValidator = updateCustomerValidator;
        _patchCustomerValidator = patchCustomerValidator;
        _logger = logger;
    }

    [HttpGet]
    [HttpGet]
public async Task<IActionResult> GetAll(
        [FromQuery] string? name,
        [FromQuery] string? email,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        const int maximumPageSize = 100;

        if (page < 1)
        {
            return BadRequest(
                ApiResponse.Fail(
                    "Page must be at least 1.",
                    new ApiError("page", "Page must be at least 1.")));
        }

        if (pageSize < 1 || pageSize > maximumPageSize)
        {
            return BadRequest(
                ApiResponse.Fail(
                    $"Page size must be between 1 and {maximumPageSize}.",
                    new ApiError(
                        "pageSize",
                        $"Page size must be between 1 and {maximumPageSize}.")));
        }

        if (((long)page - 1) * pageSize > int.MaxValue)
        {
            return BadRequest(
                ApiResponse.Fail(
                    "The requested page is too large.",
                    new ApiError("page", "The requested page is too large.")));
        }

        var result = await _customerService.GetAllAsync(
            name,
            email,
            page,
            pageSize,
            cancellationToken);

        var meta = new
        {
            result.Page,
            result.PageSize,
            result.TotalItems,
            result.TotalPages,
            HasPreviousPage = result.Page > 1,
            HasNextPage = result.Page < result.TotalPages
        };

        return Ok(ApiResponse.Ok(
            result.Items,
            "Customers retrieved.",
            meta));
    }

    [HttpGet("{id:int}", Name = "GetCustomer")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var customer = await _customerService.GetByIdAsync(id, cancellationToken);

        if (customer is null)
        {
            return NotFound(ApiResponse.Fail("Customer not found."));
        }

        return Ok(ApiResponse.Ok(customer, "Customer retrieved."));
    }

    [HttpGet("availability")]
    public async Task<IActionResult> CheckAvailability(
        [FromQuery] string? email,
        [FromQuery] string? phone,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phone))
        {
            return BadRequest(
                ApiResponse.Fail("Provide an email, phone, or both.")
            );
        }
        var availability = await _customerService.CheckAvailabilityAsync(
            email, 
            phone,
            cancellationToken
        );

        return Ok(
            ApiResponse.Ok(
                availability,
                "Customer contact availability checked."
            )
        );
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateCustomerDto request,
        CancellationToken cancellationToken
    )
    {
        var errors = _createCustomerValidator.Validate(request);

        if(errors.Count > 0)
        {
            return BadRequest(ApiResponse.Fail("Validation Failed.", errors.ToArray()));
        }

        var customer = await _customerService.TryCreateAsync(
            request,
            cancellationToken
        );
        if(customer is null)
        {
            return Conflict(
                ApiResponse.Fail(
                    "A customer already uses this email or phone number"
                )
            );
        }
        return CreatedAtRoute(
            "GetCustomer",
            new { id = customer.Id },
            ApiResponse.Ok(customer, "Customer created."));
        }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateCustomerDto request,
        CancellationToken cancellationToken)
    {
        var errors = _updateCustomerValidator.Validate(request);

        if (errors.Count > 0)
        {
            return BadRequest(
                ApiResponse.Fail("Validation failed.", errors.ToArray()));
        }

        var result = await _customerService.UpdateAsync(
            id,
            request,
            cancellationToken);

        if (result.Status == CustomerUpdateStatus.NotFound)
        {
            return NotFound(ApiResponse.Fail("Customer not found."));
        }

        if (result.Status == CustomerUpdateStatus.ContactConflict)
        {
            return Conflict(
                ApiResponse.Fail(
                    "Another customer already uses this email or phone number."));
        }

        return Ok(ApiResponse.Ok(result.Customer, "Customer updated."));
    }

    [HttpPatch("{id:int}")]
    public async Task<IActionResult> Patch(
        int id,
        [FromBody] PatchCustomerDto request,
        CancellationToken cancellationToken)
    {
        var errors = _patchCustomerValidator.Validate(request);

        if (errors.Count > 0)
        {
            return BadRequest(
                ApiResponse.Fail("Validation failed.", errors.ToArray()));
        }

        var result = await _customerService.PatchAsync(
            id,
            request,
            cancellationToken);

        if (result.Status == CustomerUpdateStatus.NotFound)
        {
            return NotFound(ApiResponse.Fail("Customer not found."));
        }

        if (result.Status == CustomerUpdateStatus.ContactConflict)
        {
            return Conflict(
                ApiResponse.Fail(
                    "Another customer already uses this email or phone number."));
        }

        return Ok(ApiResponse.Ok(result.Customer, "Customer updated."));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var deleted = await _customerService.DeleteAsync(
            id,
            cancellationToken);

        if (!deleted)
        {
            return NotFound(ApiResponse.Fail("Customer not found."));
        }

        _logger.LogInformation("Customer {CustomerId} soft-deleted.", id);

        return Ok(ApiResponse.Ok(null, "Customer deleted."));
    }

    [HttpGet("deleted")]
    public async Task<IActionResult> GetDeleted(
        CancellationToken cancellationToken)
    {
        var customers = await _customerService.GetDeletedAsync(
            cancellationToken);

        return Ok(ApiResponse.Ok(customers, "Deleted customers retrieved."));
    }

    [HttpPost("{id:int}/restore")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Restore(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _customerService.RestoreAsync(
            id,
            cancellationToken);

        if (result.Status == CustomerRestoreStatus.NotFound)
        {
            return NotFound(ApiResponse.Fail("Deleted customer not found."));
        }

        if (result.Status == CustomerRestoreStatus.ContactConflict)
        {
            return Conflict(
                ApiResponse.Fail(
                    "Another customer already uses this email or phone number."));
        }

        _logger.LogInformation("Customer {CustomerId} restored.", id);

        return Ok(ApiResponse.Ok(result.Customer, "Customer restored."));
    }
}
