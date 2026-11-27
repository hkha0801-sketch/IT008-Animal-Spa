using System.Net.Http;
using System.Net.Http.Json;
namespace Animal_Spa.Services;
public sealed record ApiMyTask(long AssignmentId,DateTimeOffset AssignedAt,long ServiceSessionId,long BookingDetailId,long RoomId,string RoomName,string Status,DateTimeOffset? ExpectedStartAt,DateTimeOffset? ExpectedFinishAt,DateTimeOffset? StartedAt,DateTimeOffset? FinishedAt);
public sealed record ApiMyShift(long Id,long StaffId,string StaffName,DateOnly ShiftDate,TimeOnly StartTime,TimeOnly EndTime,DateTimeOffset? StartedAt,DateTimeOffset? FinishedAt,string Status);
public sealed record ApiNotification(long Id,long StaffId,long ServiceSessionId,long StaffAssignmentId,string Type,string Title,string Message,bool IsRead,DateTimeOffset? ReadAt,DateTimeOffset CreatedAt);
public sealed record ApiNotifications(int UnreadCount,ApiNotification[] Items);
public sealed partial class PetSpaApi {
 public Task<ApiMyTask[]> GetMyTasksAsync()=>GetAsync<ApiMyTask[]>("api/me/service-sessions");
 public Task<ApiMyShift[]> GetMyShiftsAsync()=>GetAsync<ApiMyShift[]>("api/me/staff-Shifts");
 public Task<ApiNotifications> GetMyNotificationsAsync()=>GetAsync<ApiNotifications>("api/me/notifications");
 public async Task MarkNotificationReadAsync(long id){using var response=await SendAsync(HttpMethod.Put,$"api/me/notifications/{id}/read");await Ensure(response);}
 public async Task<ApiServiceSession> AdvanceMySessionAsync(long id,bool start){using var response=await SendAsync(HttpMethod.Post,$"api/service-sessions/{id}/{(start?"start":"complete")}");await Ensure(response);return await response.Content.ReadFromJsonAsync<ApiServiceSession>()??throw new InvalidOperationException("Empty session response.");}
 public async Task<ApiMyShift> AdvanceMyShiftAsync(long id,bool start){using var response=await SendAsync(HttpMethod.Post,$"api/staff-shifts/{id}/{(start?"start":"finish")}");await Ensure(response);return await response.Content.ReadFromJsonAsync<ApiMyShift>()??throw new InvalidOperationException("Empty shift response.");}
}
