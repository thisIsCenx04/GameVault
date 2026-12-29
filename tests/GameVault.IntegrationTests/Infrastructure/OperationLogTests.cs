using GameVault.Infrastructure.Logging;
using Xunit;

namespace GameVault.IntegrationTests.Infrastructure;

public class OperationLogTests
{
    [Fact]
    public void FailureLogsOnlyOperationAndErrorType()
    {
        var root = Directory.CreateTempSubdirectory("Nhật ký ");
        try
        {
            using (var log = new OperationLog(root.FullName))
                log.Write(Operation.Settings, new IOException(root.FullName, new Exception("private token")));

            var text = File.ReadAllText(Assert.Single(root.GetFiles("*.log", SearchOption.AllDirectories)).FullName);
            Assert.Contains("Settings IOException", text);
            Assert.DoesNotContain("private token", text);
            Assert.DoesNotContain(root.FullName, text);
            Assert.Contains("Z [ERR]", text);
        }
        finally { root.Delete(true); }
    }
}
