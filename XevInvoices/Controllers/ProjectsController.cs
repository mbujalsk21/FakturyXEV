using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using XevInvoices.Data;
using XevInvoices.Models;

namespace XevInvoices.Controllers
{
    public class ProjectsController : Controller
    {
        private readonly AppDbContext _context;

        public ProjectsController(AppDbContext context)
        {
            _context = context;
        }

        // GET
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var projects = await _context.Projects.Include(p => p.Allocations).ToListAsync();
            return View(projects);
        }

        // POST
        [HttpPost]
        public async Task<IActionResult> Index(Project newProject)
        {
            if (!ModelState.IsValid)
            {
                var projects = await _context.Projects.Include(p => p.Allocations).ToListAsync();
                return View(projects);
            }

            _context.Projects.Add(newProject);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}