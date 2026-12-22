using Main.Common;
using Main.Infrastructure.DatabaseContext;
using Main.IRepository;
using Main.Model.Identity;
using Main.Model.Tenant;
using Microsoft.EntityFrameworkCore;
namespace Main.Repository;

public class PageRepository: IPageRepository
{

    private readonly TenantDbContext _tenantContext;

    public PageRepository (TenantDbContext tenantContext)
    {
        _tenantContext = tenantContext;
    }

    public async Task<List<Page>> GetAllPages ()
    {
        List<Page> listPages = await _tenantContext.Pages.Where(p => p.MyTenantId == _tenantContext.CurrentTenantId).ToListAsync();

        return listPages.ToList ();
    }

    public async Task<Page> GetSinglePage (EnumPublicPage publicPage)
    {
        Page? page = await _tenantContext.Pages.FirstOrDefaultAsync<Page> (m => m.EnumPublicPage == publicPage && m.MyTenantId == _tenantContext.CurrentTenantId);

        if ( page == null )
        {
            return new Page ();
        }

        return page;
    }

    public async Task<Page> GetSinglePage (int id)
    {
        var page = await _tenantContext.Pages.FirstOrDefaultAsync<Page> (m => m.PageID == id && m.MyTenantId == _tenantContext.CurrentTenantId);

        if ( page == null )
        {
            return new Page ();
        }

        return page;
    }

    public async Task<bool> UpdatePage (Panel panel,List<Post> listPosts)
    {
        panel.ListPosts = listPosts;

        Page? page = await _tenantContext.Pages.FirstOrDefaultAsync<Page>
                ( m => m.PageID == panel.PageID && m.MyTenantId == _tenantContext.CurrentTenantId );

        if ( page == null )
        {
            return false;
        }

        page.CreatePanel (panel);

        _ = _tenantContext.Pages.Update (page);

        int result = await _tenantContext.SaveChangesAsync();

        return result > 0;
    }

    public async Task<bool> UpdatePage (Page page,List<Panel> listPanels)
    {
        page.ListPanels = listPanels;

        _ = _tenantContext.Pages.Update (page);

        int result = await _tenantContext.SaveChangesAsync();

        return result > 0;
    }

    public async Task<bool> PageExists (int id)
    {
        return await _tenantContext.Pages.AnyAsync (e => e.PageID == id && e.MyTenantId == _tenantContext.CurrentTenantId);
    }

    // Add to PageRepository.cs:
    public async Task<bool> CreateDefaultPagesForTenantAsync (Guid tenantId)
    {
        var defaultPages = Enum.GetValues<EnumPublicPage>()
        .Select(pageType => new Page(pageType, tenantId, isSeed: false))
        .ToList();

        await _tenantContext.Pages.AddRangeAsync (defaultPages);
        int result = await _tenantContext.SaveChangesAsync();
        return result > 0;
    }



    // Add to PageRepository.cs:
    public async Task<bool> SeedDefaultPagesForTenantAsync (Guid tenantId)
    {
        bool alreadySeeded = await _tenantContext.Pages
        .IgnoreQueryFilters()
        .AnyAsync(p => p.MyTenantId == tenantId);

        if ( alreadySeeded )
        {
            return true;
        }

        var defaultPages = new[]
    {
        new Page(EnumPublicPage.Home, tenantId, false),
        new Page(EnumPublicPage.AdsDetail, tenantId, false),
        new Page(EnumPublicPage.Resources, tenantId, false),
        new Page(EnumPublicPage.CategoryButtonMarket, tenantId, false),
        new Page(EnumPublicPage.SubCategoryDropdownMarket, tenantId, false),
        new Page(EnumPublicPage.SpecialMarketButton, tenantId, false),
        new Page(EnumPublicPage.AllMarket, tenantId, false),
        new Page(EnumPublicPage.NoticeAndNews, tenantId, false)
    };

        await _tenantContext.Pages.AddRangeAsync (defaultPages);
        int saved = await _tenantContext.SaveChangesAsync();
        return saved > 0;
    }

}

