namespace Pniyot.Domain.Requests;

public static class RequestStatusNames
{
    public static string ToHebrew(this RequestStatus status) => status switch
    {
        RequestStatus.New => "חדשה",
        RequestStatus.InProgress => "בטיפול",
        RequestStatus.Waiting => "ממתינה",
        RequestStatus.Completed => "הושלמה",
        _ => status.ToString(),
    };
}
