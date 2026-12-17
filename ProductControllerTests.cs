using Xunit;
using NSubstitute;
using GR50322.Domain.Models;
using GR50322.Domain.Entities;
using GR50322.UI.Controllers;
using GR50322.UI.Services;
using Microsoft.AspNetCore.Mvc;

namespace GR50322.Tests
{
    public class ProductControllerTests
    {
        IProductService _productService;
        ICategoryService _categoryService;

        public ProductControllerTests()
        {
            SetupData();
        }

        [Fact]
        public async Task IndexPutCategoriesToViewData()
        {
            var controller = new ProductController(_categoryService, _productService);
            var response = await controller.Index(null);
            var view = Assert.IsType<ViewResult>(response);
            var categories = Assert.IsType<List<Category>>(view.ViewData["categories"]);
            Assert.Equal(3, categories.Count);
            Assert.Equal("Все", view.ViewData["currentCategory"]);
        }

        [Fact]
        public async Task IndexSetsCorrectCurrentCategory()
        {
            var categories = await _categoryService.GetCategoryListAsync();
            var currentCategory = categories.Data[0];
            var controller = new ProductController(_categoryService, _productService);
            var response = await controller.Index(currentCategory.NormalizedName);
            var view = Assert.IsType<ViewResult>(response);
            Assert.Equal(currentCategory.Name, view.ViewData["currentCategory"]);
        }

        [Fact]
        public async Task IndexReturnsNotFound()
        {
            string errorMessage = "Test Error";
            var categoriesResponse = new ResponseData<List<Category>>
            {
                Success = false,
                ErrorMessage = errorMessage
            };
            _categoryService.GetCategoryListAsync().Returns(Task.FromResult(categoriesResponse));

            var controller = new ProductController(_categoryService, _productService);
            var response = await controller.Index(null);
            var result = Assert.IsType<NotFoundObjectResult>(response);
            Assert.Equal(errorMessage, result.Value?.ToString());
        }

        void SetupData()
        {
            _categoryService = Substitute.For<ICategoryService>();
            var categoriesResponse = new ResponseData<List<Category>>
            {
                Data = new List<Category>
                {
                    new Category { Id = 1, Name = "Группа 40322", NormalizedName = "gr-40322" },
                    new Category { Id = 2, Name = "Группа 50321", NormalizedName = "gr-50321" },
                    new Category { Id = 3, Name = "Группа 50322", NormalizedName = "gr-50322" }
                }
            };
            _categoryService.GetCategoryListAsync().Returns(Task.FromResult(categoriesResponse));

            _productService = Substitute.For<IProductService>();
            var students = new List<StudentGroup>
            {
                new StudentGroup { Id = 1, Name = "Иванов", CategoryId = 1 },
                new StudentGroup { Id = 2, Name = "Петров", CategoryId = 2 }
            };
            var productResponse = new ResponseData<ProductListModel<StudentGroup>>
            {
                Data = new ProductListModel<StudentGroup> { Items = students }
            };
            _productService.GetProductListAsync(Arg.Any<string?>(), Arg.Any<int>())
                .Returns(Task.FromResult(productResponse));
        }
    }
}