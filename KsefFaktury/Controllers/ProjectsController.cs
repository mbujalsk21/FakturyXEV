using KsefFaktury.Data;
using KsefFaktury.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KsefFaktury.Controllers
{
    public class ProjectsController : Controller
    {
        private readonly AppDbContext _context;

        public ProjectsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Projects/
        [HttpGet]
        public async Task<IActionResult> Index(string searchTerm, bool isActive = true)
        {
            ViewBag.SearchTerm = searchTerm;
            ViewBag.IsActive = isActive;

            var query = _context.Projects
                .Include(p => p.Allocations)
                .Where(p => p.IsActive == isActive)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(p =>
                    p.Name.Contains(searchTerm) ||
                    (p.Description != null && p.Description.Contains(searchTerm)));
            }

            var projects = await query.ToListAsync();
            return View(projects);
        }

        // POST: /Projects/Create
        [HttpPost]
        public async Task<IActionResult> Create(Project newProject)
        {
            if (!string.IsNullOrWhiteSpace(newProject.Name))
            {
                newProject.IsActive = true;
                _context.Projects.Add(newProject);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Projekt został pomyślnie dodany.";
            }
            else
            {
                TempData["ErrorMessage"] = "Nazwa projektu nie może być pusta.";
            }

            return RedirectToAction(nameof(Index), new { isActive = true });
        }

        // GET: /Projects/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var project = await _context.Projects.FindAsync(id);
            if (project == null) return NotFound();

            return View(project);
        }

        // POST: /Projects/Edit/5
        [HttpPost]
        public async Task<IActionResult> Edit(Project project)
        {
            if (ModelState.IsValid)
            {
                var existingProject = await _context.Projects.FindAsync(project.Id);
                if (existingProject != null)
                {
                    existingProject.Name = project.Name;
                    existingProject.Description = project.Description;
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Zapisano zmiany w projekcie.";
                    return RedirectToAction(nameof(Index), new { isActive = existingProject.IsActive });
                }
            }
            return View(project);
        }

        // POST: /Projects/ToggleStatus
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id, bool makeActive)
        {
            var project = await _context.Projects.FindAsync(id);
            if (project != null)
            {
                project.IsActive = makeActive;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = makeActive ? "Projekt został przywrócony." : "Projekt został zdezaktywowany.";
            }

            return RedirectToAction(nameof(Index), new { isActive = !makeActive });
        }
    }
}