using System.Windows;
using Animal_Spa.Components;
namespace Animal_Spa.Services;
internal sealed class CatalogFlow
{
    private readonly PetSpaApi api; private readonly CATEGORY category; private readonly SERVICE_LIST list; private readonly SERVICE_DETAIL detail; private readonly Action showCategory,showList,showDetail; private bool busy;
    internal Func<ApiService,ApiServiceOption[],bool>? SelectForBooking;
    internal CatalogFlow(PetSpaApi api,CATEGORY category,SERVICE_LIST list,SERVICE_DETAIL detail,Action showCategory,Action showList,Action showDetail) {
        this.api=api; this.category=category; this.list=list; this.detail=detail; this.showCategory=showCategory; this.showList=showList; this.showDetail=showDetail;
        category.RemoteCategorySelected+=OpenCategory; list.RemoteServiceSelected+=OpenService; list.BackRequested+=Open; detail.CloseRequested+=showList;
    }
    private async Task Run(Func<Task> action) { if(busy)return; busy=true; var window=Window.GetWindow(category); if(window!=null)window.IsEnabled=false; try { await action(); } catch(Exception ex) { MessageBox.Show(ex.Message,"Catalog API"); } finally { if(window!=null)window.IsEnabled=true; busy=false; } }
    internal async void OpenAll() => await Run(async()=>{ var categories=await api.GetCategoriesAsync(); var all=new List<ApiService>(); foreach(var c in categories) all.AddRange(await api.GetServicesAsync(c.Id)); var services=all.GroupBy(s=>s.Id).Select(g=>g.First()).ToArray(); var options=new Dictionary<long,ApiServiceOption[]>(); foreach(var s in services) options[s.Id]=await api.GetOptionsAsync(s.Id); list.SetDirectBrowse(true); list.LoadApiServiceCards("",services,options); showList(); });
    internal async void Open() => await Run(async()=>{ list.SetDirectBrowse(false); category.LoadApiCategories(await api.GetCategoriesAsync()); showCategory(); });
    private async void OpenCategory(ApiCategory c) => await Run(async()=>{ list.SetDirectBrowse(false); var services=await api.GetServicesAsync(c.Id); var options=new Dictionary<long,ApiServiceOption[]>(); foreach(var s in services) options[s.Id]=await api.GetOptionsAsync(s.Id); list.LoadApiServices(c,services,options); showList(); });
    private async void OpenService(ApiService s) => await Run(async()=>{ var service=await api.GetServiceAsync(s.Id); if(service.Id!=s.Id || service.Status!="ACTIVE")throw new InvalidOperationException("Service is no longer available."); var options=await api.GetOptionsAsync(s.Id); if(SelectForBooking?.Invoke(service,options)==true)return; detail.LoadApiService(service,options); showDetail(); });
}
