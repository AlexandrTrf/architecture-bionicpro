namespace bionicpro_auth.Services;

public class OlapData
{
    public uint UserId { get; set; }
    
    public string Email { get; set; }
    
    public string FirstName { get; set; }
    
    public string LastName { get; set; }
    public string ProsthesisType { get; set; }
    public string MuscleGroup { get; set; }
    public uint SignalFrequency { get; set; }
    public uint SignalDuration { get; set; }
    public decimal SignalAmplitude { get; set; }
    public DateTime SignalTime { get; set; }
}