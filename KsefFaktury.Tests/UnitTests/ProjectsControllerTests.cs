using KsefFaktury.Controllers;
using KsefFaktury.Data;
using KsefFaktury.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace KsefFaktury.Tests
{
    public class ProjectsControllerTests
    {
        private AppDbContext GetInMemoryDb()
        {
            return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options);
        }

        [Fact]
        public async Task Index_ShouldFilterProjects_ByActiveAndSearchTerm()
        {
            // Arrange
            var db = GetInMemoryDb();
            db.Projects.AddRange(new List<Project>
            {
                new Project { Id = 1, Name = "Budowa Alfa", IsActive = true },
                new Project { Id = 2, Name = "Marketing Beta", IsActive = true },
                new Project { Id = 3, Name = "Stary Projekt", IsActive = false }
            });
            await db.SaveChangesAsync();

            var controller = new ProjectsController(db);

            // Act
            var result = await controller.Index(searchTerm: "Alfa", isActive: true) as ViewResult;

            // Assert
            var model = Assert.IsAssignableFrom<List<Project>>(result?.Model);
            Assert.Single(model);
            Assert.Equal("Budowa Alfa", model.First().Name);
        }

        [Fact]
        public async Task Create_ShouldAddProject_WhenNameIsValid()
        {
            // Arrange
            var db = GetInMemoryDb();
            var controller = new ProjectsController(db);
            controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>());

            var newProject = new Project { Name = "Nowy Projekt IT", Description = "Opis" };

            // Act
            var result = await controller.Create(newProject);

            // Assert
            var projectInDb = await db.Projects.FirstOrDefaultAsync(p => p.Name == "Nowy Projekt IT");
            Assert.NotNull(projectInDb);
            Assert.True(projectInDb.IsActive);
            Assert.Equal("Projekt został pomyślnie dodany.", controller.TempData["SuccessMessage"]);
            Assert.IsType<RedirectToActionResult>(result);
        }

        [Fact]
        public async Task Create_ShouldNotAddProject_WhenNameIsEmpty()
        {
            // Arrange
            var db = GetInMemoryDb();
            var controller = new ProjectsController(db);
            controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>());

            var invalidProject = new Project { Name = "   " };

            // Act
            await controller.Create(invalidProject);

            // Assert
            Assert.Empty(db.Projects);
            Assert.Equal("Nazwa projektu nie może być pusta.", controller.TempData["ErrorMessage"]);
        }

        [Fact]
        public async Task Edit_Post_ShouldUpdateNameAndDescription()
        {
            // Arrange
            var db = GetInMemoryDb();
            var existingProject = new Project { Id = 5, Name = "Stara Nazwa", Description = "Stary Opis", IsActive = true };
            db.Projects.Add(existingProject);
            await db.SaveChangesAsync();

            var controller = new ProjectsController(db);
            controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>());

            var updatedProject = new Project { Id = 5, Name = "Nowa Nazwa", Description = "Nowy Opis" };

            // Act
            await controller.Edit(updatedProject);

            // Assert
            var projectInDb = await db.Projects.FindAsync(5);
            Assert.Equal("Nowa Nazwa", projectInDb?.Name);
            Assert.Equal("Nowy Opis", projectInDb?.Description);
        }

        [Fact]
        public async Task ToggleStatus_ShouldDeactivateProject()
        {
            // Arrange
            var db = GetInMemoryDb();
            var project = new Project { Id = 1, Name = "Do wyłączenia", IsActive = true };
            db.Projects.Add(project);
            await db.SaveChangesAsync();

            var controller = new ProjectsController(db);

            controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>());

            // Act
            await controller.ToggleStatus(id: 1, makeActive: false);

            // Assert
            var projectInDb = await db.Projects.FindAsync(1);
            Assert.False(projectInDb?.IsActive);
        }
    }
}