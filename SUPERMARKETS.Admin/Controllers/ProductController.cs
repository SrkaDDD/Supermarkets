using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Admin.Data;
using SUPERMARKETS.Admin.Models;
using SUPERMARKETS.Admin.Models.ViewModels;
using SUPERMARKETS.Admin.Services;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;
using System.Text.Encodings.Web;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using SUPERMARKETS.Admin.LOGGING;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using SUPERMARKETS.Admin.Services;

namespace SUPERMARKETS.Admin.Controllers
{
    public class ProductController : Controller
    {
        private readonly ProductService _productService;

        private readonly IServiceProvider _serviceProvider;

        private SupermarketsContext db = new SupermarketsContext();

        public ProductController(SupermarketsContext _db, ProductService productService, IServiceProvider serviceProvider)
        {
            db = _db;
            _productService = productService;
            _serviceProvider = serviceProvider;
        }

        //[Route("")]
        //[Route("index")]
        //public IActionResult Index()
        //{
        //    ViewBag.Products = db.Products.Include(a=>a.ProductPhotos).Include(a=>a.Category).Include(a=>a.ProductName).ToList();
        //    return View();
        //}

        [Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct")] // For all logged-in users
        public async Task<IActionResult> Index(int page = 1, int brProizvodaPoStranici = 24, string search = "", int scrollToId = 1)
        {
            if (brProizvodaPoStranici == 24)
                ViewBag.btn24 = true;
            else
                ViewBag.btn24 = false;
            if (brProizvodaPoStranici == 48)
                ViewBag.btn48 = true;
            else
                ViewBag.btn48 = false;
            if (brProizvodaPoStranici == 96)
                ViewBag.btn96 = true;
            else
                ViewBag.btn96 = false;


            if (!string.IsNullOrEmpty(search))/////ukoliko search nije prazan, vracam samo proizvode za search
            {
                ViewBag.CurrentSearch = search;
                var query2 = db.Products.Where(p => p.ProductName.DisplayName.Contains(search) ||
                                             p.Category.Name.Contains(search)).Include(a => a.ProductPhotos).Include(a => a.Category).Include(a => a.ProductName).AsQueryable();
                int totalProducts2 = await query2.CountAsync(); // Get total count for pagination
                var products2 = await query2
                    .OrderBy(p => p.Id) // Sort for consistent pagination
                    .Skip((page - 1) * brProizvodaPoStranici) // Skip previous pages
                    .Take(brProizvodaPoStranici) // Take only required products
                    .ToListAsync();

                var model2 = new ProductListViewModel
                {
                    ProductPerPage = brProizvodaPoStranici,
                    Products = products2,
                    CurrentPage = page,
                    TotalPages = (int)Math.Ceiling((double)totalProducts2 / brProizvodaPoStranici)
                };

                ViewBag.ScrollToId = scrollToId;
                return View(model2);
            }

            var query = db.Products.Include(a => a.ProductPhotos).Include(a => a.Category).Include(a => a.ProductName).AsQueryable();

            int totalProducts = await query.CountAsync(); // Get total count for pagination
            var products = await query
                .OrderBy(p => p.Id) // Sort for consistent pagination
                .Skip((page - 1) * brProizvodaPoStranici) // Skip previous pages
                .Take(brProizvodaPoStranici) // Take only required products
                .ToListAsync();


            var model = new ProductListViewModel
            {
                ProductPerPage = brProizvodaPoStranici,
                Products = products,
                CurrentPage = page,
                TotalPages = (int)Math.Ceiling((double)totalProducts / brProizvodaPoStranici)
            };
            return View(model);
        }






        private static readonly HashSet<string> _supportedExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".tiff", ".tif" };

        [HttpPost]
        public async Task<IActionResult> UploadProductPhoto(int productId, IFormFile file, bool status, bool featured)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Niste izabrali fajl");

            var ext = Path.GetExtension(file.FileName);
            if (!_supportedExtensions.Contains(ext))
                return Json(new { success = false, message = $"Format '{ext}' nije podržan. Koristite JPEG, PNG, WebP ili GIF." });

            using var memoryStream = new MemoryStream();
            await file.CopyToAsync(memoryStream);
            byte[] originalImageBytes = memoryStream.ToArray();

            byte[] compressedImageBytes = originalImageBytes;
            // Compress the image before storing
            if (file.Length > 50 * 1024)
            {
                compressedImageBytes = CompressImage(originalImageBytes, 43); // 17% quality
            }
            if (compressedImageBytes.Length > 50 * 1024)
            {
                compressedImageBytes = CompressImage(compressedImageBytes, 43); // 17% quality
            }
            if (compressedImageBytes.Length > 50 * 1024)
            {
                compressedImageBytes = CompressImage(compressedImageBytes, 43); // 17% quality
            }
            if (compressedImageBytes.Length > 50 * 1024)
            {
                compressedImageBytes = CompressImage(compressedImageBytes, 43); // 17% quality
            }
            if (compressedImageBytes.Length > 50 * 1024)
            {
                compressedImageBytes = CompressImage(compressedImageBytes, 43); // 17% quality
            }
            if (compressedImageBytes.Length > 50 * 1024)
            {
                compressedImageBytes = CompressImage(compressedImageBytes, 43); // 17% quality
            }
            if (compressedImageBytes.Length > 50 * 1024)
            {
                compressedImageBytes = CompressImage(compressedImageBytes, 43); // 17% quality
            }

            var productPhoto = new ProductPhoto
            {
                Name = file.FileName,
                ProductId = productId,
                Status = status,
                Data = compressedImageBytes,
                DataMobile = ResizeToVariant(compressedImageBytes, 300, 75),
                DataWeb = ResizeToVariant(compressedImageBytes, 800, 85),
                Featured = featured
            };

            db.ProductPhotos.Add(productPhoto);
            db.SaveChanges();

            return Json(new { success = true, message = "Fotografija uspješno dodata!" });
        }





        private byte[] CompressImage(byte[] imageBytes, int quality = 23)
        {
            using var inputStream = new MemoryStream(imageBytes);
            using var image = SixLabors.ImageSharp.Image.Load(inputStream);

            // Resize the image (Optional: Change size for optimization)
            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Mode = ResizeMode.Max,
                Size = new Size(800, 800) // Resize to max 800x800
            }));

            using var outputStream = new MemoryStream();
            image.Save(outputStream, new JpegEncoder { Quality = quality }); // Save with compression
            return outputStream.ToArray();
        }

        private byte[]? ResizeToVariant(byte[] imageBytes, int maxSize, int quality)
        {
            try
            {
                using var inputStream = new MemoryStream(imageBytes);
                using var image = SixLabors.ImageSharp.Image.Load(inputStream);

                image.Mutate(x => x
                    .BackgroundColor(SixLabors.ImageSharp.Color.White)
                    .Resize(new ResizeOptions
                    {
                        Mode = ResizeMode.Max,
                        Size = new Size(maxSize, maxSize)
                    }));

                using var outputStream = new MemoryStream();
                image.Save(outputStream, new WebpEncoder { Quality = quality });
                return outputStream.ToArray();
            }
            catch
            {
                return null;
            }
        }


        [HttpPost]
        public async Task<IActionResult> SaveProductName(string productName)
        {
            if (string.IsNullOrWhiteSpace(productName))
            {
                return BadRequest("Polje za naziv proizvoda ne može biti prazno.");
            }

            var normalizedInput = ProductService.RemoveDiacritics(productName.ToLowerInvariant());
            var existingProductName = await db.ProductNames
                .Include(pn => pn.ProductNameVariants)
                .FirstOrDefaultAsync(pn => pn.DisplayName == productName ||
                                           pn.ProductNameVariants.Any(v => v.NormalizedVariant == normalizedInput));

            if (existingProductName == null)
            {
                var newProductName = new ProductName { DisplayName = productName };
                db.ProductNames.Add(newProductName);
                await db.SaveChangesAsync();
                return Json(new { id = newProductName.Id });
            }

            return Json(new { id = existingProductName.Id });
        }

        [Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct")]
        [HttpGet]
        //[Route("delete/{id}")]
        public IActionResult Delete(int id)
        {
            try
            {
                var product = db.Products
        .Include(p => p.ProductPhotos) // Include related photos
        .FirstOrDefault(p => p.Id == id);

                if (product != null)
                {
                    // Remove all photos linked to the product
                    db.ProductPhotos.RemoveRange(product.ProductPhotos);

                    // Remove the product itself
                    db.Products.Remove(product);
                    db.SaveChanges();

                    ActionLogger.LogAction(
           _serviceProvider,
           User.Identity?.Name ?? "Anonymous",
           "Brisanje proizvoda",
           "Product",
           "Delete",
           "Brisanje proizvoda iz menija Proizvodi -> Lista proizvoda(dugme Obrisi proizvod)",
           product.Id, //productId
           0,          //priceId
           0,          //photoId
           0,          //categoryId
           0           //invoiceId
       );


                    TempData["success"] = "Uspješno brisanje proizvoda!";
                }
                else
                {
                    TempData["danger"] = "Proizvod nije pronađen!";
                }
            }
            catch (Exception e)
            {
                TempData["error"] = e.Message;
            }
            return RedirectToAction("index", "product");

        }





        //[HttpGet]
        //[Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct")]
        //[Route("edit")]
        //public async Task<IActionResult> Edit()
        //{
        //    return View(new ProductViewModel()); // Return an empty model for the view
        //}


        [HttpGet]
        [Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct")]
        [Route("edit/{id}")]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await db.Products
                .Include(p => p.ProductPhotos)
                .Include(p => p.ProductName)
                .Include(p => p.ProductDescriptions)
                .Include(p => p.Packaging) // uključujemo i pakovanje
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null) return NotFound();

            var allCategoriesEdit = db.ProductCategories.OrderBy(c => c.Name).ToList();
            ViewBag.CategoryHtml = RenderCategoryHtml(BuildCategoryTree(allCategoriesEdit));

            var model = new ProductViewModel
            {
                Id = product.Id,
                Name = product.ProductName.DisplayName,
                ProductNameId = product.ProductNameId,
                ManufacturerId = product.ManufacturerId,
                CategoryId = product.CategoryId,
                Status = product.Status,
                Featured = product.Featured,
                IsEdible = product.IsEdible ?? false,
                PackagingId = product.PackagingId,
                SelectedPackagingDisplay = product.Packaging != null
                    ? $"{product.Packaging.TypeOfPackaging} - {product.Packaging.TypeOfWeight} - {product.Packaging.Weight}g × {product.Packaging.NumberOfProductsInPackaging}"
                    : "",

                ShortDescription = product.ProductDescriptions.FirstOrDefault()?.ShortDecription,
                LongDescription = product.ProductDescriptions.FirstOrDefault()?.LongDescription,
                Sastav = product.ProductDescriptions.FirstOrDefault()?.Sastav,
                naMjeru = product.NaMjeru ?? false,

                Photos = product.ProductPhotos.Select(p => new ProductPhotoViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    DataUrl = p.Data != null ? $"data:image/jpeg;base64,{Convert.ToBase64String(p.Data)}" : "",
                    Featured = p.Featured
                }).ToList(),

                Manufacturers = db.ProductManufacturers
                    .Select(m => new SelectListItem { Value = m.Id.ToString(), Text = m.Name }),

                Categories = db.ProductCategories
                    .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name }),

                PackagingList = db.Packagings
                    .Select(p => new PackagingViewModel
                    {
                        Id = p.Id,
                        TypeOfPackaging = p.TypeOfPackaging,
                        TypeOfWeight = p.TypeOfWeight,
                        Weight = p.Weight,
                        TotalWeight = p.TotalWeight,
                        NumberOfProductsInPackaging = p.NumberOfProductsInPackaging
                    }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct")]
        [Route("edit/{id}")]
        public async Task<IActionResult> Edit(ProductViewModel model)
        {
            ModelState.Remove("AvailableManufacturers");
            ModelState.Remove("AvailableCategories");
            ModelState.Remove("Manufacturers");
            ModelState.Remove("Categories");
            ModelState.Remove("LongDescription");
            ModelState.Remove("ShortDescription");
            ModelState.Remove("Sastav");
            ModelState.Remove("SelectedPackagingDisplay");
            ModelState.Remove("Name");

            if (!ModelState.IsValid)
            {
                model.Manufacturers = db.ProductManufacturers.Select(m => new SelectListItem { Value = m.Id.ToString(), Text = m.Name });
                model.Categories = db.ProductCategories.Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name });
                model.PackagingList = db.Packagings.Select(p => new PackagingViewModel
                {
                    Id = p.Id,
                    TypeOfPackaging = p.TypeOfPackaging,
                    TypeOfWeight = p.TypeOfWeight,
                    Weight = p.Weight,
                    TotalWeight = p.TotalWeight,
                    NumberOfProductsInPackaging = p.NumberOfProductsInPackaging
                }).ToList();
                return View(model);
            }

            var product = await db.Products
                .Include(p => p.ProductPhotos)
                .FirstOrDefaultAsync(p => p.Id == model.Id);

            if (product == null) return NotFound();

            product.ProductNameId = model.ProductNameId;
            product.ManufacturerId = model.ManufacturerId;
            product.CategoryId = model.CategoryId;
            product.Status = model.Status;
            product.Featured = model.Featured;
            product.IsEdible = model.IsEdible;
            product.NaMjeru = model.naMjeru;
            product.PackagingId = model.PackagingId;

            // Snimi kratki i dugi opis i sastav
            var existingDesc = await db.ProductDescriptions
                .FirstOrDefaultAsync(d => d.ProductId == product.Id);
            if (existingDesc != null)
            {
                existingDesc.ShortDecription = model.ShortDescription;
                existingDesc.LongDescription = model.LongDescription;
                existingDesc.Sastav = model.Sastav;
                db.ProductDescriptions.Update(existingDesc);
            }
            else if (!string.IsNullOrWhiteSpace(model.ShortDescription) || !string.IsNullOrWhiteSpace(model.LongDescription) || !string.IsNullOrWhiteSpace(model.Sastav))
            {
                db.ProductDescriptions.Add(new ProductDescription
                {
                    ProductId = product.Id,
                    ShortDecription = model.ShortDescription,
                    LongDescription = model.LongDescription,
                    Sastav = model.Sastav
                });
            }

            if (model.ProductPhotos != null && model.ProductPhotos.Any())
            {
                // Makni featured sa svih postojećih slika
                foreach (var existingPhoto in product.ProductPhotos)
                    existingPhoto.Featured = false;

                int featuredIndex = model.FeaturedPhotoIndex;
                ProductPhoto? firstNewPhoto = null;

                for (int i = 0; i < model.ProductPhotos.Count; i++)
                {
                    var file = model.ProductPhotos[i];
                    var ext = Path.GetExtension(file.FileName);
                    if (!_supportedExtensions.Contains(ext))
                    {
                        TempData["PhotoError"] = $"Fotografija '{file.FileName}' nije dodata — format '{ext}' nije podržan. Koristite JPEG, PNG, WebP ili GIF.";
                        continue;
                    }
                    using var ms = new MemoryStream();
                    await file.CopyToAsync(ms);
                    var rawBytes = ms.ToArray();

                    // Kompresuj ako je potrebno
                    var compressedBytes = rawBytes;
                    if (rawBytes.Length > 50 * 1024)
                        compressedBytes = CompressImage(rawBytes, 43);

                    bool isFeatured = (i == featuredIndex);
                    var newPhoto = new ProductPhoto
                    {
                        ProductId = product.Id,
                        Name = file.FileName,
                        Data = compressedBytes,
                        DataMobile = ResizeToVariant(compressedBytes, 300, 75),
                        DataWeb = ResizeToVariant(compressedBytes, 800, 85),
                        Featured = isFeatured
                    };
                    db.ProductPhotos.Add(newPhoto);
                    if (i == 0) firstNewPhoto = newPhoto;

                    ActionLogger.LogAction(
                        _serviceProvider,
                        User.Identity?.Name ?? "Anonymous",
                        "Izmjena proizvoda",
                        "Product",
                        "Edit(Dio za fotografije)",
                        "Izmjena proizvoda iz menija Proizvodi -> Lista proizvoda (dio za fotografije)",
                        product.Id, 0, 0, 0, 0
                    );
                }

                await db.SaveChangesAsync();

                // Ažuriraj PhotosId — koristi odabranu featured ili prvu novu
                var featured = product.ProductPhotos.FirstOrDefault(p => p.Featured)
                    ?? db.ProductPhotos.Where(p => p.ProductId == product.Id).OrderByDescending(p => p.Id).FirstOrDefault();
                if (featured != null)
                {
                    product.PhotosId = featured.Id;
                    db.Products.Update(product);
                }
            }

            await db.SaveChangesAsync();

            ActionLogger.LogAction(
                _serviceProvider,
                User.Identity?.Name ?? "Anonymous",
                "Izmjena proizvoda",
                "Product",
                "Edit",
                "Izmjena proizvoda iz menija Proizvodi -> Lista proizvoda",
                product.Id,
                0,
                0,
                0,
                0
            );

            return RedirectToAction("Index");
        }


        [HttpPost]
        public IActionResult SetFeaturedPhoto(int productId, int photoId)
        {
            var productPhotos = db.ProductPhotos.Where(p => p.ProductId == productId).ToList();

            // Set all photos as NOT featured
            foreach (var photo in productPhotos)
            {
                photo.Featured = false;
            }

            // Set the selected photo as featured
            var featuredPhoto = productPhotos.FirstOrDefault(p => p.Id == photoId);
            if (featuredPhoto != null)
            {
                featuredPhoto.Featured = true;

                // Ažuriraj PhotosId na proizvodu
                var product = db.Products.FirstOrDefault(p => p.Id == productId);
                if (product != null)
                {
                    product.PhotosId = photoId;
                    db.Products.Update(product);
                }

                db.SaveChanges();
                return Json(new { success = true });
            }

            return Json(new { success = false });
        }

        [HttpPost]
        public IActionResult DeletePhoto(int id)
        {
            var photo = db.ProductPhotos.FirstOrDefault(p => p.Id == id);
            if (photo != null)
            {
                db.ProductPhotos.Remove(photo);
                db.SaveChanges();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }



        public IActionResult Match2(int nekiParametar)
        {
            string inputProductName = "ajvar ljuti bakina tajna 550g";

            if (string.IsNullOrEmpty(inputProductName))
            {
                return View("Error"); // Return an error view if the input is invalid
            }

            var matchedProducts = _productService.GetSimilarProductsAsync(inputProductName, 0);

            return View(matchedProducts); // Pass the matched products to the view
        }


        public async Task<IActionResult> UnosCijeneProizvoda()
        {
            return View();
        }



        [HttpGet]
        [Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct")]
        public IActionResult Add2(string name, string picture, string description,
                           string manufacturer, string prodavnica,
                           string cijena, string regularnaCijena, string datum, string validto)
        {
            ViewBag.Manufacturers = db.ProductManufacturers
                .Select(m => new SelectListItem { Value = m.Id.ToString(), Text = m.Name })
                .ToList();

            var allCategories = db.ProductCategories.OrderBy(c => c.Name).ToList();
            ViewBag.CategoryHtml = RenderCategoryHtml(BuildCategoryTree(allCategories));

            ViewBag.Sellers = db.Sellers.ToList();
            ViewBag.Datum = datum;
            ViewBag.ValidTo = validto;

            var model = new ProductViewModel3
            {
                Name = name,
                Image = !string.IsNullOrEmpty(picture) ? picture : null,
                Description = description,
                Manufacturer = manufacturer,
                Manufacturers = db.ProductManufacturers
                    .Select(m => new SelectListItem { Value = m.Id.ToString(), Text = m.Name }),
                Categories = Enumerable.Empty<SelectListItem>(),
                PackagingList = db.Packagings
                    .Select(p => new PackagingViewModel
                    {
                        Id = p.Id,
                        TypeOfPackaging = p.TypeOfPackaging,
                        TypeOfWeight = p.TypeOfWeight,
                        Weight = p.Weight,
                        TotalWeight = p.TotalWeight,
                        NumberOfProductsInPackaging = p.NumberOfProductsInPackaging
                    }).ToList()
            };

            return View(model);
        }



        [HttpPost]
        [Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct")]
        public IActionResult CreateManufacturer([FromBody] ProductManufacturer model)
        {
            if (string.IsNullOrWhiteSpace(model.Name))
            {
                return Json(new { success = false, message = "Manufacturer name is required." });
            }

            var manufacturer = new ProductManufacturer
            {
                Name = model.Name,
                Country = model.Country,
                Address = model.Address
            };

            db.ProductManufacturers.Add(manufacturer);
            db.SaveChanges();

            return Json(new { success = true, id = manufacturer.Id, name = manufacturer.Name });
        }

        [HttpGet]
        public IActionResult GetManufacturers()
        {
            var manufacturers = db.ProductManufacturers
                .Select(m => new { id = m.Id, name = m.Name })
                .ToList();

            return Json(manufacturers);
        }


        [HttpGet]
        [Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct")]
        public IActionResult Add()
        {
            ViewBag.Manufacturers = db.ProductManufacturers
        .Select(m => new SelectListItem { Value = m.Id.ToString(), Text = m.Name })
        .ToList();


            var categories = db.ProductCategories
        //.Where(c => c.Status) // Optional: only active
        .OrderBy(c => c.Name)
        .ToList();

            var selectList = new List<SelectListItem>();
            var allCategories = db.ProductCategories.OrderBy(c => c.Name).ToList();
            var categoryTree = BuildCategoryTree(allCategories);
            ViewBag.CategoryHtml = RenderCategoryHtml(categoryTree);

            //var model = new ProductViewModel
            //{

            //    Manufacturers = db.ProductManufacturers.Select(m => new SelectListItem { Value = m.Id.ToString(), Text = m.Name }),
            //    Categories = selectList

            //};

            ViewBag.Sellers = db.Sellers.ToList();

            ViewBag.CategoryList = selectList;

            var model = new ProductViewModel
            {
                PackagingList = db.Packagings
                    .Select(p => new PackagingViewModel
                    {
                        Id = p.Id,
                        TypeOfPackaging = p.TypeOfPackaging,
                        TypeOfWeight = p.TypeOfWeight,
                        Weight = p.Weight,
                        TotalWeight = p.TotalWeight,
                        NumberOfProductsInPackaging = p.NumberOfProductsInPackaging
                    }).ToList()
            };
            return View(model);

        }

        private List<CategoryNode> BuildCategoryTree(List<ProductCategory> categories, int? parentId = null)
        {
            return categories
                .Where(c => c.ParentId == parentId)
                .Select(c => new CategoryNode
                {
                    Id = c.Id,
                    Name = c.Name,
                    Children = BuildCategoryTree(categories, c.Id)
                }).ToList();
        }

        private string RenderCategoryHtml(List<CategoryNode> categories, int level = 0)
        {
            var sb = new StringBuilder();
            foreach (var cat in categories)
            {
                bool hasChildren = cat.Children.Any();
                sb.Append($"<li class=\"cat-item\" data-id=\"{cat.Id}\" data-name=\"{WebUtility.HtmlEncode(cat.Name)}\">");
                sb.Append($"<span class=\"cat-label\">{WebUtility.HtmlEncode(cat.Name)}</span>");
                if (hasChildren)
                {
                    sb.Append(" <span class=\"cat-toggle\">&#9654;</span>");
                    sb.Append("<ul class=\"cat-children\">");
                    sb.Append(RenderCategoryHtml(cat.Children, level + 1));
                    sb.Append("</ul>");
                }
                sb.Append("</li>");
            }
            return sb.ToString();
        }

        private List<CategoryNode> BuildCategoryHierarchy(List<ProductCategory> categories, int? parentId = null)
        {
            return categories
                .Where(c => c.ParentId == parentId)
                .Select(c => new CategoryNode
                {
                    Id = c.Id,
                    Name = c.Name,
                    Children = BuildCategoryHierarchy(categories, c.Id)
                }).ToList();
        }



        [HttpPost]
        [Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(ProductViewModel model, string TempPrice_SellerId, decimal? TempPrice_RegularPrice,
        decimal? TempPrice_NewPrice, DateTime? TempPrice_StartDate, DateTime? TempPrice_EndDate)
        {
            ModelState.Remove("AvailableManufacturers");
            ModelState.Remove("Photos");
            ModelState.Remove("AvailableCategories");
            ModelState.Remove("Manufacturers");
            ModelState.Remove("Categories");
            ModelState.Remove("DescriptionId");
            ModelState.Remove("ProductPhoto");
            ModelState.Remove("LongDescription");
            ModelState.Remove("ShortDescription");
            ModelState.Remove("Sastav");
            ModelState.Remove("TempPrice_SellerId");
            ModelState.Remove("SelectedPackagingDisplay");

            if (ModelState.IsValid)
            {
                var product = new Product
                {
                    ProductNameId = model.ProductNameId,
                    ManufacturerId = model.ManufacturerId,
                    CategoryId = model.CategoryId,
                    NaMjeru = model.naMjeru,
                    IsEdible = model.IsEdible,
                    PackagingId = model.PackagingId,
                    Status = model.Status,
                    Featured = model.Featured,
                    LoginUsername = User.Identity.Name,
                    InsertDateTime = DateTime.UtcNow
                };
                db.Products.Add(product);
                await db.SaveChangesAsync();

                // ── Opisi ─────────────────────────────────────────────────────
                if (!string.IsNullOrWhiteSpace(model.ShortDescription) || !string.IsNullOrWhiteSpace(model.LongDescription) || !string.IsNullOrWhiteSpace(model.Sastav))
                {
                    var desc = new ProductDescription
                    {
                        ProductId = product.Id,
                        ShortDecription = model.ShortDescription,
                        LongDescription = model.LongDescription,
                        Sastav = model.Sastav
                    };
                    db.ProductDescriptions.Add(desc);
                    await db.SaveChangesAsync();
                }

                ActionLogger.LogAction(
                    _serviceProvider,
                    User.Identity?.Name ?? "Anonymous",
                    "Dodavanje proizvoda",
                    "Product",
                    "Add",
                    "Dodavanje novog proizvoda iz menija Proizvodi -> Dodaj",
                    product.Id, 0, 0, 0, 0
                );

                // ── Cijena ───────────────────────────────────────────────────
                if (!string.IsNullOrEmpty(TempPrice_SellerId) && TempPrice_NewPrice.HasValue && TempPrice_StartDate.HasValue)
                {
                    var price = new ProductSellerPriceHistory
                    {
                        ProductId = product.Id,
                        SellerId = int.Parse(TempPrice_SellerId),
                        RegularPrice = TempPrice_RegularPrice ?? TempPrice_NewPrice.Value,
                        Price = TempPrice_NewPrice.Value,
                        StartPriceValidity = TempPrice_StartDate.Value,
                        EndPriceValidity = TempPrice_EndDate,
                        SellerReportDropPercentage = TempPrice_RegularPrice.HasValue
                            ? (TempPrice_RegularPrice.Value - TempPrice_NewPrice.Value) / TempPrice_RegularPrice.Value * 100
                            : 0,
                        LoginUsername = User.Identity.Name,
                        InsertDateTime = DateTime.UtcNow,
                        TimeOfInsert = DateTime.UtcNow
                    };

                    db.ProductSellerPriceHistories.Add(price);
                    await db.SaveChangesAsync();

                    ActionLogger.LogAction(
                        _serviceProvider,
                        User.Identity?.Name ?? "Anonymous",
                        "Dodavanje proizvoda(cijena)",
                        "Product",
                        "Add(Dio za dodavanje cijene)",
                        "Dodavanje novog proizvoda iz menija Proizvodi -> Dodaj (Dio za dodavanje cijene proizvoda)",
                        product.Id, price.Id, 0, 0, 0
                    );
                }

                // ── Fotografije ───────────────────────────────────────────────
                if (model.ProductPhotos != null && model.ProductPhotos.Any())
                {
                    // Ručno uploadovane fotografije
                    for (int i = 0; i < model.ProductPhotos.Count; i++)
                    {
                        await UploadProductPhoto(product.Id, model.ProductPhotos[i], true, (i == model.FeaturedPhotoIndex));
                    }

                    // Postavi featured photo — uzmi zadnju sačuvanu sliku za ovaj proizvod
                    var savedPhotos = db.ProductPhotos.Where(p => p.ProductId == product.Id).ToList();
                    var featuredPhoto = savedPhotos.FirstOrDefault(p => p.Featured);
                    if (featuredPhoto != null)
                    {
                        product.PhotosId = featuredPhoto.Id;
                        db.Products.Update(product);
                        await db.SaveChangesAsync();
                    }
                }
                else
                {
                    // Provjeri da li postoji AI slika
                    var aiImageBase64 = Request.Form["aiImageBase64"].ToString();

                    if (!string.IsNullOrEmpty(aiImageBase64))
                    {
                        // Ukloni "data:image/jpeg;base64," prefiks
                        var base64Data = aiImageBase64.Contains(",")
                            ? aiImageBase64.Split(',')[1]
                            : aiImageBase64;

                        var imageBytes = Convert.FromBase64String(base64Data);

                        var aiPhoto = new ProductPhoto
                        {
                            Name = $"ai_{product.Id}.jpg",
                            Data = imageBytes,
                            DataMobile = ResizeToVariant(imageBytes, 300, 75),
                            DataWeb = ResizeToVariant(imageBytes, 800, 85),
                            ProductId = product.Id,
                            Featured = true
                        };
                        db.ProductPhotos.Add(aiPhoto);
                        await db.SaveChangesAsync();

                        product.PhotosId = aiPhoto.Id;
                        db.Products.Update(product);
                        await db.SaveChangesAsync();

                        ActionLogger.LogAction(
                            _serviceProvider,
                            User.Identity?.Name ?? "Anonymous",
                            "Dodavanje proizvoda",
                            "Product",
                            "Add(AI fotografija)",
                            "Dodavanje fotografije pronađene putem AI pretrage",
                            product.Id, 0, aiPhoto.Id, 0, 0
                        );
                    }
                    else
                    {
                        // Default fotografija
                        var defaultBytes = System.IO.File.ReadAllBytes("wwwroot/images/default.jpg");
                        var defaultPhoto = new ProductPhoto
                        {
                            Name = "default.jpg",
                            Data = defaultBytes,
                            DataMobile = ResizeToVariant(defaultBytes, 300, 75),
                            DataWeb = ResizeToVariant(defaultBytes, 800, 85),
                            ProductId = product.Id
                        };
                        db.ProductPhotos.Add(defaultPhoto);
                        await db.SaveChangesAsync();

                        product.PhotosId = defaultPhoto.Id;
                        db.Products.Update(product);
                        await db.SaveChangesAsync();
                    }
                }

                // ── TempData za success poruku ────────────────────────────────
                TempData["ProductAdded"] = true;
                TempData["ProductName"] = db.ProductNames.FirstOrDefault(t => t.Id == model.ProductNameId)?.DisplayName;
                TempData["Manufacturer"] = db.ProductManufacturers.FirstOrDefault(m => m.Id == model.ManufacturerId)?.Name;
                TempData["Price"] = TempPrice_NewPrice?.ToString("0.00");
                TempData["Seller"] = !string.IsNullOrEmpty(TempPrice_SellerId)
                    ? db.Sellers.FirstOrDefault(s => s.Id == int.Parse(TempPrice_SellerId))?.Name
                    : null;
                TempData["PhotoId"] = db.ProductPhotos
                    .Where(p => p.ProductId == product.Id && p.Featured)
                    .FirstOrDefault()?.Id;

                return RedirectToAction("Similar", new { scrollToProductId = product.Id });
            }

            // ── ModelState nije validan — repopuliraj ViewBag ─────────────────
            ViewBag.Manufacturers = db.ProductManufacturers
                .Select(m => new SelectListItem { Value = m.Id.ToString(), Text = m.Name })
                .ToList();

            var allCategories = db.ProductCategories.OrderBy(c => c.Name).ToList();
            var flatCategories = db.ProductCategories.ToList();

            ViewBag.CategoryTree = BuildCategoryHierarchy(flatCategories);
            ViewBag.CategoryList = new List<SelectListItem>();
            ViewBag.Sellers = db.Sellers.ToList();

            return View(model);
        }



        [HttpGet]
        public IActionResult GetPhoto(int id)
        {
            var photo = db.ProductPhotos.FirstOrDefault(p => p.Id == id);
            if (photo == null || photo.Data == null)
                return File("~/images/default.jpg", "image/jpeg");

            return File(photo.Data, "image/jpeg"); // or use image/png based on your format
        }







        // Search products by name
        public async Task<IActionResult> SearchProducts(string query)
        {
            var products = await db.Products
                .Include(p => p.ProductName)
                .Include(p => p.ProductPhotos)
                .Where(p => p.ProductName.DisplayName.Contains(query))
                .Select(p => new
                {
                    p.Id,
                    Name = p.ProductName.DisplayName,
                    Image = p.ProductPhotos.FirstOrDefault() != null
                        ? Convert.ToBase64String(p.ProductPhotos.FirstOrDefault().Data)
                        : null
                })
                .ToListAsync();

            return Json(products);
        }

        [HttpGet]
        public IActionResult GetRegularPrice(int productId, int sellerId)
        {
            var lastPrice = db.ProductSellerPriceHistories
                .Where(p => p.ProductId == productId && p.SellerId == sellerId)
                .OrderByDescending(p => p.TimeOfInsert)
                .Select(p => p.RegularPrice)
                .FirstOrDefault();

            if (lastPrice == null)
            {
                return Json(new { success = false }); // No record found
            }

            return Json(new { success = true, regularPrice = lastPrice });
        }

        // Fetch last price for a seller
        public async Task<IActionResult> GetLastPrice(int productId, int sellerId)
        {
            var lastPrice = await db.ProductSellerPriceHistories
                .Where(p => p.ProductId == productId && p.SellerId == sellerId)
                .OrderByDescending(p => p.TimeOfInsert)
                .Select(p => new { p.Price, p.RegularPrice })
                .FirstOrDefaultAsync();

            return Json(lastPrice);
        }




        [HttpGet]
        [Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct")]
        public async Task<IActionResult> InsertPrice(int? productId)
        {
            ViewBag.Sellers = await db.Sellers.ToListAsync();

            if (productId.HasValue)
            {
                var product = await db.Products
                    .Include(p => p.ProductName)
                    .Include(p => p.ProductPhotos)
                    .FirstOrDefaultAsync(p => p.Id == productId);

                if (product != null)
                {
                    ViewBag.SelectedProduct = new
                    {
                        Id = product.Id,
                        Name = product.ProductName?.DisplayName,
                        Image = product.ProductPhotos.FirstOrDefault()?.Data != null
                            ? Convert.ToBase64String(product.ProductPhotos.FirstOrDefault().Data)
                            : null
                    };
                }
            }

            return View();
        }


        // Insert a new price
        [HttpPost]
        [Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct")]
        public async Task<IActionResult> InsertPrice(ProductSellerPriceHistory model)
        {
            // Prevent duplicate entries
            var exists = await db.ProductSellerPriceHistories
                .AnyAsync(p => p.ProductId == model.ProductId &&
                               p.SellerId == model.SellerId &&
                               p.StartPriceValidity == model.StartPriceValidity &&
                               p.EndPriceValidity == model.EndPriceValidity);

            if (exists)
            {
                return BadRequest("Zapis sa istom cijenom, prodavcem, datumom početka i datumom kraja akcije za ovaj proizvod već postoji u bazi.");
            }

            model.TimeOfInsert = DateTime.UtcNow;
            db.ProductSellerPriceHistories.Add(model);
            await db.SaveChangesAsync();

            ActionLogger.LogAction(
            _serviceProvider,
            User.Identity?.Name ?? "Anonymous",
            "Dodavanje cijene proizvoda",
            "Product",
            "InsertPrice",
            "Dodavanje cijene proizvoda Proizvod -> Dodaj cijenu",
            model.ProductId, //productId
            model.Id,          //priceId
            0,     //photoId
            0,          //categoryId
            0           //invoiceId
            );

            // Fetch product and seller details for alert
            var product = await db.Products
                .Include(p => p.ProductName)
                .Include(p => p.ProductPhotos)
                .FirstOrDefaultAsync(p => p.Id == model.ProductId);

            var seller = await db.Sellers.FindAsync(model.SellerId);

            return Json(new
            {
                Success = true,
                ProductImage = product?.ProductPhotos.FirstOrDefault()?.Data != null
                    ? Convert.ToBase64String(product.ProductPhotos.FirstOrDefault().Data)
                    : null,
                ProductName = product?.ProductName.DisplayName,
                SellerName = seller?.Name,
                NewPrice = model.Price,
                RegularPrice = model.RegularPrice,
                Discount = model.RegularPrice > 0 ? Math.Round((decimal)(100 - (model.Price / model.RegularPrice * 100)), 2) : 0,
                StartDate = model.StartPriceValidity?.ToShortDateString(),
                EndDate = model.EndPriceValidity?.ToShortDateString()
            });
        }




        public async Task<IActionResult> PriceIndex(int productId)
        {
            var product = await db.Products
                .Include(p => p.ProductName)
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (product == null)
            {
                return NotFound();
            }

            var prices = await db.ProductSellerPriceHistories
                .Where(p => p.ProductId == productId)
                .Include(p => p.Seller) // if you have Seller table
                .OrderByDescending(p => p.StartPriceValidity)
                .ToListAsync();

            var model = new PriceIndexViewModel
            {
                ProductId = productId,
                ProductName = product.ProductName.DisplayName, // Or however you store it
                Prices = prices
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditPrice(int id, int? returnPage = null, int? returnProductId = null)
        {
            var price = await db.ProductSellerPriceHistories
                .Include(p => p.Seller)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (price == null)
            {
                return NotFound();
            }

            var model = new EditPriceViewModel
            {
                Id = price.Id,
                SellerId = price.SellerId,
                RegularPrice = price.RegularPrice,
                Price = price.Price,
                StartPriceValidity = price.StartPriceValidity,
                EndPriceValidity = price.EndPriceValidity,
                AvailableSellers = db.Sellers
                    .Select(s => new SelectListItem
                    {
                        Value = s.Id.ToString(),
                        Text = s.Name
                    }).ToList(),

                ReturnPage = returnPage,
                ReturnProductId = returnProductId
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPrice(EditPriceViewModel model)
        {
            ModelState.Remove("AvailableSellers");
            if (ModelState.IsValid)
            {
                var price = await db.ProductSellerPriceHistories.FindAsync(model.Id);
                if (price == null)
                {
                    return NotFound();
                }

                price.SellerId = model.SellerId;
                price.RegularPrice = model.RegularPrice;
                price.Price = model.Price;
                price.StartPriceValidity = model.StartPriceValidity;
                price.EndPriceValidity = model.EndPriceValidity;
                price.SellerReportDropPercentage = (model.RegularPrice.HasValue && model.RegularPrice != 0)
                    ? (model.RegularPrice.Value - model.Price) / model.RegularPrice.Value * 100
                    : 0;

                db.ProductSellerPriceHistories.Update(price);
                await db.SaveChangesAsync();

                return RedirectToAction("PriceIndex", new { productId = price.ProductId });
            }

            // If ModelState fails, re-fill sellers
            model.AvailableSellers = db.Sellers
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name
                }).ToList();

            return View(model);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePrice(int id)
        {
            var price = await db.ProductSellerPriceHistories.FindAsync(id);
            if (price == null)
            {
                return NotFound();
            }

            int productId = price.ProductId;

            db.ProductSellerPriceHistories.Remove(price);
            await db.SaveChangesAsync();

            return RedirectToAction("PriceIndex", new { productId = productId });
        }

        public async Task<IActionResult> SearchSimilarProducts(string name)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    return BadRequest("Termin za pretragu ne može biti prazan.");
                }

                var similarProducts = await _productService.GetSimilarProductsAsync(name, 0);

                return PartialView("_ProductSearchResults", similarProducts);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Greška: {ex.Message}");
            }
        }

        public async Task<IActionResult> SearchSimilarProducts2(string name)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    return BadRequest("Termin za pretragu ne može biti prazan.");
                }

                var similarProducts = await _productService.GetSimilarProductsAsync(name, 0);

                return PartialView("_ProductSearchResults2", similarProducts);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Greška: {ex.Message}");
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct,UserSimilarProduct")]
        public IActionResult AssignSimilarity(int productId, int similarProductId, int rating)
        {
            var similarity = new SimilarProduct
            {
                ProductId = productId,
                SimilarProductId = similarProductId,
                SimilarityOcjena = rating
            };

            db.SimilarProducts.Add(similarity);
            db.SaveChanges();

            ActionLogger.LogAction(
          _serviceProvider,
          User.Identity?.Name ?? "Anonymous",
          "Slični proizvodi",
          "Product",
          "AssignSimilarity",
          "Dodavanje sličnih proizvoda iz menija Proizvodi -> Slični proizvodi (Sličan proizvod Id: " + similarProductId + ")",
          productId, //productId
          0,          //priceId
          0,          //photoId
          0,          //categoryId
          0           //invoiceId
      );

            return Json(new { message = "Sličnost uspješno dodijeljena!" });
        }

        [HttpPost]
        [Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct,UserMatchName")]
        public async Task<IActionResult> AssignProductName(int productId, string newName)
        {
            var productName = await db.ProductNames.FirstOrDefaultAsync(pn => pn.Id == db.Products.FirstOrDefault(p => p.Id == productId).ProductNameId);

            if (productName == null) return Json(new { success = false, message = "Proizvod nije pronađen." });

            var newVariant = new ProductNameVariant
            {
                ProductNameId = productName.Id,
                Variant = newName,
                NormalizedVariant = ProductService.RemoveDiacritics(newName.ToLowerInvariant())
            };
            db.ProductNameVariants.Add(newVariant);

            await db.SaveChangesAsync();
            return Json(new { success = true, message = "Naziv proizvoda dodijeljen uspješno." });
        }








        ////////////////////////////////////////////////////////////////////////////
        // Load Unmatched Product Names
        public async Task<IActionResult> Match(int page = 1, int pageSize = 10)
        {
            // Samo nazivi koji imaju stvarno vezan proizvod blokiraju prikaz iz UnmatchedReceiptItems.
            // Orphan ProductNames (bez Products) ne blokiraju — UnmatchedReceiptItem će se prikazati sa cijenom.
            var matchedProductNames = db.ProductNames
                .Where(pn => db.Products.Any(p => p.ProductNameId == pn.Id))
                .Include(pn => pn.ProductNameVariants)
                .AsEnumerable()
                .SelectMany(pn => new[] { pn.DisplayName }
                    .Concat(pn.ProductNameVariants.Select(v => v.Variant)))
                .Where(name => !string.IsNullOrEmpty(name))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            // Svi nazivi u UnmatchedReceiptItems koji NISU u matched set-u (prikazuju se sa cijenom)
            var unmatchedReceiptNames = db.UnmatchedReceiptItems
                .Where(p => !matchedProductNames.Contains(p.NazivStavke))
                .Select(p => p.NazivStavke)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var unmatchedProducts = db.UnmatchedReceiptItems
                .Where(p => !matchedProductNames.Contains(p.NazivStavke))
                .Select(p => new ImportProductViewModel
                {
                    Id = p.Id,
                    Name = p.NazivStavke ?? string.Empty,
                    NazivProdavnice = p.NazivProdavnice,
                    CijenaPoKomadu = p.CijenaPoKomadu,
                    RegularnaCijena = p.RegularnaCijena,
                    Popust = p.Popust,
                    Datum = p.Datum,
                    ValidTo = p.ValidTo,
                    IsOrphan = false
                })
                .ToList();

            // Siročad: ProductNames bez vezanog Product-a I bez unosa u UnmatchedReceiptItems
            // (ako postoji u UnmatchedReceiptItems, već je prikazan gore sa cijenom)
            var unusedProductNames = db.ProductNames
                .Where(pn => !db.Products.Any(p => p.ProductNameId == pn.Id))
                .ToList()
                .Where(pn => !unmatchedReceiptNames.Contains(pn.DisplayName ?? string.Empty))
                .ToList();

            unmatchedProducts.AddRange(unusedProductNames.Select(pn => new ImportProductViewModel
            {
                Id = pn.Id,
                Name = pn.DisplayName ?? string.Empty,
                IsOrphan = true
            }));

            var totalRecords = unmatchedProducts.Count();
            var products = unmatchedProducts.OrderBy(p => p.Name).Skip((page - 1) * pageSize).Take(pageSize).ToList();

            var model = new ImportProductNamesViewModel
            {
                Products = products,
                CurrentPage = page,
                PageSize = pageSize,
                TotalRecords = totalRecords
            };

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct,UserMatchName")]
        public IActionResult DeleteUnmatchedItem(int id, bool isOrphan = false)
        {
            if (isOrphan)
            {
                var productName = db.ProductNames.Find(id);
                if (productName == null)
                    return Json(new { success = false, message = "Stavka nije pronađena." });

                // Only delete if no products are linked
                bool hasProducts = db.Products.Any(p => p.ProductNameId == id);
                if (hasProducts)
                    return Json(new { success = false, message = "Naziv ima vezane proizvode i ne može biti obrisan." });

                db.ProductNames.Remove(productName);
            }
            else
            {
                var item = db.UnmatchedReceiptItems.Find(id);
                if (item == null)
                    return Json(new { success = false, message = "Stavka nije pronađena." });

                db.UnmatchedReceiptItems.Remove(item);
            }

            db.SaveChanges();
            return Json(new { success = true });
        }

        ////////////////////////////////////////////////////////////////////////////
        // Load Unmatched Product Names
        [HttpGet]
        [Authorize(Roles = "Admin,ManagerAll,ManagerProduct,UserProduct,UserMatchName")]

        public async Task<IActionResult> Similar(int page = 1, int brProizvodaPoStranici = 10, int scrollToProductId = 0)
        {
            ViewBag.SimilarProducts = db.SimilarProducts.ToList();
            ViewBag.ScrollToProductId = scrollToProductId;


            var query = db.Products.Include(a => a.ProductPhotos).Include(a => a.Category).Include(a => a.ProductName).Include(a => a.SimilarProducts).AsQueryable();

            int totalProducts = await query.CountAsync(); // Get total count for pagination

            // Ako je scrollToProductId postavljen, nađi na kojoj stranici je taj proizvod
            if (scrollToProductId > 0)
            {
                var productPosition = await query.OrderBy(p => p.Id)
                    .Select(p => p.Id)
                    .ToListAsync();
                var idx = productPosition.IndexOf(scrollToProductId);
                if (idx >= 0)
                    page = (idx / brProizvodaPoStranici) + 1;
            }

            var products = query
                .OrderBy(p => p.Id) // Sort for consistent pagination
                .Skip((page - 1) * brProizvodaPoStranici) // Skip previous pages
                .Take(brProizvodaPoStranici) // Take only required products
                .Select(p => new ImportProductViewModel
                {
                    Id = p.Id,
                    Name = p.ProductName.DisplayName ?? string.Empty, // Ensure Name is not null
                    Picture = p.ProductPhotos.Where(f => f.Featured).FirstOrDefault() != null ? "data:Image/jpg;base64," + Convert.ToBase64String(p.ProductPhotos.Where(f => f.Featured).FirstOrDefault().Data) : null, // Ensure Data is not null
                    Opis = p.ProductDescriptions.FirstOrDefault().ShortDecription ?? string.Empty // Ensure Opis is not null
                })
                .ToList();

            int pageSize = 10;
            //var products2 = products.OrderBy(p => p.Name).Skip((page - 1) * pageSize).Take(pageSize).ToList();

            var model = new ImportProductNamesViewModel
            {
                Products = products,
                CurrentPage = page,
                PageSize = pageSize,
                TotalRecords = totalProducts
            };


            return View(model);
        }




        [HttpGet]
        public async Task<IActionResult> EnrichProduct(string productName)
        {
            if (string.IsNullOrWhiteSpace(productName))
                return Json(new { error = "Naziv proizvoda je obavezan." });

            var service = HttpContext.RequestServices.GetRequiredService<AiEnrichmentService>();
            var result = await service.EnrichAsync(productName);

            if (result.Error != null)
                return Json(new { error = result.Error });

            return Json(new
            {
                shortDescription = result.ShortDescription,
                longDescription = result.LongDescription,
                manufacturer = result.Manufacturer,
                categoryId = result.CategoryId,
                categoryName = result.CategoryName
            });
        }



        [HttpPost]
        public JsonResult CreatePackaging(TypeOfPackagingViewModel model)
        {
            if (ModelState.IsValid)
            {
                var packaging = new Packaging
                {
                    TypeOfPackaging = model.TypeOfPackaging,
                    TypeOfWeight = model.TypeOfWeight,
                    Weight = model.Weight,
                    TotalWeight = model.TotalWeight,
                    NumberOfProductsInPackaging = model.NumberOfProductsInPackaging
                };

                db.Packagings.Add(packaging);
                db.SaveChanges();

                return Json(new
                {
                    success = true,
                    id = packaging.Id,
                    displayText = $"{packaging.TypeOfPackaging} - {packaging.TypeOfWeight} - {packaging.Weight}"
                });
            }

            return Json(new { success = false });
        }
    }
}
