namespace GoRekapp.Services.Interfaces;

public interface IStravaService
{
    Task UpdateActivityDescriptionAsync(long activityId, long ownerId);
}
