using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using bionicpro_auth.Services;
using CsvHelper;
using CsvHelper.Configuration;

namespace Bionic.Auth.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly S3Service _s3Service;
    private readonly IClickhouseService _clickhouseService;

    public ReportsController(S3Service s3Service, IClickhouseService  clickhouseService)
    {
        _s3Service = s3Service;
        _clickhouseService = clickhouseService;
    }

    [HttpGet("dates")]
    public IActionResult GetDates()
    {
        
        var token = HttpContext.Items["AccessToken"];
        if (token == null)
            return Unauthorized();
        
        var handler = new JwtSecurityTokenHandler();

        var tokenData = handler.ReadJwtToken(token as string);

        foreach (var item in tokenData.Claims)
        {
            Console.WriteLine($"{item.Type}: {item.Value}");
        }

        var subjectId = tokenData.Claims.FirstOrDefault(x => x.Type == "sub")?.Value;

        if (string.IsNullOrWhiteSpace(subjectId))
        {
            Console.WriteLine("SubjectId not found in token data");
            return Unauthorized();
        }
        
        var realFrom = _clickhouseService.GetMinAvailableDate();

        var realTo = _clickhouseService.GetMaxAvailableDate();
        
        return Ok(new {minDate = realFrom, maxDate = realTo});
    }
    
    [HttpGet]
    public async Task<IActionResult> Get(DateTime? startDate, DateTime? endDate)
    {
        var token = HttpContext.Items["AccessToken"];
        if (token == null)
            return Unauthorized();
        
        var handler = new JwtSecurityTokenHandler();

        var tokenData = handler.ReadJwtToken(token as string);

        var subjectId = tokenData.Claims.FirstOrDefault(x => x.Type == "sub")?.Value;

        if (string.IsNullOrWhiteSpace(subjectId))
        {
            Console.WriteLine("SubjectId not found in token data");
            return Unauthorized();
        }
        
        var realTo = _clickhouseService.GetMaxAvailableDate();
        
        var  realFrom = _clickhouseService.GetMinAvailableDate();
        
        Console.WriteLine($"Date from clickhouse: {realTo}");
        
        if(!startDate.HasValue)
            startDate = realFrom;
        
        if(!endDate.HasValue)
            endDate = realTo;
        
        var to = endDate < realTo ? endDate : realTo;
        
        var from = startDate < realFrom ? startDate : realFrom;
        
        Console.WriteLine($"DtStart: {from} DtEnd: {to}");
        
        var cacheKey = $"{subjectId}:{startDate:yyyyMMdd}:{endDate:yyyyMMdd}:{realTo:yyyyMMddHHmmss}";

        Console.WriteLine($"Cache key: {cacheKey}");
        
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(cacheKey))).ToLower()[..16];

        Console.WriteLine($"Hash: {hash}");
        
        var objectName = $"reports/{subjectId}/{DateTime.UtcNow:yyyyMMdd}/{hash}.csv";

        Console.WriteLine($"Object name: {objectName}");
        
        var exists = await _s3Service.Exists(objectName);

        Console.WriteLine($"File exists: {exists}");
        
        if (!exists)
        {
            Console.WriteLine("File not found, inserting into S3");
            var reportData = _clickhouseService.GetData(from.Value, to.Value, subjectId);;
            var csvData = ToCsv(reportData);
            var tempFile = Path.GetTempFileName();
            await System.IO.File.WriteAllTextAsync(tempFile, csvData);
            await _s3Service.Upload(objectName, tempFile);
            System.IO.File.Delete(tempFile);
        }
        
        var cdnUrl = _s3Service.GetCdnUrl(objectName);

        Console.WriteLine($"cdnUrl: {cdnUrl}");
        
        return Ok(new
        {
            url = cdnUrl
        });
    }

    private string ToCsv(IReadOnlyCollection<OlapData> reportData)
    {
        using (StringWriter sw = new StringWriter())
        {
            using (CsvWriter csvWriter = new CsvWriter(sw, new CsvConfiguration(CultureInfo.CurrentCulture)
                   {
                       Delimiter = ";"
                   }))
            {
                csvWriter.WriteRecords(reportData);
            }

            return sw.ToString();
        }
    }
}