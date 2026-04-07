using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Admin.Models;

namespace SUPERMARKETS.Admin.Data;

public partial class SupermarketsContext : DbContext
{
    public SupermarketsContext()
    {
    }

    public SupermarketsContext(DbContextOptions<SupermarketsContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Account> Accounts { get; set; }

    public virtual DbSet<ActionLog> ActionLogs { get; set; }

    public virtual DbSet<Address> Addresses { get; set; }

    public virtual DbSet<CartItem> CartItems { get; set; }

    public virtual DbSet<Code> Codes { get; set; }

    public virtual DbSet<Distributor> Distributors { get; set; }

    public virtual DbSet<Gradovi> Gradovis { get; set; }

    public virtual DbSet<IdeaPrivremenaProizvodi> IdeaPrivremenaProizvodis { get; set; }

    public virtual DbSet<Ingredient> Ingredients { get; set; }

    public virtual DbSet<IngredientsType> IngredientsTypes { get; set; }

    public virtual DbSet<Invoice> Invoices { get; set; }

    public virtual DbSet<InvoiceDetail> InvoiceDetails { get; set; }

    public virtual DbSet<Location> Locations { get; set; }

    public virtual DbSet<Packaging> Packagings { get; set; }

    public virtual DbSet<PlaningNextShopping> PlaningNextShoppings { get; set; }

    public virtual DbSet<PriceChase> PriceChases { get; set; }

    public virtual DbSet<Product> Products { get; set; }

    public virtual DbSet<ProductAlcohol> ProductAlcohols { get; set; }

    public virtual DbSet<ProductAllergen> ProductAllergens { get; set; }

    public virtual DbSet<ProductCategory> ProductCategories { get; set; }

    public virtual DbSet<ProductDescription> ProductDescriptions { get; set; }

    public virtual DbSet<ProductDiscount> ProductDiscounts { get; set; }

    public virtual DbSet<ProductDistributor> ProductDistributors { get; set; }

    public virtual DbSet<ProductIngredient> ProductIngredients { get; set; }

    public virtual DbSet<ProductManufacturer> ProductManufacturers { get; set; }

    public virtual DbSet<ProductName> ProductNames { get; set; }

    public virtual DbSet<ProductNameVariant> ProductNameVariants { get; set; }

    public virtual DbSet<ProductNutritionalValue> ProductNutritionalValues { get; set; }

    public virtual DbSet<ProductPhoto> ProductPhotos { get; set; }

    public virtual DbSet<ProductSellerPriceHistory> ProductSellerPriceHistories { get; set; }

    public virtual DbSet<ProductSellerPriceHistoryForDiagram> ProductSellerPriceHistoryForDiagrams { get; set; }

    public virtual DbSet<ProductUrl> ProductUrls { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<RoleAccount> RoleAccounts { get; set; }

    public virtual DbSet<Seller> Sellers { get; set; }

    public virtual DbSet<SellersLocation> SellersLocations { get; set; }

    public virtual DbSet<SimilarProduct> SimilarProducts { get; set; }

    public virtual DbSet<SlideShow> SlideShows { get; set; }

    public virtual DbSet<UserAddress> UserAddresses { get; set; }

    public virtual DbSet<ViewTrazenjeProizvodaPoImenu> ViewTrazenjeProizvodaPoImenus { get; set; }

    public virtual DbSet<UnmatchedReceiptItem> UnmatchedReceiptItems { get; set; }

    public virtual DbSet<ReceiptItemMapping> ReceiptItemMappings { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Server=WIN-1DPTKFFOV9J\\SQLEXPRESS;Database=SUPERMARKETS;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.UseCollation("Latin1_General_CI_AI");

        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Account");

            entity.HasIndex(e => e.Email, "IX_Account_email").IsUnique();

            entity.HasIndex(e => e.Username, "IX_Account_username").IsUnique();

            entity.Property(e => e.Address).HasMaxLength(150);
            entity.Property(e => e.City).HasMaxLength(50);
            entity.Property(e => e.Email)
                .HasMaxLength(70)
                .IsUnicode(false);
            entity.Property(e => e.FirstName).HasMaxLength(10);
            entity.Property(e => e.LastName).HasMaxLength(9);
            entity.Property(e => e.Password).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(17);
            entity.Property(e => e.Username).HasMaxLength(50);
        });

        modelBuilder.Entity<ActionLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ActionLo__3214EC07D237209A");

            entity.ToTable("ActionLog");

            entity.Property(e => e.ActionTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ActionType).HasMaxLength(50);
            entity.Property(e => e.IpAddress).HasMaxLength(50);
            entity.Property(e => e.LoginUsername).HasMaxLength(100);
            entity.Property(e => e.ReferrerUrl).HasMaxLength(2048);
            entity.Property(e => e.RequestUrl).HasMaxLength(2048);
            entity.Property(e => e.UserAgent).HasMaxLength(512);
        });

        modelBuilder.Entity<Address>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Addresse__3213E83F8A763FC4");

            entity.ToTable("Address");

            entity.Property(e => e.Address1)
                .HasMaxLength(189)
                .HasColumnName("Address");
            entity.Property(e => e.City).HasMaxLength(43);
            entity.Property(e => e.Country).HasMaxLength(43);
            entity.Property(e => e.PosatlCode).HasMaxLength(43);
        });

        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.ToTable("CartItem");

            entity.Property(e => e.SellerName).HasMaxLength(20);

            entity.HasOne(d => d.Product).WithMany(p => p.CartItems)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CartItem_Product");

            entity.HasOne(d => d.User).WithMany(p => p.CartItems)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_CartItem_Account");
        });

        modelBuilder.Entity<Code>(entity =>
        {
            entity.Property(e => e.Id)
                .ValueGeneratedNever()
                .HasColumnName("id");
            entity.Property(e => e.Barcode).HasMaxLength(1000);
            entity.Property(e => e.Code1)
                .HasMaxLength(200)
                .HasColumnName("code");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Qrcode)
                .HasMaxLength(1000)
                .HasColumnName("QRCode");

            entity.HasOne(d => d.Product).WithMany(p => p.Codes)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Codes_Product");
        });

        modelBuilder.Entity<Distributor>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Distribu__3214EC076569DB25");

            entity.ToTable("Distributor");

            entity.Property(e => e.Address).HasMaxLength(189);
            entity.Property(e => e.Country).HasMaxLength(43);
            entity.Property(e => e.Name).HasMaxLength(89);
        });

        modelBuilder.Entity<Gradovi>(entity =>
        {
            entity.ToTable("Gradovi");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Drzava)
                .HasMaxLength(50)
                .HasColumnName("drzava");
            entity.Property(e => e.NazivGrada)
                .HasMaxLength(50)
                .HasColumnName("nazivGrada");
        });

        modelBuilder.Entity<IdeaPrivremenaProizvodi>(entity =>
        {
            entity.ToTable("IDEA_privremena_proizvodi");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Kategorija)
                .HasMaxLength(250)
                .HasColumnName("kategorija");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .HasColumnName("name");
            entity.Property(e => e.Opis)
                .HasMaxLength(1050)
                .HasColumnName("opis");
            entity.Property(e => e.Picture)
                .HasMaxLength(550)
                .HasColumnName("picture");
        });

        modelBuilder.Entity<Ingredient>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Ingredie__3213E83F15C2297A");

            entity.Property(e => e.IngredientsDetails).HasMaxLength(1000);
            entity.Property(e => e.Name).HasMaxLength(1000);
            entity.Property(e => e.Resource)
                .HasMaxLength(43)
                .IsFixedLength();
            entity.Property(e => e.TypeId).HasColumnName("TypeID");

            entity.HasOne(d => d.Type).WithMany(p => p.Ingredients)
                .HasForeignKey(d => d.TypeId)
                .HasConstraintName("FK_Ingredients_IngredientsTypes");
        });

        modelBuilder.Entity<IngredientsType>(entity =>
        {
            entity.Property(e => e.Description).HasMaxLength(650);
            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Invoice__3213E83F21526039");

            entity.ToTable("Invoice");

            entity.Property(e => e.AccountId).HasColumnName("AccountID");
            entity.Property(e => e.Created).HasColumnType("datetime");
            entity.Property(e => e.Discount).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Name).HasMaxLength(89);
            entity.Property(e => e.Notes).HasMaxLength(189);
            entity.Property(e => e.TotalCost).HasColumnType("decimal(7, 2)");

            entity.HasOne(d => d.Account).WithMany(p => p.Invoices)
                .HasForeignKey(d => d.AccountId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Invoice_Account");
        });

        modelBuilder.Entity<InvoiceDetail>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__InvoiceD__3213E83F8776F8CE");

            entity.Property(e => e.InvoiceId).HasColumnName("InvoiceID");
            entity.Property(e => e.Price).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Quantity).HasColumnType("decimal(7, 2)");

            entity.HasOne(d => d.Invoice).WithMany(p => p.InvoiceDetails)
                .HasForeignKey(d => d.InvoiceId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_InvoiceDetails_Invoice");

            entity.HasOne(d => d.Product).WithMany(p => p.InvoiceDetails)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_InvoiceDetails_Product");
        });

        modelBuilder.Entity<Location>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Location__3214EC07D33CEAAD");

            entity.ToTable("Location");

            entity.Property(e => e.Address).HasMaxLength(189);
            entity.Property(e => e.City).HasMaxLength(43);
            entity.Property(e => e.Country).HasMaxLength(43);
            entity.Property(e => e.PostalCode).HasMaxLength(43);
            entity.Property(e => e.Region).HasMaxLength(43);
        });

        modelBuilder.Entity<Packaging>(entity =>
        {
            entity.ToTable("Packaging");

            entity.Property(e => e.TotalWeight).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.TypeOfPackaging).HasMaxLength(50);
            entity.Property(e => e.TypeOfWeight).HasMaxLength(50);
            entity.Property(e => e.Weight).HasColumnType("decimal(7, 2)");
        });

        modelBuilder.Entity<PlaningNextShopping>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__PlaningN__3213E83F575B50A7");

            entity.ToTable("PlaningNextShopping");

            entity.Property(e => e.AccountId).HasColumnName("AccountID");
            entity.Property(e => e.DateRange).HasColumnType("datetime");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");

            entity.HasOne(d => d.Account).WithMany(p => p.PlaningNextShoppings)
                .HasForeignKey(d => d.AccountId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlaningNextShopping_Account");

            entity.HasOne(d => d.Product).WithMany(p => p.PlaningNextShoppings)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlaningNextShopping_Product");
        });

        modelBuilder.Entity<PriceChase>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__PriceCha__3213E83FC0A0833E");

            entity.ToTable("PriceChase");

            entity.Property(e => e.AccountId).HasColumnName("AccountID");
            entity.Property(e => e.ExpectedPrice).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Price).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");

            entity.HasOne(d => d.Account).WithMany(p => p.PriceChases)
                .HasForeignKey(d => d.AccountId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PriceChase_Account");

            entity.HasOne(d => d.Product).WithMany(p => p.PriceChases)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PriceChase_Product");
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Product");

            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.DescriptionId).HasColumnName("DescriptionID");
            entity.Property(e => e.ExpireDate).HasColumnType("datetime");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("datetime")
                .HasColumnName("insertDateTime");
            entity.Property(e => e.LoginUsername)
                .HasMaxLength(50)
                .HasColumnName("loginUsername");
            entity.Property(e => e.ManufacturerId).HasColumnName("ManufacturerID");
            entity.Property(e => e.NaMjeru).HasColumnName("naMjeru");
            entity.Property(e => e.NutritionalValuesId).HasColumnName("NutritionalValuesID");
            entity.Property(e => e.PackagingId).HasColumnName("PackagingID");
            entity.Property(e => e.PhotosId).HasColumnName("PhotosID");
            entity.Property(e => e.ProductNameId).HasColumnName("ProductNameID");

            entity.HasOne(d => d.Category).WithMany(p => p.Products)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Product_Category");

            entity.HasOne(d => d.Manufacturer).WithMany(p => p.Products)
                .HasForeignKey(d => d.ManufacturerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Product_Manufacturer");

            entity.HasOne(d => d.Packaging).WithMany(p => p.Products)
                .HasForeignKey(d => d.PackagingId)
                .HasConstraintName("FK_Product_Packaging");

            entity.HasOne(d => d.ProductName).WithMany(p => p.Products)
                .HasForeignKey(d => d.ProductNameId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Product_ProductNames");
        });

        modelBuilder.Entity<ProductAlcohol>(entity =>
        {
            entity.ToTable("ProductAlcohol");

            entity.Property(e => e.AlcoholPercent).HasColumnType("decimal(7, 2)");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductAlcohols)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Alcohol_Product");
        });

        modelBuilder.Entity<ProductAllergen>(entity =>
        {
            entity.Property(e => e.Name).HasMaxLength(2050);

            entity.HasOne(d => d.Product).WithMany(p => p.ProductAllergens)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Allergens_Product");
        });

        modelBuilder.Entity<ProductCategory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Category__3213E83F870C2E3C");

            entity.ToTable("ProductCategory");

            entity.Property(e => e.Name).HasMaxLength(250);

            entity.HasOne(d => d.Parent).WithMany(p => p.InverseParent)
                .HasForeignKey(d => d.ParentId)
                .HasConstraintName("FK_Category_Category");
        });

        modelBuilder.Entity<ProductDescription>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Descript__3214EC0779DF1A59");

            entity.ToTable("ProductDescription");

            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.ShortDecription).HasMaxLength(500);

            entity.HasOne(d => d.Product).WithMany(p => p.ProductDescriptions)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductDescription_Product");
        });

        modelBuilder.Entity<ProductDiscount>(entity =>
        {
            entity.Property(e => e.DateEnd).HasColumnType("datetime");
            entity.Property(e => e.DateStart).HasColumnType("datetime");
            entity.Property(e => e.DiscountName).HasMaxLength(50);
            entity.Property(e => e.DiscountPercent).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.NewPrice).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.OldPrice).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.SellerId).HasColumnName("SellerID");
            entity.Property(e => e.TimeOfInsert).HasColumnType("datetime");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductDiscounts)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductDiscounts_Product");

            entity.HasOne(d => d.Seller).WithMany(p => p.ProductDiscounts)
                .HasForeignKey(d => d.SellerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductDiscounts_Seller");
        });

        modelBuilder.Entity<ProductDistributor>(entity =>
        {
            entity.ToTable("ProductDistributor");

            entity.Property(e => e.DistributorId).HasColumnName("DistributorID");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");

            entity.HasOne(d => d.Distributor).WithMany(p => p.ProductDistributors)
                .HasForeignKey(d => d.DistributorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductDistributor_Distributor");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductDistributors)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductDistributor_Product");
        });

        modelBuilder.Entity<ProductIngredient>(entity =>
        {
            entity.Property(e => e.IngredientsId).HasColumnName("IngredientsID");
            entity.Property(e => e.Percentage).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Weight).HasColumnType("decimal(7, 2)");

            entity.HasOne(d => d.Ingredients).WithMany(p => p.ProductIngredients)
                .HasForeignKey(d => d.IngredientsId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductIngredients_Ingredients");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductIngredients)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductIngredients_Product");
        });

        modelBuilder.Entity<ProductManufacturer>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_Manufacturer");

            entity.ToTable("ProductManufacturer");

            entity.Property(e => e.Address).HasMaxLength(189);
            entity.Property(e => e.Country).HasMaxLength(43);
            entity.Property(e => e.Name).HasMaxLength(89);
        });

        modelBuilder.Entity<ProductName>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__productN__3213E83F41B68868");

            entity.Property(e => e.DisplayName).HasMaxLength(89);
            entity.Property(e => e.NormalizedDisplayName).HasMaxLength(89);
        });

        modelBuilder.Entity<ProductNameVariant>(entity =>
        {
            entity.ToTable("ProductNameVariant");

            entity.Property(e => e.Variant).HasMaxLength(200);
            entity.Property(e => e.NormalizedVariant).HasMaxLength(200);

            entity.HasOne(d => d.ProductName)
                .WithMany(p => p.ProductNameVariants)
                .HasForeignKey(d => d.ProductNameId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_ProductNameVariant_ProductNames");
        });

        modelBuilder.Entity<ProductNutritionalValue>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Nutritio__3213E83F6F892F5D");

            entity.Property(e => e.CarboHidrates).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Energy).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Fat).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Fibers).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.FromWichSugars).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Proteins).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Salt).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.SaturatedFattyAcids).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.UnSaturatedFattyAcids).HasColumnType("decimal(7, 2)");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductNutritionalValues)
                .HasForeignKey(d => d.ProductId)
                .HasConstraintName("FK_NutritionalValues_Product1");
        });

        modelBuilder.Entity<ProductPhoto>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ProductP__3214EC078B78FC05");

            entity.Property(e => e.Name).HasMaxLength(1000);
            entity.Property(e => e.ProductId).HasColumnName("ProductID");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductPhotos)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Photos_Product");
        });

        modelBuilder.Entity<ProductSellerPriceHistory>(entity =>
        {
            entity.ToTable("ProductSellerPriceHistory");

            entity.Property(e => e.EndPriceValidity).HasColumnType("datetime");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("datetime")
                .HasColumnName("insertDateTime");
            entity.Property(e => e.LoginUsername)
                .HasMaxLength(50)
                .HasColumnName("loginUsername");
            entity.Property(e => e.Price).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.RegularPrice).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.SellerId).HasColumnName("SellerID");
            entity.Property(e => e.SellerReportDropPercentage).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.StartPriceValidity).HasColumnType("datetime");
            entity.Property(e => e.TimeOfInsert).HasColumnType("datetime");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductSellerPriceHistories)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PriceHistory_Product");

            entity.HasOne(d => d.Seller).WithMany(p => p.ProductSellerPriceHistories)
                .HasForeignKey(d => d.SellerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PriceHistory_Seller");
        });

        modelBuilder.Entity<ProductSellerPriceHistoryForDiagram>(entity =>
        {
            entity.ToTable("ProductSellerPriceHistoryForDiagram");

            entity.Property(e => e.DateTillPriceIsValid).HasColumnType("datetime");
            entity.Property(e => e.Price).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.RegularPrice).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.SellerId).HasColumnName("SellerID");
            entity.Property(e => e.SellerReportDropPercentage).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.TimeOfInsert).HasColumnType("datetime");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductSellerPriceHistoryForDiagrams)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductSellerPriceHistoryForDiagram_Product");

            entity.HasOne(d => d.Seller).WithMany(p => p.ProductSellerPriceHistoryForDiagrams)
                .HasForeignKey(d => d.SellerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductSellerPriceHistoryForDiagram_Seller");
        });

        modelBuilder.Entity<ProductUrl>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_Urls");

            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Url1)
                .HasMaxLength(350)
                .HasColumnName("url1");
            entity.Property(e => e.Url10)
                .HasMaxLength(350)
                .HasColumnName("url10");
            entity.Property(e => e.Url2)
                .HasMaxLength(350)
                .HasColumnName("url2");
            entity.Property(e => e.Url3)
                .HasMaxLength(350)
                .HasColumnName("url3");
            entity.Property(e => e.Url4)
                .HasMaxLength(350)
                .HasColumnName("url4");
            entity.Property(e => e.Url5)
                .HasMaxLength(350)
                .HasColumnName("url5");
            entity.Property(e => e.Url6)
                .HasMaxLength(350)
                .HasColumnName("url6");
            entity.Property(e => e.Url7)
                .HasMaxLength(350)
                .HasColumnName("url7");
            entity.Property(e => e.Url8)
                .HasMaxLength(350)
                .HasColumnName("url8");
            entity.Property(e => e.Url9)
                .HasMaxLength(350)
                .HasColumnName("url9");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductUrls)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Urls_Product");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Role");

            entity.Property(e => e.Name)
                .HasMaxLength(250)
                .IsUnicode(false);
        });

        modelBuilder.Entity<RoleAccount>(entity =>
        {
            entity.HasKey(e => new { e.RoleId, e.AccountId });

            entity.ToTable("RoleAccount");

            entity.HasOne(d => d.Account).WithMany(p => p.RoleAccounts)
                .HasForeignKey(d => d.AccountId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RoleAccount_Account");

            entity.HasOne(d => d.Role).WithMany(p => p.RoleAccounts)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RoleAccount_Role");
        });

        modelBuilder.Entity<Seller>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Seller__B5FAE31E137C6720");

            entity.ToTable("Seller");

            entity.Property(e => e.Name).HasMaxLength(89);
        });

        modelBuilder.Entity<SellersLocation>(entity =>
        {
            entity.Property(e => e.LocationId).HasColumnName("LocationID");
            entity.Property(e => e.SellerId).HasColumnName("SellerID");
            entity.Property(e => e.WorkingTime)
                .HasMaxLength(10)
                .IsFixedLength();

            entity.HasOne(d => d.Location).WithMany(p => p.SellersLocations)
                .HasForeignKey(d => d.LocationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SellersLocations_Location");

            entity.HasOne(d => d.Seller).WithMany(p => p.SellersLocations)
                .HasForeignKey(d => d.SellerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SellersLocations_Seller");
        });

        modelBuilder.Entity<SimilarProduct>(entity =>
        {
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.SimilarProductId).HasColumnName("similarProductID");
            entity.Property(e => e.SimilarityOcjena)
                .HasColumnType("decimal(7, 2)")
                .HasColumnName("similarityOcjena");

            entity.HasOne(d => d.Product).WithMany(p => p.SimilarProducts)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SimilarProducts_Product");
        });

        modelBuilder.Entity<SlideShow>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__SlideSho__3213E83F4C1E90EB");

            entity.ToTable("SlideShow");

            entity.Property(e => e.Description).HasMaxLength(189);
            entity.Property(e => e.Name).HasMaxLength(1043);
            entity.Property(e => e.Title).HasMaxLength(89);
        });

        modelBuilder.Entity<UserAddress>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__UserAddr__3213E83F4F66C5CB");

            entity.Property(e => e.AccountId).HasColumnName("AccountID");
            entity.Property(e => e.AddressId).HasColumnName("AddressID");

            entity.HasOne(d => d.Account).WithMany(p => p.UserAddresses)
                .HasForeignKey(d => d.AccountId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserAddresses_Account");

            entity.HasOne(d => d.Address).WithMany(p => p.UserAddresses)
                .HasForeignKey(d => d.AddressId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserAddresses_Address");
        });

        modelBuilder.Entity<ViewTrazenjeProizvodaPoImenu>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("View_TrazenjeProizvodaPoImenu");

            entity.Property(e => e.DisplayName).HasMaxLength(89);
            entity.Property(e => e.Expr1).HasMaxLength(89);
            entity.Property(e => e.Expr2).HasMaxLength(1000);
            entity.Property(e => e.Name).HasMaxLength(250);
            entity.Property(e => e.Weight).HasColumnType("decimal(7, 2)");
        });


        modelBuilder.Entity<UnmatchedReceiptItem>(entity =>
        {
            entity.ToTable("UnmatchedReceiptItems");
            entity.Property(e => e.Datum).HasDefaultValueSql("getdate()");
            entity.Property(e => e.IsMatched).HasDefaultValue(false);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
