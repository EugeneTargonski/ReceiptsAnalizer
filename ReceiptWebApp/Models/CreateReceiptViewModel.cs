using System.ComponentModel.DataAnnotations;

namespace ReceiptWebApp.Models;

public class CreateReceiptViewModel
{
    [Required(ErrorMessage = "Store name is required")]
    [StringLength(200, ErrorMessage = "Store name cannot exceed 200 characters")]
    public string StoreName { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Transaction date is required")]
    public DateTime TransactionDateTime { get; set; } = DateTime.Now;
    
    [Required(ErrorMessage = "Currency is required")]
    [RegularExpression(@"^[A-Z]{3}$", ErrorMessage = "Currency code must be exactly 3 uppercase letters")]
    public string Currency { get; set; } = "USD";
    
    public List<CreateReceiptProductViewModel> Products { get; set; } = new();
}

public class CreateReceiptProductViewModel
{
    [Required(ErrorMessage = "Product name is required")]
    [StringLength(200, ErrorMessage = "Product name cannot exceed 200 characters")]
    public string ProductName { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Category is required")]
    [StringLength(100, ErrorMessage = "Category cannot exceed 100 characters")]
    public string Category { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Price is required")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than zero")]
    public double Price { get; set; }
    
    [Required(ErrorMessage = "Quantity is required")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Quantity must be greater than zero")]
    public double Quantity { get; set; } = 1;
    
    [Required(ErrorMessage = "Total price is required")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Total price must be greater than zero")]
    public double TotalPrice { get; set; }
}