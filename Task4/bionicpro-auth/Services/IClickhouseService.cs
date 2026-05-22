namespace bionicpro_auth.Services;

public interface IClickhouseService
{
    DateTime GetMaxAvailableDate();
    
    DateTime GetMinAvailableDate();
    IReadOnlyCollection<OlapData> GetData(DateTime startDate, DateTime endDate, string subjectId);
}