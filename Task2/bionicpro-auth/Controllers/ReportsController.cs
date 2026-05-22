using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using bionicpro_auth.Services;
using CsvHelper;
using CsvHelper.Configuration;

namespace Bionic.Auth.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IClickhouseService _clickhouseService;

    public ReportsController(IClickhouseService  clickhouseService)
    {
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
    public IActionResult Get(DateTime? startDate, DateTime? endDate)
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
        
        var reportData = _clickhouseService.GetData(from.Value, to.Value, subjectId);
        
        return Ok(ToCsv(reportData));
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