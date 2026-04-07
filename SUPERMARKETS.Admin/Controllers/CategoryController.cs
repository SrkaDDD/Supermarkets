using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SUPERMARKETS.Admin.Data;
using SUPERMARKETS.Admin.Models;

namespace SUPERMARKETS.Admin.Controllers
{
    [Authorize(Roles = "Admin")]

    public class CategoryController : Controller
    {
        private SupermarketsContext db = new SupermarketsContext();

        public CategoryController(SupermarketsContext _db)
        {
            db = _db;
        }


        public IActionResult Index()
        {
            ViewBag.categories = db.ProductCategories.Where(c => c.Parent == null).ToList();
            return View();
        }

        [HttpGet]

        public IActionResult Add()
        {
            var category = new ProductCategory();
            return View("Add", category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Add(ProductCategory category)
        {
            category.Parent = null;
            db.ProductCategories.Add(category);
            db.SaveChanges();
            return RedirectToAction("Index", "Category");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            try
            {
                var category = db.ProductCategories.Find(id);
                if (category == null)
                {
                    TempData["error"] = "Kategorija nije pronađena.";
                    return RedirectToAction("Index", "Category");
                }
                db.ProductCategories.Remove(category);
                db.SaveChanges();
            }
            catch (Exception e)
            {
                TempData["error"] = e.Message;
            }

            return RedirectToAction("Index", "Category");

        }

        [HttpGet]

        public IActionResult Edit(int id)
        {
            var category = db.ProductCategories.Find(id);
            return View("Edit", category);

        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, ProductCategory category)
        {
            var currentCategory = db.ProductCategories.Find(id);
            currentCategory.Name = category.Name;
            currentCategory.Status = category.Status;
            db.SaveChanges();
            return RedirectToAction("Index", "Category");

        }

        [HttpGet]

        public IActionResult AddSubCategory(int id)
        {
            var subcategory = new ProductCategory()
            {
                ParentId = id
            };
            return View("AddSubCategory", subcategory);

        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddSubCategory(int categoryId, ProductCategory subcategory)
        {
            db.ProductCategories.Add(subcategory);
            db.SaveChanges();
            return RedirectToAction("Index", "Category");
        }




    }
}
