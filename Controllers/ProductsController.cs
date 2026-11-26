
using ApiMonitor.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace ApiMonitor.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private static readonly List<Product> arr = new()
    {
        new Product { Id = 1, Name = "Keyboard", Price = 1499.00m },
        new Product { Id = 2, Name = "Mouse", Price = 799.00m },
        new Product { Id = 3, Name = "Monitor", Price = 12999.00m }
    };

    [HttpGet]
    public IActionResult GetAllProducts()
    {
        return Ok(arr);
    }

    
    [HttpGet("{id:int}")]
    public IActionResult GetProductById(int id)
    {
        var product = arr.FirstOrDefault(p => p.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        return Ok(product);
    }


    [HttpPost]
    public IActionResult CreateProduct(Product product)
    {
        product.Id = arr.Max(p => p.Id) + 1;

        arr.Add(product);

        return CreatedAtAction(
            nameof(GetProductById),
            new { id = product.Id },
            product
        );
    }


}
