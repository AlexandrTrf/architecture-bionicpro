using ClickHouse.Client.ADO;
using ClickHouse.Client.Utility;

namespace bionicpro_auth.Services;

public class ClickhouseService : IClickhouseService
{
    private readonly string _connectionString;

    public ClickhouseService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("ClickHouse");
    }

    public DateTime GetMaxAvailableDate()
    {
        using var connection = new ClickHouseConnection(_connectionString);
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT max(signal_time)
            FROM report_data_mart
        ";

        var result = cmd.ExecuteScalar();

        return result == null || result == DBNull.Value
            ? DateTime.MinValue
            : Convert.ToDateTime(result);
    }

    public DateTime GetMinAvailableDate()
    {
        using var connection = new ClickHouseConnection(_connectionString);
        connection.Open();

        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT min(signal_time)
            FROM report_data_mart
        ";

        var result = cmd.ExecuteScalar();

        return result == null || result == DBNull.Value
            ? DateTime.MinValue
            : Convert.ToDateTime(result);
    }

    public IReadOnlyCollection<OlapData> GetData(DateTime startDate, DateTime endDate, string subjectId)
    {
        using var connection = new ClickHouseConnection(_connectionString);
        connection.Open();

        using var cmd = connection.CreateCommand();
        var sql = @$"
SELECT user_id, 
       email,
       first_name, 
       last_name, 
       prosthesis_type, 
       muscle_group, 
       signal_frequency, 
       signal_duration, 
       signal_amplitude, 
       signal_time
FROM bionicpro.report_data_mart
            WHERE subject_id = '{subjectId}'
              AND signal_time >= toDateTime('{startDate:yyyy-MM-dd HH:mm:ss}')
              AND signal_time <= toDateTime('{endDate:yyyy-MM-dd HH:mm:ss}')
            ORDER BY signal_time
        ";
        
        Console.WriteLine(sql);

        cmd.CommandText = sql;
        
        using var reader = cmd.ExecuteReader();

        var result = new List<OlapData>();

        while (reader.Read())
        {
            result.Add(new OlapData
            {
                UserId = Convert.ToUInt32(reader.GetValue(0)),
                Email = reader.GetString(1),
                FirstName = reader.GetString(2),
                LastName = reader.GetString(3),
                ProsthesisType = reader.GetString(4),
                MuscleGroup = reader.GetString(5),
                SignalFrequency = Convert.ToUInt32(reader.GetValue(6)),
                SignalDuration = Convert.ToUInt32(reader.GetValue(7)),
                SignalAmplitude = Convert.ToSingle(reader.GetValue(8)),
                SignalTime = reader.GetDateTime(9)
            });
        }

        return result;
    }
}