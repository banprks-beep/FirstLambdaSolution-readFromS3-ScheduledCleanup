using System;
using System.Collections.Generic;
using System.Text;

namespace FirstLambda.Model
{
    public class S3ReadRequest
    {
        public string BucketName { get; set; } = string.Empty;
        public string key {  get; set; } = string.Empty;
    }
}
