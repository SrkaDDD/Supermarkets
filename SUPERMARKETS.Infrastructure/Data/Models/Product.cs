using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class Product
{
    public int Id { get; set; }

    public int ProductNameId { get; set; }

    public bool Status { get; set; }

    public bool Featured { get; set; }

    public int ManufacturerId { get; set; }

    public int? PhotosId { get; set; }

    public int? DescriptionId { get; set; }

    public int CategoryId { get; set; }

    public int? NutritionalValuesId { get; set; }

    public int? PackagingId { get; set; }

    public DateTime? ExpireDate { get; set; }

    public string? LoginUsername { get; set; }

    public DateTime? InsertDateTime { get; set; }

    public bool? NaMjeru { get; set; }

    public decimal? LowestDiscountPercent { get; set; }

    public bool IsEdible { get; set; } = true;

    public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    public virtual ProductCategory Category { get; set; } = null!;

    public virtual ICollection<Code> Codes { get; set; } = new List<Code>();

    public virtual ICollection<InvoiceDetail> InvoiceDetails { get; set; } = new List<InvoiceDetail>();

    public virtual ProductManufacturer Manufacturer { get; set; } = null!;

    public virtual Packaging? Packaging { get; set; }

    public virtual ICollection<PlaningNextShopping> PlaningNextShoppings { get; set; } = new List<PlaningNextShopping>();

    public virtual ICollection<PriceChase> PriceChases { get; set; } = new List<PriceChase>();

    public virtual ICollection<ProductAlcohol> ProductAlcohols { get; set; } = new List<ProductAlcohol>();

    public virtual ICollection<ProductAllergen> ProductAllergens { get; set; } = new List<ProductAllergen>();

    public virtual ICollection<ProductDescription> ProductDescriptions { get; set; } = new List<ProductDescription>();

    public virtual ICollection<ProductDiscount> ProductDiscounts { get; set; } = new List<ProductDiscount>();

    public virtual ICollection<ProductDistributor> ProductDistributors { get; set; } = new List<ProductDistributor>();

    public virtual ICollection<ProductIngredient> ProductIngredients { get; set; } = new List<ProductIngredient>();

    public virtual ProductName ProductName { get; set; } = null!;

    public virtual ICollection<ProductNutritionalValue> ProductNutritionalValues { get; set; } = new List<ProductNutritionalValue>();

    public virtual ICollection<ProductPhoto> ProductPhotos { get; set; } = new List<ProductPhoto>();

    public virtual ICollection<ProductSellerPriceHistory> ProductSellerPriceHistories { get; set; } = new List<ProductSellerPriceHistory>();

    public virtual ICollection<ProductSellerPriceHistoryForDiagram> ProductSellerPriceHistoryForDiagrams { get; set; } = new List<ProductSellerPriceHistoryForDiagram>();

    public virtual ICollection<ProductUrl> ProductUrls { get; set; } = new List<ProductUrl>();

    public virtual ICollection<SimilarProduct> SimilarProducts { get; set; } = new List<SimilarProduct>();
}
