using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Animal_Spa.Models;

namespace Animal_Spa.Services;
public sealed record ApiRoom(long Id, string RoomName, string RoomType);
public sealed record ApiAvailabilityStaff(long Id, string FullName, string Position, string Status);
public sealed partial class PetSpaApi
{
    public async Task<List<ResourceAvailabilityItem>> GetAvailabilityAsync(DateTimeOffset start, DateTimeOffset end, bool range)
    {
        if (range && start >= end) throw new ArgumentException("Start time must precede end time.");
        var query = range ? $"?startTime={Uri.EscapeDataString(start.UtcDateTime.ToString("O"))}&endTime={Uri.EscapeDataString(end.UtcDateTime.ToString("O"))}" : "";
        var freeRooms = await GetAsync<ApiRoom[]>("api/room/available" + query);
        var unavailableRooms = await GetAsync<ApiRoom[]>("api/room/unavailable" + query);
        var freeStaff = await GetAsync<ApiAvailabilityStaff[]>("api/staff/available" + query);
        var busyStaff = await GetAsync<ApiAvailabilityStaff[]>("api/staff/unavailable" + query);
        // Separate reads are not an atomic snapshot. If a resource appears in both, do not claim availability.
        var rooms = freeRooms.Where(r => !unavailableRooms.Any(x => x.Id == r.Id)).Select(r => Room(r,true))
            .Concat(unavailableRooms.Select(r => Room(r,false)));
        var staff = freeStaff.Where(s => !busyStaff.Any(x => x.Id == s.Id)).Select(s => Staff(s,true))
            .Concat(busyStaff.Select(s => Staff(s,false)));
        return rooms.Concat(staff).OrderBy(x => x.IsStaff).ThenBy(x => x.Id).ToList();
        ResourceAvailabilityItem Room(ApiRoom r,bool available) => new() { Id=r.Id, Name=r.RoomName, IsStaff=false, IsActive=available, Status=available?"Available":"Unavailable", Start=start,End=end,IsRemote=true,ExtraInfo="Room type: "+r.RoomType,Reason=available?"Available according to server.":"Unavailable: occupied or out of service." };
        ResourceAvailabilityItem Staff(ApiAvailabilityStaff s,bool available) => new() { Id=s.Id,Name=s.FullName,IsStaff=true,IsActive=s.Status=="ACTIVE",Status=available?"Available":"Busy",Start=start,End=end,IsRemote=true,ExtraInfo="Position: "+s.Position,Reason=available?"Available according to server.":"Conflicting assignment according to server." };
    }
}
