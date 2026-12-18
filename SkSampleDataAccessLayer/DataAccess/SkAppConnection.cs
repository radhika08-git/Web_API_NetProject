using System;
using System.Configuration;
using Amazon;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using System.Threading;

namespace SkSampleDataAccessLayer.DataAccess
{
    /// <summary>
    /// Reads a connection string from the environment, then from AWS Systems
    /// Manager Parameter Store, then from the checked-in config file as a
    /// fallback. Never returns a hard-coded value.
    /// </summary>
    public static class SkAppConnection
    {
        public const string SampleAppConnectionName = "SampleAppConnection";

        public static string Get(string connectionStringName)
        {
            var envVar = Environment.GetEnvironmentVariable(connectionStringName);
            if (!string.IsNullOrEmpty(envVar))
                return envVar;

            var parameterPath = Environment.GetEnvironmentVariable("AWS_PARAMETER_PATH");
            if (!string.IsNullOrEmpty(parameterPath))
            {
                try
                {
                    var value = GetFromParameterStore(parameterPath, connectionStringName);
                    if (!string.IsNullOrEmpty(value))
                        return value;
                }
                catch
                {
                    // Parameter Store is optional; fall back to the config file.
                }
            }

            var config = ConfigurationManager.ConnectionStrings[connectionStringName];
            return config?.ConnectionString;
        }

        private static string GetFromParameterStore(string parameterPath, string connectionStringName)
        {
            var region = Environment.GetEnvironmentVariable("AWS_REGION");
            if (string.IsNullOrEmpty(region))
                region = "us-east-1";
            using (var client = new AmazonSimpleSystemsManagementClient(RegionEndpoint.GetBySystemName(region)))
            {
                var request = new GetParameterRequest
                {
                    Name = parameterPath.TrimEnd('/') + "/" + connectionStringName,
                    WithDecryption = true
                };
                var response = client.GetParameterAsync(request, CancellationToken.None).GetAwaiter().GetResult();
                return response?.Parameter != null ? response.Parameter.Value : null;
            }
        }
    }
}
