using System.Data.Common;
using GR50322.Domain.Entities;
using GR50322Api;
using GR50322Api.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GR50322.Tests
{
    public class StudentGroupEndpointsTests : IDisposable
    {
        private readonly DbConnection _connection;
        private readonly DbContextOptions<AppDbContext> _contextOptions;

        public StudentGroupEndpointsTests()
        {
            // Создаём и открываем БД SQLite в оперативной памяти
            _connection = new SqliteConnection("Filename=:memory:");
            _connection.Open();

            _contextOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connection)
                .Options;

            // Создаём таблицы и заполняем тестовыми данными
            using var context = new AppDbContext(_contextOptions);
            context.Database.EnsureCreated();

            var categories = new Category[]
            {
                new Category { Name = "Группа 40322", NormalizedName = "gr-40322" },
                new Category { Name = "Группа 50321", NormalizedName = "gr-50321" }
            };
            context.Categories.AddRange(categories);
            context.SaveChanges();

            var students = new List<StudentGroup>
            {
                new StudentGroup { Name = "Студент 1", CategoryId = categories[0].Id },
                new StudentGroup { Name = "Студент 2", CategoryId = categories[0].Id },
                new StudentGroup { Name = "Студент 3", CategoryId = categories[1].Id },
                new StudentGroup { Name = "Студент 4", CategoryId = categories[1].Id },
                new StudentGroup { Name = "Студент 5", CategoryId = categories[1].Id }
            };
            context.StudentGroups.AddRange(students);
            context.SaveChanges();
        }

        public void Dispose() => _connection.Dispose();

        AppDbContext CreateContext() => new AppDbContext(_contextOptions);

        // 1. Проверка фильтрации по категории
        [Fact]
        public async Task EndpointFiltersCategory()
        {
            using var context = CreateContext();

            var response = await StudentGroupEndpoints.GetAllStudentGroups(context, "gr-40322");

            Assert.True(response.Success);
            Assert.Equal(2, response.Data.Items.Count);
            Assert.All(response.Data.Items, item => Assert.Equal("gr-40322", item.Category.NormalizedName));
        }

        // 2. Проверка правильного подсчёта количества страниц
        [Theory]
        [InlineData(2, 3)]
        [InlineData(3, 2)]
        public async Task EndpointReturnsCorrectPagesCount(int size, int qty)
        {
            using var context = CreateContext();

            var response = await StudentGroupEndpoints.GetAllStudentGroups(context, null, 1, size);
            var totalPages = response.Data.TotalPages;

            Assert.Equal(qty, totalPages);
        }

        // 3. Проверка возврата правильной страницы (2-я страница при размере 3 -> 2 элемента)
        [Fact]
        public async Task EndpointReturnsCorrectPage()
        {
            using var context = CreateContext();

            var response = await StudentGroupEndpoints.GetAllStudentGroups(context, null, 2, 3);

            Assert.Equal(2, response.Data.CurrentPage);
            Assert.Equal(2, response.Data.Items.Count);
            Assert.Equal("Студент 4", response.Data.Items[0].Name);
        }

        // 4. Проверка корректировки номера страницы, если запрошена страница больше максимальной
        [Fact]
        public async Task EndpointClampsPageNoToTotalPages()
        {
            using var context = CreateContext();

            var response = await StudentGroupEndpoints.GetAllStudentGroups(context, null, 10, 3);

            Assert.Equal(2, response.Data.CurrentPage);
        }
    }
}