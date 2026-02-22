using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using UnicornStore.Models;
using UnicornStore.ViewModels;

namespace UnicornStore.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize("ManageStore")]
    public class StoreManagerController : Controller
    {
        private readonly AppSettings _appSettings;

        public StoreManagerController(UnicornStoreContext dbContext, IOptions<AppSettings> options)
        {
            DbContext = dbContext;
            _appSettings = options.Value;
        }

        public UnicornStoreContext DbContext { get; }

        //
        // GET: /StoreManager/
        public async Task<IActionResult> Index()
        {
            var blessings = await GetBlessingsWithIncludesAsync();

            return View(blessings);
        }

        //
        // GET: /StoreManager/Details/5
        public async Task<IActionResult> Details(
            [FromServices] IMemoryCache cache,
            int id)
        {
            var cacheKey = GetCacheKey(id);

            Blessing blessing;
            if (!cache.TryGetValue(cacheKey, out blessing))
            {
                blessing = await GetBlessingByIdWithIncludesAsync(id);

                if (blessing != null)
                {
                    if (_appSettings.CacheDbResults)
                    {
                        //Remove it from cache if not retrieved in last 10 minutes.
                        cache.Set(
                            cacheKey,
                            blessing,
                            new MemoryCacheEntryOptions().SetSlidingExpiration(TimeSpan.FromMinutes(10)));
                    }
                }
            }

            if (blessing == null)
            {
                cache.Remove(cacheKey);
                return NotFound();
            }

            return View(blessing);
        }

        //
        // GET: /StoreManager/Create
        public IActionResult Create()
        {
            ViewBag.GenreId = new SelectList(DbContext.Genres, "GenreId", "Name");
            ViewBag.UnicornId = new SelectList(DbContext.Unicorns, "UnicornId", "Name");
            return View();
        }

        // POST: /StoreManager/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Blessing blessing,
            [FromServices] IMemoryCache cache,
            CancellationToken requestAborted)
        {
            if (ModelState.IsValid)
            {
                DbContext.Blessings.Add(blessing);
                await SaveDbChangesAsync(requestAborted);

                var blessingData = new BlessingData
                {
                    Title = blessing.Title,
                    Url = Url.Action("Details", "Store", new { id = blessing.BlessingId })
                };

                cache.Remove("latestBlessing");
                return RedirectToAction("Index");
            }

            ViewBag.GenreId = new SelectList(DbContext.Genres, "GenreId", "Name", blessing.GenreId);
            ViewBag.UnicornId = new SelectList(DbContext.Unicorns, "UnicornId", "Name", blessing.UnicornId);
            return View(blessing);
        }

        //
        // GET: /StoreManager/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var blessing = await GetBlessingByIdAsync(id);

            if (blessing == null)
            {
                return NotFound();
            }

            ViewBag.GenreId = new SelectList(DbContext.Genres, "GenreId", "Name", blessing.GenreId);
            ViewBag.UnicornId = new SelectList(DbContext.Unicorns, "UnicornId", "Name", blessing.UnicornId);
            return View(blessing);
        }

        //
        // POST: /StoreManager/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            [FromServices] IMemoryCache cache,
            Blessing blessing,
            CancellationToken requestAborted)
        {
            if (ModelState.IsValid)
            {
                DbContext.Blessings.Update(blessing);
                await SaveDbChangesAsync(requestAborted);
                //Invalidate the cache entry as it is modified
                cache.Remove(GetCacheKey(blessing.BlessingId));
                return RedirectToAction("Index");
            }

            ViewBag.GenreId = new SelectList(DbContext.Genres, "GenreId", "Name", blessing.GenreId);
            ViewBag.UnicornId = new SelectList(DbContext.Unicorns, "UnicornId", "Name", blessing.UnicornId);
            return View(blessing);
        }

        //
        // GET: /StoreManager/RemoveBlessing/5
        public async Task<IActionResult> RemoveBlessing(int id)
        {
            var blessing = await GetBlessingByIdAsync(id);
            if (blessing == null)
            {
                return NotFound();
            }

            return View(blessing);
        }

        //
        // POST: /StoreManager/RemoveBlessing/5
        [HttpPost, ActionName("RemoveBlessing")]
        public async Task<IActionResult> RemoveBlessingConfirmed(
            [FromServices] IMemoryCache cache,
            int id,
            CancellationToken requestAborted)
        {
            var blessing = await GetBlessingByIdAsync(id);
            if (blessing == null)
            {
                return NotFound();
            }

            DbContext.Blessings.Remove(blessing);
            await SaveDbChangesAsync(requestAborted);
            //Remove the cache entry as it is removed
            cache.Remove(GetCacheKey(id));

            return RedirectToAction("Index");
        }

        private static string GetCacheKey(int id)
        {
            return string.Format("blessing_{0}", id);
        }

        private Task<int> SaveDbChangesAsync(CancellationToken cancellationToken = default)
        {
            var dbContextType = DbContext.GetType().BaseType;
            var saveChangesMethod = dbContextType.GetMethod("SaveChangesAsync", new[] { typeof(CancellationToken) });
            return (Task<int>)saveChangesMethod.Invoke(DbContext, new object[] { cancellationToken });
        }

        private async Task<System.Collections.Generic.List<Blessing>> GetBlessingsWithIncludesAsync()
        {
            var blessingsDbSetType = DbContext.Blessings.GetType();
            var queryableType = typeof(System.Linq.Queryable);

            var blessingsQuery = DbContext.Blessings.AsQueryable();

            var includeMethod = typeof(System.Linq.IQueryable).Assembly
                .GetTypes()
                .SelectMany(t => t.GetMethods())
                .FirstOrDefault(m => m.Name == "Include" && m.GetParameters().Length == 2);

            if (includeMethod != null)
            {
                var genericInclude = includeMethod.MakeGenericMethod(typeof(Blessing), typeof(Genre));
                blessingsQuery = (System.Linq.IQueryable<Blessing>)genericInclude.Invoke(null, new object[] { blessingsQuery, (System.Linq.Expressions.Expression<Func<Blessing, Genre>>)(a => a.Genre) });

                var genericInclude2 = includeMethod.MakeGenericMethod(typeof(Blessing), typeof(Unicorn));
                blessingsQuery = (System.Linq.IQueryable<Blessing>)genericInclude2.Invoke(null, new object[] { blessingsQuery, (System.Linq.Expressions.Expression<Func<Blessing, Unicorn>>)(a => a.Unicorn) });
            }

            var toListAsyncMethod = typeof(System.Linq.IQueryable).Assembly
                .GetTypes()
                .SelectMany(t => t.GetMethods())
                .FirstOrDefault(m => m.Name == "ToListAsync" && m.GetParameters().Length == 2);

            if (toListAsyncMethod != null)
            {
                var genericToListAsync = toListAsyncMethod.MakeGenericMethod(typeof(Blessing));
                return await (Task<System.Collections.Generic.List<Blessing>>)genericToListAsync.Invoke(null, new object[] { blessingsQuery, default(CancellationToken) });
            }

            return blessingsQuery.ToList();
        }

        private async Task<Blessing> GetBlessingByIdWithIncludesAsync(int id)
        {
            var blessingsQuery = DbContext.Blessings.Where(a => a.BlessingId == id).AsQueryable();

            var includeMethod = typeof(System.Linq.IQueryable).Assembly
                .GetTypes()
                .SelectMany(t => t.GetMethods())
                .FirstOrDefault(m => m.Name == "Include" && m.GetParameters().Length == 2);

            if (includeMethod != null)
            {
                var genericInclude = includeMethod.MakeGenericMethod(typeof(Blessing), typeof(Unicorn));
                blessingsQuery = (System.Linq.IQueryable<Blessing>)genericInclude.Invoke(null, new object[] { blessingsQuery, (System.Linq.Expressions.Expression<Func<Blessing, Unicorn>>)(a => a.Unicorn) });

                var genericInclude2 = includeMethod.MakeGenericMethod(typeof(Blessing), typeof(Genre));
                blessingsQuery = (System.Linq.IQueryable<Blessing>)genericInclude2.Invoke(null, new object[] { blessingsQuery, (System.Linq.Expressions.Expression<Func<Blessing, Genre>>)(a => a.Genre) });
            }

            var firstOrDefaultAsyncMethod = typeof(System.Linq.IQueryable).Assembly
                .GetTypes()
                .SelectMany(t => t.GetMethods())
                .FirstOrDefault(m => m.Name == "FirstOrDefaultAsync" && m.GetParameters().Length == 2);

            if (firstOrDefaultAsyncMethod != null)
            {
                var genericFirstOrDefaultAsync = firstOrDefaultAsyncMethod.MakeGenericMethod(typeof(Blessing));
                return await (Task<Blessing>)genericFirstOrDefaultAsync.Invoke(null, new object[] { blessingsQuery, default(CancellationToken) });
            }

            return blessingsQuery.FirstOrDefault();
        }

        private async Task<Blessing> GetBlessingByIdAsync(int id)
        {
            var blessingsQuery = DbContext.Blessings.Where(a => a.BlessingId == id);

            var firstOrDefaultAsyncMethod = typeof(System.Linq.IQueryable).Assembly
                .GetTypes()
                .SelectMany(t => t.GetMethods())
                .FirstOrDefault(m => m.Name == "FirstOrDefaultAsync" && m.GetParameters().Length == 2);

            if (firstOrDefaultAsyncMethod != null)
            {
                var genericFirstOrDefaultAsync = firstOrDefaultAsyncMethod.MakeGenericMethod(typeof(Blessing));
                return await (Task<Blessing>)genericFirstOrDefaultAsync.Invoke(null, new object[] { blessingsQuery, default(CancellationToken) });
            }

            return blessingsQuery.FirstOrDefault();
        }

        private async Task<Blessing> GetBlessingByNameAsync(string blessingName)
        {
            var blessingsQuery = DbContext.Blessings.Where(a => a.Title == blessingName);

            var firstOrDefaultAsyncMethod = typeof(System.Linq.IQueryable).Assembly
                .GetTypes()
                .SelectMany(t => t.GetMethods())
                .FirstOrDefault(m => m.Name == "FirstOrDefaultAsync" && m.GetParameters().Length == 2);

            if (firstOrDefaultAsyncMethod != null)
            {
                var genericFirstOrDefaultAsync = firstOrDefaultAsyncMethod.MakeGenericMethod(typeof(Blessing));
                return await (Task<Blessing>)genericFirstOrDefaultAsync.Invoke(null, new object[] { blessingsQuery, default(CancellationToken) });
            }

            return blessingsQuery.FirstOrDefault();
        }

        // NOTE: this is used for end to end testing only
        //
        // GET: /StoreManager/GetBlessingIdFromName
        // Note: Added for automated testing purpose. Application does not use this.
        [HttpGet]
        [SkipStatusCodePages]
        [EnableCors("CorsPolicy")]
        public async Task<IActionResult> GetBlessingIdFromName(string blessingName)
        {
            var blessing = await GetBlessingByNameAsync(blessingName);

            if (blessing == null)
            {
                return NotFound();
            }

            return Content(blessing.BlessingId.ToString());
        }
    }
}
