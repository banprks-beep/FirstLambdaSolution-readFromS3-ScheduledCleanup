using Amazon.CloudWatch;
using Amazon.Lambda.CloudWatchEvents;
using Amazon.Lambda.CloudWatchEvents.S3Events;
using Amazon.Lambda.Core;
using Amazon.S3;
using Amazon.S3.Model;
using FirstLambda.Model;


// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace FirstLambda;

public class Function
{

    ///// <summary>
    ///// A simple function that takes a string and does a ToUpper
    ///// </summary>
    ///// <param name="input">The event for the Lambda function handler to process.</param>
    ///// <param name="context">The ILambdaContext that provides methods for logging and describing the Lambda environment.</param>
    ///// <returns></returns>
    //private readonly IAmazonS3 _amazonS3;
    //public Function() => _amazonS3 = new AmazonS3Client();
    //public Function(IAmazonS3 amazons3)
    //{
    //    _amazonS3 = amazons3;
    //}
    //public async Task<string> FunctionHandler(S3ReadRequest request, ILambdaContext context)
    //{
    //    context.Logger.LogInformation($"Reading s3://{request.BucketName}/{request.key}");
    //    var s3Request = new GetObjectRequest
    //    {
    //        BucketName = request.BucketName,
    //        Key = request.key
    //    };

    //    using var response = await _amazonS3.GetObjectAsync(s3Request);
    //    using var reader = new StreamReader(response.ResponseStream);
    //    string content = await reader.ReadToEndAsync();

    //    context.Logger.LogInformation($"File size: {content.Length} characters");
    //    return content;

    //}
    private readonly IAmazonS3 _s3Client;
    private readonly string _bucketName;
    private readonly int _retentionDays;

    public Function()
    {
        _s3Client = new AmazonS3Client();
        _bucketName = Environment.GetEnvironmentVariable("BUCKET_NAME") ?? "my-cleaning-bucket";
        _retentionDays = int.Parse(Environment.GetEnvironmentVariable("RETENTION_DAYS") ?? "30");
    }
    public async Task FunctionHandler(CloudWatchEvent<object> evnt, ILambdaContext context)
    {
        context.Logger.LogInformation($"Scheduled cleanup triggered at: {evnt.Time}");
        context.Logger.LogInformation($"Scanning bucket: {_bucketName} for files older than {_retentionDays} days");

        var listRequest = new ListObjectsV2Request { BucketName = _bucketName };
        var deletedCount = 0;
        var cutoffDate = DateTime.UtcNow.AddDays(-_retentionDays);

        ListObjectsV2Response listResponse;
        do
        {
            listResponse = await _s3Client.ListObjectsV2Async(listRequest);
            foreach (var s3Object in listResponse.S3Objects)
            {
                if (s3Object.LastModified < cutoffDate)
                {
                    context.Logger.LogInformation($"Deleting old file: {s3Object.Key} (modified: {s3Object.LastModified}");
                    await _s3Client.DeleteObjectAsync(_bucketName, s3Object.Key);
                    deletedCount++;
                }
            }
            listRequest.ContinuationToken = listResponse.NextContinuationToken;
        } while (listResponse.IsTruncated == true);
        context.Logger.LogInformation($"Cleanup complete. Deleted {deletedCount} file(s).");

        //Environment Variables to set in Lambda console:
        //Key                  Value
        //BUCKET_NAME        your - bucket - name
        //RETENTION_DAYS         30


    }
}
