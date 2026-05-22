using Minio;
using Minio.DataModel.Args;

namespace bionicpro_auth.Services;

public class S3Service
{
    private readonly IMinioClient _client;
    private readonly IConfiguration _config;

    public S3Service(IConfiguration config)
    {
        _config = config;

        _client = new MinioClient()
            .WithEndpoint(config["S3:Endpoint"])
            .WithCredentials(
                config["S3:AccessKey"],
                config["S3:SecretKey"])
            .Build();
    }

    public async Task<bool> Exists(string objectName)
    {
        try
        {
            await _client.StatObjectAsync(
                new StatObjectArgs()
                    .WithBucket(_config["S3:Bucket"])
                    .WithObject(objectName));

            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task Upload(
        string objectName,
        string filePath)
    {
        Console.WriteLine($"Bucket name: {_config["S3:Bucket"]}");
        
        var exists = await _client.BucketExistsAsync(
            new BucketExistsArgs()
                .WithBucket(_config["S3:Bucket"]));

        if (!exists)
        {
            Console.WriteLine("Bucket does not exist");
            
            await _client.MakeBucketAsync(
                new MakeBucketArgs()
                    .WithBucket(_config["S3:Bucket"]));
            
            // READONLY public policy
            var policy = $@"
        {{
            ""Version"": ""2012-10-17"",
            ""Statement"": [
                {{
                    ""Effect"": ""Allow"",
                    ""Principal"": {{
                        ""AWS"": [""*""]
                    }},
                    ""Action"": [""s3:GetObject""],
                    ""Resource"": [""arn:aws:s3:::{_config["S3:Bucket"]}/*""]
                }}
            ]
        }}";

            await _client.SetPolicyAsync(
                new SetPolicyArgs()
                    .WithBucket(_config["S3:Bucket"])
                    .WithPolicy(policy));
        }
        
        await _client.PutObjectAsync(
            new PutObjectArgs()
                .WithBucket(_config["S3:Bucket"])
                .WithObject(objectName)
                .WithFileName(filePath));
    }

    public string GetCdnUrl(string objectName)
    {
        return $"{_config["S3:CdnBaseUrl"]}/{objectName}";
    }
}