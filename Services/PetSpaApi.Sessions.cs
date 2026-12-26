using System.Net.Http;
namespace Animal_Spa.Services;
public sealed record ApiServiceSession(long Id,long BookingDetailId,long RoomId,string RoomName,string Status,DateTimeOffset? ExpectedStartAt,DateTimeOffset? ExpectedFinishAt,DateTimeOffset? StartedAt,DateTimeOffset? FinishedAt,DateTimeOffset CreatedAt,DateTimeOffset UpdatedAt,long[] AssignedStaffIds)
{
    internal bool CanCancelSession => Status == "WAITING" && StartedAt == null && FinishedAt == null;
}
public sealed record ApiSessionGroup(long BookingId,string BookingStatus,DateTimeOffset? SessionsCreatedAt,int Waiting,int InProgress,int Completed,int Cancelled,bool CanCompleteBooking,bool CanCancelBooking,bool CanCreateInvoice,ApiServiceSession[] Sessions)
{
    internal bool CanCancelBookingNow => CanCancelBooking && BookingStatus == "CONFIRMED"
        && InProgress == 0 && Waiting == 0 && Completed == 0 && Cancelled > 0
        && Cancelled == Sessions.Length && Sessions.All(s => s.Status == "CANCELLED");
}
public sealed record ApiSessionPage(ApiSessionGroup[] Items,long? NextAfterBookingId);
public sealed record ApiSessionPlan(long BookingDetailId,long RoomId,DateTime ExpectedStartAt,DateTime ExpectedFinishAt);
public sealed record ApiCreatedSessionGroup(long BookingId,DateTimeOffset SessionsCreatedAt,ApiServiceSession[] Sessions);
public sealed record ApiAssignment(long Id,long ServiceSessionId,long StaffId,string StaffName,bool IsActive,DateTimeOffset AssignedAt,DateTimeOffset? RevokedAt,long? ReplacedByAssignmentId,long? NotificationId);
public sealed partial class PetSpaApi {
 public async Task<ApiSessionGroup[]> GetSessionGroupsAsync(){var items=new List<ApiSessionGroup>();long? cursor=null;do{var page=await GetAsync<ApiSessionPage>("api/service-sessions/current?pageSize=50"+(cursor.HasValue?$"&afterBookingId={cursor}":""));items.AddRange(page.Items);var next=page.NextAfterBookingId;if(next.HasValue&&next.Value<=(cursor??0))throw new InvalidOperationException("Invalid session group cursor.");cursor=next;}while(cursor.HasValue);return items.ToArray();}
 public Task<ApiServiceSession> GetSessionAsync(long id)=>GetAsync<ApiServiceSession>($"api/service-sessions/{id}");
 public Task<ApiCreatedSessionGroup> CreateSessionGroupAsync(long bookingId,ApiSessionPlan[] items)=>WriteAsync<ApiCreatedSessionGroup>(HttpMethod.Post,"api/service-sessions",new {bookingId,items});
 private readonly Dictionary<(long Session,long Staff),ApiAssignment> _knownAssignments=new();
 public ApiAssignment? KnownAssignment(long sessionId,long staffId)=>_knownAssignments.TryGetValue((sessionId,staffId),out var row)&&row.IsActive?row:null;
 private ApiAssignment Remember(ApiAssignment row,long session,long staff){if(row.Id<=0||row.ServiceSessionId!=session||row.StaffId!=staff||!row.IsActive)throw new InvalidOperationException("Unexpected assignment response.");_knownAssignments[(session,staff)]=row;return row;}
 public async Task<ApiAssignment> AssignStaffAsync(long id,long staffId)=>Remember(await WriteAsync<ApiAssignment>(HttpMethod.Post,$"api/service-sessions/{id}/assignments",new {staffId}),id,staffId);
 public async Task<ApiAssignment> ReassignStaffAsync(ApiAssignment old,long staffId){var row=Remember(await WriteAsync<ApiAssignment>(HttpMethod.Put,$"api/service-sessions/{old.ServiceSessionId}/assignments/{old.Id}",new {staffId}),old.ServiceSessionId,staffId);if(old.StaffId!=staffId)_knownAssignments.Remove((old.ServiceSessionId,old.StaffId));return row;}
 public async Task RevokeAssignmentAsync(ApiAssignment row){using var response=await SendAsync(HttpMethod.Delete,$"api/service-sessions/{row.ServiceSessionId}/assignments/{row.Id}");await Ensure(response);_knownAssignments.Remove((row.ServiceSessionId,row.StaffId));}
 public async Task SendReminderAsync(ApiAssignment row,string key){using var response=await SendAsync(HttpMethod.Post,$"api/service-sessions/{row.ServiceSessionId}/notifications",new {assignmentId=row.Id},key);await Ensure(response);}
 public Task<ApiServiceSession> UpdateSessionAsync(long id,long roomId,DateTimeOffset start,DateTimeOffset end)=>WriteAsync<ApiServiceSession>(HttpMethod.Put,$"api/service-sessions/{id}",new {roomId,expectedStartAt=start.UtcDateTime,expectedFinishAt=end.UtcDateTime});
 public async Task CancelSessionAsync(long id){using var response=await SendAsync(HttpMethod.Delete,$"api/service-sessions/{id}");await Ensure(response);}
 public Task<ApiBooking> CompleteBookingAsync(long id)=>WriteAsync<ApiBooking>(HttpMethod.Patch,$"api/booking/{id}",new {status="completed"});
}
