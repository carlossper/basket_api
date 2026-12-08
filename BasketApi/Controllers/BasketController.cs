using BasketApi.Exceptions;
using BasketApi.Models;
using BasketApi.Services.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace BasketApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BasketController(IBasketService baskets) : ControllerBase
{
    [HttpPost("create")]
    public IActionResult CreateBasket([FromBody] OrderModel request)
    {
        // Validate before allocating an in-memory basket.
        if (request.OrderLines is null || request.OrderLines.Any(x => x is null || x.Quantity <= 0 || x.ProductUnitPrice is null || x.ProductUnitPrice < 0))
            return BadRequest("Each line requires a positive quantity and non-negative unit price.");
        try {
            foreach (var line in request.OrderLines) _ = checked(line.Quantity * line.ProductUnitPrice!.Value);
            var id = baskets.CreateBasket();
            baskets.AddOrderLinesToBasket(id, request.OrderLines);
            return Ok(id);
        } catch (OverflowException) { return BadRequest("Order total is too large."); }
    }

    [HttpGet("{basketId}")]
    public IActionResult GetBasket(Guid basketId)
    {
        try { return Ok(baskets.GetBasketById(basketId)); }
        catch (NotFoundException e) { return NotFound(e.Message); }
    }

    [HttpPost("{basketId}/products/{productId}")]
    public async Task<IActionResult> AddProductToBasket(Guid basketId, int productId, int quantity)
    {
        try { await baskets.AddProductToBasket(basketId, productId, quantity); return Ok(basketId); }
        catch (ArgumentException e) { return BadRequest(e.Message); }
        catch (OverflowException) { return BadRequest("Quantity or total is too large."); }
        catch (NotFoundException e) { return NotFound(e.Message); }
        catch (BasketApiBaseException) { return StatusCode(502, "Product catalog unavailable."); }
        catch (HttpRequestException) { return StatusCode(502, "Product catalog unavailable."); }
    }
}
