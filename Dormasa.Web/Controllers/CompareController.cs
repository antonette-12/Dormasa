using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Dormasa.Web.Controllers
{
    public class CompareController : Controller
    {
        private readonly IAccommodationService _accommodationService;

        public CompareController(IAccommodationService accommodationService)
        {
            _accommodationService = accommodationService;
        }

        [HttpGet("/Compare")]
        [HttpGet("/Compare/Index")]
        public async Task<IActionResult> Index(string? ids = null, bool diff = true, bool empty = false)
        {
            if (empty)
            {
                CompareViewModel emptyModel = await _accommodationService.GetCompareDataAsync(
                    Array.Empty<int>(),
                    showOnlyDifferences: diff,
                    useDefaultWhenNull: false);

                return View(emptyModel);
            }

            List<int>? parsedIds = null;
            if (!string.IsNullOrWhiteSpace(ids))
            {
                parsedIds = ids
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(s => int.TryParse(s, out int val) ? val : 0)
                    .Where(val => val > 0)
                    .Distinct()
                    .Take(CompareViewModel.MaxCompareItems)
                    .ToList();
            }

            CompareViewModel viewModel = await _accommodationService.GetCompareDataAsync(
                parsedIds,
                showOnlyDifferences: diff,
                useDefaultWhenNull: parsedIds == null);

            return View(viewModel);
        }
    }
}